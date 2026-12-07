namespace Javshani.Api.Tenancy;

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
///
/// ადმინის პაროლი იკითხება გარემოს ცვლადიდან JAVSHANI_ADMIN_PASSWORD, რომ ბრძანებების ისტორიაში არ დარჩეს.
/// </summary>
public static class TenantCli
{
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

            default:
                Console.WriteLine("გამოყენება: tenant migrate | tenant create --slug <slug> --name <name> --industry <aesthetics|dental> --admin <username> [--admin-name <name>] [--host <host>]... [--seed <file.json>]");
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
