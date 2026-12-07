namespace Javshani.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

    /// <summary>
    /// ქმნის ორგანიზაციის ბაზას <see cref="TenancyOptions.NewDatabaseOptions"/>-ით, თუ ის მითითებულია
    /// და ბაზა ჯერ არ არსებობს. ასე Azure SQL-ზე ბაზა სწორ ტარიფზე (ან elastic pool-ში) იქმნება.
    /// </summary>
    public static async Task EnsureTenantDatabaseAsync(IServiceProvider services, TenantInfo tenant, CancellationToken ct = default)
    {
        var options = services.GetRequiredService<IOptions<TenancyOptions>>().Value;
        if (string.IsNullOrWhiteSpace(options.NewDatabaseOptions))
            return;

        var builder = new SqlConnectionStringBuilder(tenant.ConnectionString);
        var databaseName = builder.InitialCatalog;
        builder.InitialCatalog = "master";

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(ct);

        await using (var exists = connection.CreateCommand())
        {
            exists.CommandText = "SELECT DB_ID(@name)";
            exists.Parameters.AddWithValue("@name", databaseName);
            if (await exists.ExecuteScalarAsync(ct) is not (null or DBNull))
                return;
        }

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));
        logger.LogInformation("{Tenant}: იქმნება ბაზა {Database}", tenant.Slug, databaseName);

        // სახელი slug-იდანაა (ლათინური ასოები, ციფრები, '-'), პარამეტრები კონფიგურაციიდან
        await using var create = connection.CreateCommand();
        create.CommandText = $"CREATE DATABASE [{databaseName.Replace("]", "]]")}] {options.NewDatabaseOptions}";
        create.CommandTimeout = 600;
        await create.ExecuteNonQueryAsync(ct);
    }
}
