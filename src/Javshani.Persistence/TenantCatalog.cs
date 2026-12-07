namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Javshani.Common.Tenancy;
using Javshani.Domain.Platform;

/// <summary>
/// კატალოგის ბაზიდან ორგანიზაციების წაკითხვა მოკლევადიანი ქეშით.
/// Singleton-ია, ამიტომ ბაზასთან სამუშაოდ ყოველ ჯერზე ახალ scope-ს ქმნის.
/// </summary>
public class TenantCatalog : ITenantCatalog
{
    private const string CacheKey = "tenancy:all";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMemoryCache _cache;
    private readonly TenancyOptions _options;

    public TenantCatalog(IServiceScopeFactory scopeFactory, IMemoryCache cache, IOptions<TenancyOptions> options)
    {
        _scopeFactory = scopeFactory;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<TenantInfo?> FindBySlugAsync(string slug, CancellationToken ct = default)
    {
        var all = await LoadAsync(ct);
        return all.Tenants.FirstOrDefault(t => string.Equals(t.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<TenantInfo?> FindByHostAsync(string host, CancellationToken ct = default)
    {
        var all = await LoadAsync(ct);
        return all.ByHost.TryGetValue(host.ToLowerInvariant(), out var tenant) ? tenant : null;
    }

    public async Task<IReadOnlyList<TenantInfo>> ListActiveAsync(CancellationToken ct = default)
        => (await LoadAsync(ct)).Tenants;

    public void Invalidate() => _cache.Remove(CacheKey);

    private async Task<CatalogSnapshot> LoadAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out CatalogSnapshot? cached) && cached is not null)
            return cached;

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        var tenants = await db.Tenant.AsNoTracking()
            .Where(t => t.IsActive)
            .Include(t => t.Modules)
            .Include(t => t.Domains)
            .ToListAsync(ct);

        var infos = tenants.Select(t => (Tenant: t, Info: ToInfo(t))).ToList();
        var byHost = new Dictionary<string, TenantInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var (tenant, info) in infos)
            foreach (var domain in tenant.Domains)
                byHost[domain.Host.ToLowerInvariant()] = info;

        var snapshot = new CatalogSnapshot(infos.Select(x => x.Info).ToList(), byHost);
        _cache.Set(CacheKey, snapshot, TimeSpan.FromSeconds(_options.CacheSeconds));
        return snapshot;
    }

    private TenantInfo ToInfo(Tenant t) => new(
        t.Id,
        t.Slug,
        t.Name,
        t.Industry,
        _options.BuildConnectionString(t.DatabaseName),
        t.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey).ToHashSet(StringComparer.OrdinalIgnoreCase),
        new TenantBranding(t.PrimaryColor, t.LogoUrl, t.Address, t.Phone, t.SmsSender, t.PublicUrl));

    private sealed record CatalogSnapshot(
        IReadOnlyList<TenantInfo> Tenants,
        IReadOnlyDictionary<string, TenantInfo> ByHost);
}
