namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Javshani.Domain.Platform;

/// <summary>
/// კატალოგის ბაზა: ორგანიზაციები, მათი დომენები და ჩართული მოდულები.
/// პაციენტების/კლიენტების მონაცემები აქ არასდროს ინახება.
/// </summary>
public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenant { get; set; } = null!;
    public DbSet<TenantModule> TenantModule { get; set; } = null!;
    public DbSet<TenantDomain> TenantDomain { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasIndex(e => e.Slug).IsUnique();
            entity.HasIndex(e => e.DatabaseName).IsUnique();
            entity.Property(e => e.Slug).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.DatabaseName).HasMaxLength(128);
            entity.Property(e => e.Industry).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.PrimaryColor).HasMaxLength(20);
            entity.Property(e => e.LogoUrl).HasMaxLength(500);
            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.SmsSender).HasMaxLength(11);
            entity.Property(e => e.PublicUrl).HasMaxLength(300);
        });

        modelBuilder.Entity<TenantModule>(entity =>
        {
            entity.HasKey(e => new { e.TenantId, e.ModuleKey });
            entity.Property(e => e.ModuleKey).HasMaxLength(50);
            entity.HasOne(e => e.Tenant).WithMany(t => t.Modules).HasForeignKey(e => e.TenantId);
        });

        modelBuilder.Entity<TenantDomain>(entity =>
        {
            entity.HasIndex(e => e.Host).IsUnique();
            entity.Property(e => e.Host).HasMaxLength(253);
            entity.HasOne(e => e.Tenant).WithMany(t => t.Domains).HasForeignKey(e => e.TenantId);
        });
    }
}
