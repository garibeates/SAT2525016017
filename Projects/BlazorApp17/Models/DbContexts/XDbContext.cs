using Entities;
using Logging;
using Microsoft.EntityFrameworkCore;


namespace DbContexts;

public class XDbContext(DbContextOptions<XDbContext> options) : DbContext(options)
{

    // DbSet özellikleri
    public DbSet<VolunteerTeam> VolunteerTeams { get; set; }
    public DbSet<Volunteer> Volunteers { get; set; }
    public DbSet<LogEntryDb> Logs { get; set; }
    public DbSet<LogEntryTrigger> LogsTrigger { get; set; }


    public DbSet<Donor> Donors => Set<Donor>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Participation> Participations => Set<Participation>();
    public DbSet<VolunteerProfile> VolunteerProfiles => Set<VolunteerProfile>();

    // Model oluşturma metodu
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Temel model ayarları
        base.OnModelCreating(modelBuilder);
        GivingDomain.Configure(modelBuilder);

        // Tablolar ve şema
        modelBuilder.Entity<VolunteerTeam>().ToTable("VolunteerTeam", "Giving",
            table => table.UseSqlOutputClause(false));
        modelBuilder.Entity<Volunteer>().ToTable("Volunteer", "Giving", table => table.UseSqlOutputClause(false));

        modelBuilder.Entity<LogEntryDb>().ToTable("Logs", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryTrigger>().ToTable("Logs_Trigger", "dbo", table => table.ExcludeFromMigrations());
        modelBuilder.Entity<LogEntryTrigger>().Property(log => log.Operation).IsUnicode(false);

        // Ekip ilişkisi
        modelBuilder.Entity<Volunteer>()
            .HasOne(volunteer => volunteer.VolunteerTeam)
            .WithMany(volunteerteam => volunteerteam.Volunteers)
            .HasForeignKey(volunteer => volunteer.VolunteerTeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Volunteer_VolunteerTeam");

        // Gönüllü sütun ayarları
        modelBuilder.Entity<Volunteer>()
            .Property(volunteer => volunteer.FirstName)
            .HasMaxLength(50);

        modelBuilder.Entity<Volunteer>()
            .Property(volunteer => volunteer.LastName)
            .HasMaxLength(50);

        modelBuilder.Entity<Volunteer>()
            .Property(volunteer => volunteer.Gender)
            .HasDefaultValue(0);

        // Gönüllü ad indeksi
        modelBuilder.Entity<Volunteer>()
            .HasIndex(volunteer => new { volunteer.FirstName, volunteer.LastName })
            .HasDatabaseName("IX_Volunteer_FirstNameLastName");
    }
}
