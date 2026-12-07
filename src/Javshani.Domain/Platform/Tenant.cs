namespace Javshani.Domain.Platform;

using Javshani.Common.Tenancy;

/// <summary>
/// ორგანიზაცია (კლინიკა, ესთეტიკის ცენტრი...). ინახება კატალოგის ბაზაში.
/// თითოეულ ორგანიზაციას საკუთარი ბაზა აქვს (DatabaseName).
/// </summary>
public class Tenant
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Industry Industry { get; set; }
    public string DatabaseName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // ბრენდინგი და კონტაქტი
    public string? PrimaryColor { get; set; }
    public string? LogoUrl { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? SmsSender { get; set; }
    public string? PublicUrl { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<TenantModule> Modules { get; set; } = [];
    public ICollection<TenantDomain> Domains { get; set; } = [];
}

public class TenantModule
{
    public int TenantId { get; set; }
    public string ModuleKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;

    public Tenant Tenant { get; set; } = null!;
}

public class TenantDomain
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Host { get; set; } = string.Empty;

    public Tenant Tenant { get; set; } = null!;
}
