namespace Javshani.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

// `dotnet ef migrations add` იყენებს. რეალურ ბაზას არ უკავშირდება,
// connection string მხოლოდ მოდელის ასაგებადაა.
public class TenantDbContextDesignFactory : IDesignTimeDbContextFactory<TenantDbContext>
{
    public TenantDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer("Server=localhost;Database=javshani-design;Trusted_Connection=True;")
            .Options;
        return new TenantDbContext(options);
    }
}

public class CatalogDbContextDesignFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlServer("Server=localhost;Database=javshani-catalog-design;Trusted_Connection=True;")
            .Options;
        return new CatalogDbContext(options);
    }
}
