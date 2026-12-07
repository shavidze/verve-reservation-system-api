namespace Javshani.Common.Tenancy;

/// <summary>
/// ორგანიზაციის მონაცემები, რომელიც მოთხოვნის განმავლობაში გვჭირდება.
/// კატალოგის ბაზიდან იტვირთება და ქეშდება.
/// </summary>
public sealed record TenantInfo(
    int Id,
    string Slug,
    string Name,
    Industry Industry,
    string ConnectionString,
    IReadOnlySet<string> Modules,
    TenantBranding Branding)
{
    public bool HasModule(string moduleKey) => Modules.Contains(moduleKey);
}

public sealed record TenantBranding(
    string? PrimaryColor,
    string? LogoUrl,
    string? Address,
    string? Phone,
    string? SmsSender,
    string? PublicUrl);
