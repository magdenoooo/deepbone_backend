using Microsoft.EntityFrameworkCore;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.Infrastructure.Db;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Case> Cases { get; set; }
    public DbSet<PatientInfo> PatientInfos { get; set; }
    public DbSet<AnalysisResult> AnalysisResults { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<SupportTicket> SupportTickets { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure User entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Email).IsRequired();
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.FirstName).IsRequired();
            entity.Property(e => e.LastName).IsRequired();
            entity.Property(e => e.LicenseUrl).HasMaxLength(500);
            entity.Property(e => e.TwoFactorSecret).HasMaxLength(100);
        });

        // Configure Doctor entity
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.LicenseNumber).IsUnique();
            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict); // تم تعديلها
        });

        // Configure Case entity
        modelBuilder.Entity<Case>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CaseNumber).IsUnique();

            entity.HasOne(e => e.User)
                  .WithMany(u => u.Cases)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict); // تم تعديلها لمنع مشاكل multiple cascade paths

            entity.HasOne(e => e.ReviewedByDoctor)
                  .WithMany(d => d.ReviewedCases)
                  .HasForeignKey(e => e.ReviewedByDoctorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.PatientInfo)
                  .WithMany(p => p.Cases)
                  .HasForeignKey(e => e.PatientInfoId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure AnalysisResult entity
        modelBuilder.Entity<AnalysisResult>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Case)
                  .WithMany(c => c.AnalysisResults)
                  .HasForeignKey(e => e.CaseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ReviewedByDoctor)
                  .WithMany()
                  .HasForeignKey(e => e.ReviewedByDoctorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.Property(e => e.ConfidenceScore).HasPrecision(3, 2);
            entity.Property(e => e.ReportUrl).HasMaxLength(500);
        });

        // Configure Notification entity
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.User)
                  .WithMany(u => u.Notifications)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict); 
        });

        // Configure SupportTicket entity
        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TicketNumber).IsUnique();

            entity.HasOne(e => e.User)
                  .WithMany(u => u.SupportTickets)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict); 

            entity.HasOne(e => e.AssignedTo)
                  .WithMany()
                  .HasForeignKey(e => e.AssignedToId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
