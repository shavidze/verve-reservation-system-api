namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Javshani.Common.Tenancy;

public static class DatabaseInitializer
{
    /// <summary>
    /// გაშვებისას: ჯერ კატალოგის ბაზის მიგრაცია, შემდეგ ყველა აქტიური ორგანიზაციის ბაზის.
    /// ერთი ორგანიზაციის შეცდომა დანარჩენებს არ აჩერებს.
    /// </summary>
    public static async Task ApplyMigrationsAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using (var scope = services.CreateScope())
        {
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await catalog.Database.MigrateAsync(ct);
        }

        var tenants = await services.GetRequiredService<ITenantCatalog>().ListActiveAsync(ct);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        foreach (var tenant in tenants)
        {
            try
            {
                await MigrateTenantAsync(services, tenant, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "ორგანიზაციის ბაზის მიგრაცია ჩავარდა: {Tenant}", tenant.Slug);
            }
        }
    }

    public static async Task MigrateTenantAsync(IServiceProvider services, TenantInfo tenant, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(tenant);
        var db = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<TenantDbContext>>();

        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Count == 0)
            return;

        logger.LogInformation("{Tenant}: გავრცელდება {Count} მიგრაცია", tenant.Slug, pending.Count);
        await db.Database.MigrateAsync(ct);
    }
}
