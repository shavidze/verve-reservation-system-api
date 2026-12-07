namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Javshani.Common.Tenancy;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TenancyOptions>(configuration.GetSection(TenancyOptions.SectionName));
        services.AddMemoryCache();

        // კატალოგის ბაზა (ორგანიზაციების სია)
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Catalog")));

        // მიმდინარე ორგანიზაცია: HTTP მოთხოვნაზე middleware ავსებს
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddSingleton<ITenantCatalog, TenantCatalog>();

        // ორგანიზაციის საკუთარი ბაზა: connection string მიმდინარე ორგანიზაციიდან
        services.AddDbContext<TenantDbContext>((sp, options) =>
        {
            var tenant = sp.GetRequiredService<ITenantContext>().Required;
            options.UseSqlServer(tenant.ConnectionString);
        });

        return services;
    }
}
