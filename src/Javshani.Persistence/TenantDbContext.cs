namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Javshani.Domain.Entities;

public class TenantDbContext : DbContext
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options) : base(options) { }

    public DbSet<Client> Client { get; set; } = null!;
    public DbSet<Service> Service { get; set; } = null!;
    public DbSet<Appointment> Appointment { get; set; } = null!;
    public DbSet<SmsReminder> SmsReminder { get; set; } = null!;
    public DbSet<Setting> Setting { get; set; } = null!;
    public DbSet<User> User { get; set; } = null!;
    public DbSet<Specialist> Specialist { get; set; } = null!;
    public DbSet<SpecialistService> SpecialistService { get; set; } = null!;
    public DbSet<SpecialistWorkingDate> SpecialistWorkingDate { get; set; } = null!;
    public DbSet<Product> Product { get; set; } = null!;
    public DbSet<AppointmentServiceEntity> AppointmentService { get; set; } = null!;
    public DbSet<AppointmentServiceProduct> AppointmentServiceProduct { get; set; } = null!;
    public DbSet<ServiceProduct> ServiceProduct { get; set; } = null!;
    public DbSet<AppointmentHistory> AppointmentHistory { get; set; } = null!;
    public DbSet<DiscountCode> DiscountCode { get; set; } = null!;
    public DbSet<AppointmentDiscount> AppointmentDiscount { get; set; } = null!;
    public DbSet<Review> Review { get; set; } = null!;
    public DbSet<EpilationReminderCall> EpilationReminderCall { get; set; } = null!;
    public DbSet<PushSubscription> PushSubscription { get; set; } = null!;
    public DbSet<VisitRecord> VisitRecord { get; set; } = null!;
    public DbSet<VisitRecordProcedure> VisitRecordProcedure { get; set; } = null!;
    public DbSet<VisitRecordAccessLog> VisitRecordAccessLog { get; set; } = null!;
    public DbSet<EhrConnection> EhrConnection { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>(entity =>
        {
            entity.HasIndex(e => e.Phone).IsUnique();
            entity.Property(e => e.FirstName).HasMaxLength(200);
            entity.Property(e => e.LastName).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.HasIndex(e => e.PersonalNumber).IsUnique();
            entity.Property(e => e.PersonalNumber).HasMaxLength(11);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.NcspCode).HasMaxLength(20);
            entity.Property(e => e.Price).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.ClientId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.SpecialistId);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.PaymentMethod).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.PaymentAmount).HasColumnType("decimal(10,2)");

            entity.HasOne(e => e.Client)
                .WithMany(c => c.Appointments)
                .HasForeignKey(e => e.ClientId);

            entity.HasOne(e => e.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(e => e.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Specialist)
                .WithMany(s => s.Appointments)
                .HasForeignKey(e => e.SpecialistId);
        });

        modelBuilder.Entity<SmsReminder>(entity =>
        {
            entity.HasIndex(e => new { e.ScheduledAt, e.Status });
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Message).HasMaxLength(500);
            entity.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.ProviderMessageId).HasMaxLength(100);
            entity.Property(e => e.ErrorMessage).HasMaxLength(500);

            entity.HasOne(e => e.Appointment)
                .WithMany(a => a.SmsReminders)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Setting>(entity =>
        {
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(100);
            entity.Property(e => e.Value).HasMaxLength(500);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Username).IsUnique();
            entity.Property(e => e.Username).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Role).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.DisplayName).HasMaxLength(200);
        });

        modelBuilder.Entity<Specialist>(entity =>
        {
            entity.Property(e => e.FirstName).HasMaxLength(200);
            entity.Property(e => e.LastName).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Specialty).HasMaxLength(200);
            entity.Property(e => e.Color).HasMaxLength(7);
            entity.Property(e => e.CommissionRate).HasColumnType("decimal(5,2)");
            entity.HasIndex(e => e.PersonalNumber).IsUnique();
            entity.Property(e => e.PersonalNumber).HasMaxLength(11);
        });

        modelBuilder.Entity<SpecialistService>(entity =>
        {
            entity.HasKey(e => new { e.SpecialistId, e.ServiceId });

            entity.HasOne(e => e.Specialist)
                .WithMany(s => s.SpecialistServices)
                .HasForeignKey(e => e.SpecialistId);

            entity.HasOne(e => e.Service)
                .WithMany(s => s.SpecialistServices)
                .HasForeignKey(e => e.ServiceId);
        });

        modelBuilder.Entity<SpecialistWorkingDate>(entity =>
        {
            entity.HasKey(e => new { e.SpecialistId, e.Date });
            entity.Property(e => e.Date).HasColumnType("date");
            entity.HasIndex(e => e.Date);

            entity.HasOne(e => e.Specialist)
                .WithMany(s => s.WorkingDates)
                .HasForeignKey(e => e.SpecialistId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ServiceProduct>(entity =>
        {
            entity.HasKey(e => new { e.ServiceId, e.ProductId });

            entity.HasOne(e => e.Service)
                .WithMany(s => s.ServiceProducts)
                .HasForeignKey(e => e.ServiceId);

            entity.HasOne(e => e.Product)
                .WithMany(p => p.ServiceProducts)
                .HasForeignKey(e => e.ProductId);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Brand).HasMaxLength(200);
            entity.Property(e => e.Price).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<AppointmentServiceEntity>(entity =>
        {
            entity.ToTable("AppointmentService");
            entity.HasIndex(e => e.AppointmentId);
            entity.Property(e => e.Price).HasColumnType("decimal(10,2)");

            entity.HasOne(e => e.Appointment)
                .WithMany(a => a.AppointmentServices)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // სერვისის წაშლამ ისტორიული ჯავშნები არ უნდა წაშალოს (სერვისები soft-delete-ით იშლება)
            entity.HasOne(e => e.Service)
                .WithMany()
                .HasForeignKey(e => e.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AppointmentServiceProduct>(entity =>
        {
            entity.HasIndex(e => e.AppointmentServiceId);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10,2)");

            entity.HasOne(e => e.AppointmentService)
                .WithMany(s => s.Products)
                .HasForeignKey(e => e.AppointmentServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Product)
                .WithMany()
                .HasForeignKey(e => e.ProductId);
        });

        modelBuilder.Entity<DiscountCode>(entity =>
        {
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Value).HasColumnType("decimal(10,2)");
        });

        modelBuilder.Entity<AppointmentDiscount>(entity =>
        {
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Value).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Reason).HasMaxLength(200);

            entity.HasOne(e => e.Appointment)
                .WithOne(a => a.Discount)
                .HasForeignKey<AppointmentDiscount>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.DiscountCode)
                .WithMany(d => d.AppointmentDiscounts)
                .HasForeignKey(e => e.DiscountCodeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AppointmentHistory>(entity =>
        {
            entity.HasIndex(e => e.AppointmentId);
            entity.Property(e => e.FieldName).HasMaxLength(50);
            entity.Property(e => e.OldValue).HasMaxLength(500);
            entity.Property(e => e.NewValue).HasMaxLength(500);
            entity.Property(e => e.ChangedByName).HasMaxLength(200);

            entity.HasOne(e => e.Appointment)
                .WithMany(a => a.ChangeHistory)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.Property(e => e.Token).HasMaxLength(50);
            entity.Property(e => e.Comment).HasMaxLength(1000);

            entity.HasOne(e => e.Appointment)
                .WithOne()
                .HasForeignKey<Review>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VisitRecord>(entity =>
        {
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.PrimaryDiagnosis).HasMaxLength(10);
            entity.Property(e => e.SecondaryDiagnoses).HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.ExemptReason).HasMaxLength(300);
            entity.Property(e => e.ExternalNumber).HasMaxLength(100);
            entity.Property(e => e.UpdatedByName).HasMaxLength(200);

            entity.HasOne(e => e.Appointment)
                .WithOne()
                .HasForeignKey<VisitRecord>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VisitRecordProcedure>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.NcspCode).HasMaxLength(20);
            entity.Property(e => e.Price).HasColumnType("decimal(10,2)");

            entity.HasOne(e => e.VisitRecord)
                .WithMany(r => r.Procedures)
                .HasForeignKey(e => e.VisitRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VisitRecordAccessLog>(entity =>
        {
            entity.HasIndex(e => e.CreatedAt);
            entity.Property(e => e.Action).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.UserName).HasMaxLength(200);
        });

        modelBuilder.Entity<EhrConnection>(entity =>
        {
            entity.Property(e => e.UserName).HasMaxLength(100);
            entity.Property(e => e.ProtectedPassword).HasMaxLength(2000);
            entity.Property(e => e.UpdatedByName).HasMaxLength(200);
        });

        modelBuilder.Entity<EpilationReminderCall>(entity =>
        {
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.HasIndex(e => e.ClientId);
            entity.Property(e => e.CalledByName).HasMaxLength(200);

            entity.HasOne(e => e.Client)
                .WithMany()
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Appointment)
                .WithMany()
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PushSubscription>(entity =>
        {
            entity.HasIndex(e => e.Endpoint).IsUnique();
            entity.Property(e => e.Endpoint).HasMaxLength(800);
            entity.Property(e => e.P256dh).HasMaxLength(200);
            entity.Property(e => e.Auth).HasMaxLength(100);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
