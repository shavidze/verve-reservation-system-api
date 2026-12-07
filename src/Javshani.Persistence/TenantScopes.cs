namespace Javshani.Persistence;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Javshani.Common.Tenancy;

/// <summary>
/// ფონური სამუშაოებისთვის: თითოეული აქტიური ორგანიზაციისთვის ცალკე scope,
/// რომელშიც TenantDbContext ამ ორგანიზაციის ბაზას უკავშირდება.
/// </summary>
public static class TenantScopes
{
    public static async Task ForEachTenantAsync(
        IServiceScopeFactory scopeFactory,
        ILogger logger,
        Func<IServiceScope, TenantInfo, Task> work,
        string? requiredModule = null,
        CancellationToken ct = default)
    {
        IReadOnlyList<TenantInfo> tenants;
        using (var root = scopeFactory.CreateScope())
            tenants = await root.ServiceProvider.GetRequiredService<ITenantCatalog>().ListActiveAsync(ct);

        foreach (var tenant in tenants)
        {
            if (ct.IsCancellationRequested)
                break;
            if (requiredModule is not null && !tenant.HasModule(requiredModule))
                continue;

            using var scope = scopeFactory.CreateScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(tenant);
            using var _ = logger.BeginScope(new Dictionary<string, object> { ["Tenant"] = tenant.Slug });

            try
            {
                await work(scope, tenant);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "ფონური სამუშაო ჩავარდა ორგანიზაციაზე {Tenant}", tenant.Slug);
            }
        }
    }
}
