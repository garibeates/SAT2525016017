using System.ComponentModel.DataAnnotations;
using System.Data;
using DbContexts;
using Entities;
using IdentityManagement;
using Logging;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GivingServices;

public sealed class GivingService(IDbContextFactory<XDbContext> factory,
    AuthenticationStateProvider auth, UserAccessService access, LogService log)
{
    public const string Coordination = "SystemAdmin,Admin,Coordinator";
    public const string Finance = "SystemAdmin,Admin,DonationOfficer";
    private async Task<string> Require(string allowed)
    {
        var principal=(await auth.GetAuthenticationStateAsync()).User;
        var roles=await access.GetRolesAsync(principal);
        if (roles is null || !allowed.Split(',').Any(roles.Contains))
            throw new UnauthorizedAccessException("Bu işlem için yetkiniz yok.");
        return principal.Identity?.Name ?? "Bilinmiyor";
    }
    private static void Validate(object value) => Validator.ValidateObject(value,new ValidationContext(value),true);
    public async Task SaveCampaign(Campaign item)
    {
        await Require(Coordination); Validate(item);
        if (item.EndDate.Date < item.StartDate.Date) throw new InvalidOperationException("Bitiş tarihi başlangıçtan önce olamaz.");
        await using var db=await factory.CreateDbContextAsync();
        if(item.Id==0) db.Campaigns.Add(item);
        else {
            var current=await db.Campaigns.FindAsync(item.Id) ?? throw new InvalidOperationException("Kampanya bulunamadı.");
            db.Entry(current).CurrentValues.SetValues(item);
        }
        await db.SaveChangesAsync(); await log.WriteAsync("Kaydet",$"Kampanya #{item.Id}",category:"Campaign");
    }
    public async Task SaveDonor(Donor item)
    {
        await Require(Finance); Validate(item);
        item.Email=item.Email.Trim().ToLowerInvariant();
        await using var db=await factory.CreateDbContextAsync();
        if(await db.Donors.AnyAsync(x=>x.Email==item.Email && x.Id!=item.Id)) throw new InvalidOperationException("E-posta zaten kayıtlı.");
        if(item.Id==0) db.Donors.Add(item); else {
            var current=await db.Donors.FindAsync(item.Id) ?? throw new InvalidOperationException("Bağışçı bulunamadı.");
            db.Entry(current).CurrentValues.SetValues(item);
        }
        await db.SaveChangesAsync(); await log.WriteAsync("Kaydet",$"Bağışçı #{item.Id}",category:"Donor");
    }
    // Bağış, makbuzla birlikte tek transaction içinde eklenir.
    public async Task<string> RecordDonation(Donation item)
    {
        var user=await Require(Finance); Validate(item);
        await using var db=await factory.CreateDbContextAsync();
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await db.Donors.AnyAsync(x=>x.Id==item.DonorId && x.IsActive)) throw new InvalidOperationException("Aktif bağışçı seçin.");
        var today=DateTime.Today;
        if(!await db.Campaigns.AnyAsync(x=>x.Id==item.CampaignId && x.IsActive && x.StartDate<=today && x.EndDate>=today))
            throw new InvalidOperationException("Aktif ve tarih aralığında bir kampanya seçin.");
        var number=$"MKB-{today:yyyy}-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
        var donation=new Donation{DonorId=item.DonorId,CampaignId=item.CampaignId,Kind=item.Kind,Amount=item.Amount,
            Quantity=item.Quantity,Unit=item.Unit,PaymentMethod=item.PaymentMethod,Note=item.Note,
            RecordedAt=DateTime.Now,RecordedBy=user,Status=DonationStatus.Pending,Receipt=new Receipt{Number=number}};
        db.Donations.Add(donation);
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        await log.WriteAsync("Ekle",$"Bağış #{donation.Id}, makbuz {number}",category:"Donation");
        return number;
    }
    public async Task SetDonationStatus(int id, DonationStatus target)
    {
        await Require(Finance);
        await using var db=await factory.CreateDbContextAsync();
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var row=await db.Donations.FindAsync(id) ?? throw new InvalidOperationException("Bağış bulunamadı.");
        if(!((row.Status==DonationStatus.Pending && target==DonationStatus.Approved)||
             (row.Status!=DonationStatus.Cancelled && target==DonationStatus.Cancelled)))
            throw new InvalidOperationException("Bu durum geçişine izin verilmiyor.");
        row.Status=target; await db.SaveChangesAsync(); await transaction.CommitAsync();
        await log.WriteAsync("Durum",$"Bağış #{id}: {target}",category:"Donation");
    }
    public async Task SaveApplication(VolunteerProfile item)
    {
        await Require(Coordination); Validate(item);
        item.Email=item.Email.Trim().ToLowerInvariant();
        await using var db=await factory.CreateDbContextAsync();
        if(!await db.Volunteers.AnyAsync(x=>x.Id==item.VolunteerId)) throw new InvalidOperationException("Gönüllü bulunamadı.");
        if(await db.VolunteerProfiles.AnyAsync(x=>(x.Email==item.Email || x.VolunteerId==item.VolunteerId)&& x.Id!=item.Id))
            throw new InvalidOperationException("Bu gönüllü veya e-posta zaten kayıtlı.");
        if(item.Id==0) {item.Status=ApplicationStatus.Draft;db.VolunteerProfiles.Add(item);}
        else {var current=await db.VolunteerProfiles.FindAsync(item.Id)??throw new InvalidOperationException("Başvuru yok.");
            current.Email=item.Email;current.Phone=item.Phone;current.Skill=item.Skill;}
        await db.SaveChangesAsync(); await log.WriteAsync("Kaydet",$"Başvuru #{item.Id}",category:"Volunteer");
    }
    public static ApplicationStatus[] Next(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Draft => [ApplicationStatus.Review],
        ApplicationStatus.Review => [ApplicationStatus.Approved,ApplicationStatus.Rejected],
        ApplicationStatus.Approved => [ApplicationStatus.Active],
        ApplicationStatus.Active => [ApplicationStatus.Completed,ApplicationStatus.Suspended],
        ApplicationStatus.Suspended => [ApplicationStatus.Active,ApplicationStatus.Completed],
        ApplicationStatus.Completed => [ApplicationStatus.Archived],
        ApplicationStatus.Rejected => [ApplicationStatus.Draft], _=>[]
    };
    public async Task SetApplicationStatus(int id,ApplicationStatus status,string? note)
    {
        await Require(Coordination);
        await using var db=await factory.CreateDbContextAsync();
        var row=await db.VolunteerProfiles.FindAsync(id)??throw new InvalidOperationException("Başvuru yok.");
        if(!Next(row.Status).Contains(status)) throw new InvalidOperationException("Geçersiz durum geçişi.");
        if(status==ApplicationStatus.Rejected && string.IsNullOrWhiteSpace(note)) throw new InvalidOperationException("Ret nedeni yazın.");
        if(note?.Length>300) throw new InvalidOperationException("Not en fazla 300 karakter.");
        row.Status=status;row.DecisionNote=note;await db.SaveChangesAsync();
        await log.WriteAsync("Durum",$"Başvuru #{id}: {status}",category:"Volunteer");
    }
    public async Task AddAssignment(Assignment item)
    {
        await Require(Coordination);Validate(item); item.DutyDate=item.DutyDate.Date;
        await using var db=await factory.CreateDbContextAsync();
        if(!await db.VolunteerProfiles.AnyAsync(x=>x.VolunteerId==item.VolunteerId && x.Status==ApplicationStatus.Active))
            throw new InvalidOperationException("Sadece aktif başvurulu gönüllüler atanabilir.");
        if(!await db.Campaigns.AnyAsync(x=>x.Id==item.CampaignId && x.IsActive && x.StartDate<=item.DutyDate && x.EndDate>=item.DutyDate))
            throw new InvalidOperationException("Görev tarihi aktif kampanya aralığında olmalıdır.");
        if(await db.Assignments.AnyAsync(x=>x.VolunteerId==item.VolunteerId && x.CampaignId==item.CampaignId && x.DutyDate==item.DutyDate))
            throw new InvalidOperationException("Aynı görev tarihi zaten kayıtlı.");
        db.Assignments.Add(item);await db.SaveChangesAsync();await log.WriteAsync("Ekle",$"Görev #{item.Id}",category:"Assignment");
    }
    public async Task AddHours(Participation item)
    {
        await Require(Coordination);Validate(item);item.Day=item.Day.Date;
        await using var db=await factory.CreateDbContextAsync();
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var assignment=await db.Assignments.Include(x=>x.Campaign).SingleOrDefaultAsync(x=>x.Id==item.AssignmentId && x.IsActive)
            ?? throw new InvalidOperationException("Aktif görev seçin.");
        if(item.Day < assignment.DutyDate.Date || item.Day > assignment.Campaign!.EndDate.Date || item.Day > DateTime.Today)
            throw new InvalidOperationException("Katılım tarihi görev/kampanya tarihleri arasında ve bugün veya öncesi olmalı.");
        var total=await db.Participations.Where(x=>x.Assignment!.VolunteerId==assignment.VolunteerId && x.Day==item.Day).SumAsync(x=>x.Hours);
        if(total+item.Hours>24)throw new InvalidOperationException("Günlük toplam 24 saati aşamaz.");
        if(await db.Participations.AnyAsync(x=>x.AssignmentId==item.AssignmentId && x.Day==item.Day))throw new InvalidOperationException("Bu görev için aynı gün zaten kayıtlı.");
        db.Participations.Add(item);await db.SaveChangesAsync();await tx.CommitAsync();await log.WriteAsync("Ekle",$"Katılım #{item.Id}",category:"Participation");
    }
}
