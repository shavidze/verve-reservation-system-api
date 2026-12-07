namespace Javshani.Common.Tenancy;

public interface ITenantCatalog
{
    Task<TenantInfo?> FindBySlugAsync(string slug, CancellationToken ct = default);
    Task<TenantInfo?> FindByHostAsync(string host, CancellationToken ct = default);
    Task<IReadOnlyList<TenantInfo>> ListActiveAsync(CancellationToken ct = default);
    void Invalidate();
}
