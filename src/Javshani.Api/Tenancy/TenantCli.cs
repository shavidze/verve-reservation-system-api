namespace Javshani.Api.Tenancy;

using Microsoft.EntityFrameworkCore;
using Javshani.Application.Tenancy;
using Javshani.Common.Tenancy;
using Javshani.Persistence;

/// <summary>
/// ორგანიზაციების მართვა ბრძანების ხაზიდან.
///
///   dotnet run --project src/Javshani.Api -- tenant migrate
///   dotnet run --project src/Javshani.Api -- tenant create --slug sense --name "Dental Clinic Sense"
///       --industry dental --admin admin --admin-name "ადმინისტრატორი" --host sense.javshani.ge
///       --seed seeds/clinic-sense.json
///   dotnet run --project src/Javshani.Api -- tenant reset-password --slug sense --username admin
///
/// ადმინის პაროლი იკითხება გარემოს ცვლადიდან JAVSHANI_ADMIN_PASSWORD, რომ ბრძანებების ისტორიაში არ დარჩეს.
/// </summary>
public static class TenantCli
{
    private const int MinPasswordLength = 8;

    public static async Task RunAsync(IServiceProvider services, string[] args)
    {
        var command = args.FirstOrDefault();
        switch (command)
        {
            case "migrate":
                await DatabaseInitializer.ApplyMigrationsAsync(services);
                Console.WriteLine("მიგრაციები დასრულდა.");
                break;

            case "create":
                await CreateAsync(services, ParseOptions(args[1..]));
                break;

            case "branding":
                await SetBrandingAsync(services, ParseOptions(args[1..]));
                break;

            case "reset-password":
                await ResetPasswordAsync(services, ParseOptions(args[1..]));
                break;

            default:
                Console.WriteLine("გამოყენება: tenant migrate | tenant create --slug <slug> --name <name> --industry <aesthetics|dental> --admin <username> [--admin-name <name>] [--host <host>]... [--seed <file.json>] | tenant branding --slug <slug> [--logo-url <url>] [--primary-color <hex>] [--address <text>] [--phone <text>] [--sms-sender <name>] [--public-url <url>]  (empty value clears) | tenant reset-password --slug <slug> --username <username>");
                break;
        }
    }

    private static async Task CreateAsync(IServiceProvider services, ILookup<string, string> options)
    {
        string Required(string key) => options[key].FirstOrDefault()
            ?? throw new ArgumentException($"--{key} აუცილებელია");

        var password = Environment.GetEnvironmentVariable("JAVSHANI_ADMIN_PASSWORD")
            ?? throw new ArgumentException("JAVSHANI_ADMIN_PASSWORD გარემოს ცვლადი არ არის მითითებული");

        // კატალოგის ბაზა შეიძლება ჯერ არ არსებობდეს
        await DatabaseInitializer.ApplyMigrationsAsync(services);

        var request = new CreateTenantRequest(
            Slug: Required("slug"),
            Name: Required("name"),
            Industry: Enum.Parse<Industry>(Required("industry"), ignoreCase: true),
            AdminUsername: Required("admin"),
            AdminPassword: password,
            AdminDisplayName: options["admin-name"].FirstOrDefault() ?? "ადმინისტრატორი",
            Hosts: options["host"].ToList(),
            SeedFile: options["seed"].FirstOrDefault());

        var provisioner = services.GetRequiredService<TenantProvisioner>();
        var tenant = await provisioner.CreateAsync(request);
        Console.WriteLine($"შეიქმნა: {tenant.Name} ({tenant.Slug}), მოდულები: {string.Join(", ", tenant.Modules)}");
    }

    /// <summary>Sets a new password for an existing user. It does not end sessions that are already open.</summary>
    private static async Task ResetPasswordAsync(IServiceProvider services, ILookup<string, string> options)
    {
        var slug = options["slug"].FirstOrDefault() ?? throw new ArgumentException("--slug is required");
        var username = options["username"].FirstOrDefault() ?? throw new ArgumentException("--username is required");
        var password = Environment.GetEnvironmentVariable("JAVSHANI_ADMIN_PASSWORD");
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
            throw new ArgumentException($"JAVSHANI_ADMIN_PASSWORD must have at least {MinPasswordLength} characters");

        using var scope = services.CreateScope();
        var tenants = await scope.ServiceProvider.GetRequiredService<ITenantCatalog>().ListActiveAsync();
        var tenant = tenants.FirstOrDefault(t => t.Slug == slug)
            ?? throw new ArgumentException($"tenant '{slug}' not found");
        scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(tenant);

        var db = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
        var user = await db.User.FirstOrDefaultAsync(u => u.Username == username);
        if (user is null)
        {
            var known = await db.User.OrderBy(u => u.Id).Select(u => u.Username).ToListAsync();
            throw new ArgumentException($"user '{username}' not found. Users: {string.Join(", ", known)}");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        Console.WriteLine($"Password changed for {username} ({tenant.Slug}).");
    }

    /// <summary>Updates branding fields; only the options given change, and an empty value clears a field.</summary>
    private static async Task SetBrandingAsync(IServiceProvider services, ILookup<string, string> options)
    {
        var slug = options["slug"].FirstOrDefault() ?? throw new ArgumentException("--slug is required");

        using var scope = services.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var tenant = await catalog.Tenant.FirstOrDefaultAsync(t => t.Slug == slug)
            ?? throw new ArgumentException($"tenant '{slug}' not found");

        string? Value(string key, string? current) =>
            options[key].Any() ? NullIfEmpty(options[key].First()) : current;

        tenant.LogoUrl = Value("logo-url", tenant.LogoUrl);
        tenant.PrimaryColor = Value("primary-color", tenant.PrimaryColor);
        tenant.Address = Value("address", tenant.Address);
        tenant.Phone = Value("phone", tenant.Phone);
        tenant.SmsSender = Value("sms-sender", tenant.SmsSender);
        tenant.PublicUrl = Value("public-url", tenant.PublicUrl);
        tenant.UpdatedAt = DateTime.UtcNow;

        await catalog.SaveChangesAsync();
        Console.WriteLine($"Updated branding for {tenant.Slug}. Running API instances pick it up within the catalog cache time.");
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static ILookup<string, string> ParseOptions(string[] args)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i].StartsWith("--"))
            {
                pairs.Add(new(args[i][2..], args[i + 1]));
                i++;
            }
        }
        return pairs.ToLookup(p => p.Key, p => p.Value);
    }
}
