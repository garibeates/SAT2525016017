using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Entities;

// Kampanya ve mali kayıtlar öğretim amaçlıdır; ödeme tahsilatı yapılmaz.
// İlgili kayıtlar geçmişi korumak için silinmez; pasifleştirme uygulanır.
public sealed class Campaign
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [StringLength(500)] public string Description { get; set; } = "";
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)] public decimal Target { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(3);
    public bool IsActive { get; set; } = true;
}
public sealed class Donor
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(160)] public string Email { get; set; } = "";
    [Phone, StringLength(30)] public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
public enum DonationStatus { Pending, Approved, Cancelled }
public enum DonationKind { Cash, InKind }
public sealed class Donation : IValidatableObject
{
    public int Id { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Bağışçı seçin.")] public int DonorId { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Kampanya seçin.")] public int CampaignId { get; set; }
    public Donor? Donor { get; set; }
    public Campaign? Campaign { get; set; }
    public DonationKind Kind { get; set; }
    [Range(typeof(decimal),"0","9999999999999999.99", ParseLimitsInInvariantCulture = true)] public decimal Amount { get; set; }
    [Range(typeof(decimal),"0","9999999999999999.99", ParseLimitsInInvariantCulture = true)] public decimal Quantity { get; set; }
    [StringLength(80)] public string? Unit { get; set; }
    [Required, StringLength(30)] public string PaymentMethod { get; set; } = "Banka";
    [StringLength(300)] public string? Note { get; set; }
    public DonationStatus Status { get; set; } = DonationStatus.Pending;
    public DateTime RecordedAt { get; set; } = DateTime.Now;
    [StringLength(100)] public string? RecordedBy { get; set; }
    public Receipt? Receipt { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!Enum.IsDefined(Kind)) yield return new("Geçersiz bağış türü.");
        if (Kind == DonationKind.Cash && (Amount <= 0 || Quantity != 0))
            yield return new("Nakdi tutar sıfırdan büyük, ayni miktar sıfır olmalıdır.", new[]{nameof(Amount)});
        if (Kind == DonationKind.InKind && (Amount != 0 || Quantity <= 0 || string.IsNullOrWhiteSpace(Unit)))
            yield return new("Ayni bağışta tutar sıfır, miktar pozitif ve birim belirtilmelidir.", new[]{nameof(Quantity),nameof(Unit)});
    }
}
public sealed class Receipt
{
    public int Id { get; set; }
    public int DonationId { get; set; }
    public Donation? Donation { get; set; }
    [Required, StringLength(40)] public string Number { get; set; } = "";
    public DateTime IssuedAt { get; set; } = DateTime.Now;
}
public enum ApplicationStatus { Draft, Review, Approved, Active, Completed, Rejected, Suspended, Archived }
public sealed class VolunteerProfile
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int VolunteerId { get; set; }
    public Volunteer? Volunteer { get; set; }
    [Required,EmailAddress,StringLength(160)] public string Email { get; set; } = "";
    [StringLength(30),Phone] public string? Phone { get; set; }
    [Required,StringLength(100)] public string Skill { get; set; } = "";
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
    [StringLength(300)] public string? DecisionNote { get; set; }
}
public sealed class Assignment
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int VolunteerId { get; set; }
    [Range(1,int.MaxValue)] public int CampaignId { get; set; }
    public Volunteer? Volunteer { get; set; }
    public Campaign? Campaign { get; set; }
    [Required,StringLength(100)] public string Duty { get; set; } = "";
    public DateTime DutyDate { get; set; } = DateTime.Today;
    public bool IsActive { get; set; } = true;
}
public sealed class Participation
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }
    public DateTime Day { get; set; } = DateTime.Today;
    [Range(typeof(decimal),"0.25","24", ParseLimitsInInvariantCulture = true)] public decimal Hours { get; set; } = 1;
}
public static class GivingDomain
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<Campaign>().ToTable("Campaign","Giving",t=> { t.HasCheckConstraint("CK_Campaign_Dates","[EndDate] >= [StartDate]"); t.HasCheckConstraint("CK_Campaign_Target","[Target] >= 0"); });
        b.Entity<Campaign>().Property(x=>x.Target).HasPrecision(18,2);
        b.Entity<Donor>().ToTable("Donor","Giving");
        b.Entity<Donor>().HasIndex(x=>x.Email).IsUnique();
        b.Entity<Donation>().ToTable("Donation","Giving",t=>{
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Donation_Value","([Kind] = 0 AND [Amount] > 0 AND [Quantity] = 0) OR ([Kind] = 1 AND [Amount] = 0 AND [Quantity] > 0 AND LEN([Unit]) > 0 AND [Unit] IS NOT NULL)");
            t.HasCheckConstraint("CK_Donation_Status","[Status] IN (0,1,2)");
        });
        b.Entity<Donation>().Property(x=>x.Amount).HasPrecision(18,2);
        b.Entity<Donation>().Property(x=>x.Quantity).HasPrecision(18,2);
        b.Entity<Donation>().HasOne(x=>x.Donor).WithMany().HasForeignKey(x=>x.DonorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Donation>().HasOne(x=>x.Campaign).WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Receipt>().ToTable("Receipt","Giving"); b.Entity<Receipt>().HasIndex(x=>x.Number).IsUnique();
        b.Entity<Receipt>().HasOne(x=>x.Donation).WithOne(x=>x.Receipt).HasForeignKey<Receipt>(x=>x.DonationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<VolunteerProfile>().ToTable("VolunteerProfile","Giving",t=>t.HasCheckConstraint("CK_Profile_Status","[Status] BETWEEN 0 AND 7"));
        b.Entity<VolunteerProfile>().HasIndex(x=>x.Email).IsUnique(); b.Entity<VolunteerProfile>().HasIndex(x=>x.VolunteerId).IsUnique();
        b.Entity<VolunteerProfile>().HasOne(x=>x.Volunteer).WithOne().HasForeignKey<VolunteerProfile>(x=>x.VolunteerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Assignment>().ToTable("Assignment","Giving");
        b.Entity<Assignment>().HasOne(x=>x.Volunteer).WithMany().HasForeignKey(x=>x.VolunteerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Assignment>().HasOne(x=>x.Campaign).WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Assignment>().HasIndex(x=>new{x.VolunteerId,x.CampaignId,x.DutyDate}).IsUnique();
        b.Entity<Participation>().ToTable("Participation","Giving",t=>{t.UseSqlOutputClause(false);t.HasCheckConstraint("CK_Participation_Hours","[Hours] > 0 AND [Hours] <= 24");});
        b.Entity<Participation>().Property(x=>x.Hours).HasPrecision(5,2); b.Entity<Participation>().Property(x=>x.Day).HasColumnType("date");
        b.Entity<Participation>().HasOne(x=>x.Assignment).WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Participation>().HasIndex(x=>new{x.AssignmentId,x.Day}).IsUnique();
    }
}

