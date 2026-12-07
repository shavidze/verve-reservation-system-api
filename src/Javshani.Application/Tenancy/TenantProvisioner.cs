namespace Javshani.Application.Tenancy;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Javshani.Common.Tenancy;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Domain.Platform;
using Javshani.Persistence;

public sealed record CreateTenantRequest(
    string Slug,
    string Name,
    Industry Industry,
    string AdminUsername,
    string AdminPassword,
    string AdminDisplayName,
    IReadOnlyList<string> Hosts,
    string? SeedFile);

/// <summary>
/// ახალი ორგანიზაციის შექმნა: კატალოგში ჩანაწერი, დარგის მოდულები,
/// საკუთარი ბაზა (EF მიგრაციით), პირველი ადმინი, SMS-ის საწყისი პარამეტრები
/// და, სურვილისამებრ, სერვისები/სპეციალისტები JSON ფაილიდან.
/// </summary>
public partial class TenantProvisioner
{
    private readonly IServiceProvider _services;
    private readonly ILogger<TenantProvisioner> _logger;

    public TenantProvisioner(IServiceProvider services, ILogger<TenantProvisioner> logger)
    {
        _services = services;
        _logger = logger;
    }

    public async Task<TenantInfo> CreateAsync(CreateTenantRequest request, CancellationToken ct = default)
    {
        if (!SlugRegex().IsMatch(request.Slug))
            throw new ArgumentException("slug: მხოლოდ ლათინური პატარა ასოები, ციფრები და '-' (3-50 სიმბოლო)");
        if (request.AdminPassword.Length < 10)
            throw new ArgumentException("ადმინის პაროლი მინიმუმ 10 სიმბოლო უნდა იყოს");

        var template = IndustryTemplates.For(request.Industry);

        using (var scope = _services.CreateScope())
        {
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            if (await catalog.Tenant.AnyAsync(t => t.Slug == request.Slug, ct))
                throw new InvalidOperationException($"ორგანიზაცია '{request.Slug}' უკვე არსებობს");

            var tenant = new Tenant
            {
                Slug = request.Slug,
                Name = request.Name,
                Industry = request.Industry,
                DatabaseName = $"javshani-{request.Slug}",
                CreatedAt = DateTime.UtcNow,
                Modules = template.DefaultModules.Select(m => new TenantModule { ModuleKey = m }).ToList(),
                Domains = request.Hosts.Select(h => new TenantDomain { Host = h.ToLowerInvariant() }).ToList(),
            };
            catalog.Tenant.Add(tenant);
            await catalog.SaveChangesAsync(ct);
        }

        var tenantCatalog = _services.GetRequiredService<ITenantCatalog>();
        tenantCatalog.Invalidate();
        var info = await tenantCatalog.FindBySlugAsync(request.Slug, ct)
            ?? throw new InvalidOperationException("ახლად შექმნილი ორგანიზაცია კატალოგში ვერ მოიძებნა");

        _logger.LogInformation("{Tenant}: ბაზის შექმნა და მიგრაცია", info.Slug);
        await DatabaseInitializer.EnsureTenantDatabaseAsync(_services, info, ct);
        await DatabaseInitializer.MigrateTenantAsync(_services, info, ct);

        using (var scope = _services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Set(info);
            var db = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
            await SeedBasicsAsync(db, info, request, ct);
            if (!string.IsNullOrWhiteSpace(request.SeedFile))
                await SeedFromFileAsync(db, request.SeedFile, ct);
        }

        _logger.LogInformation("{Tenant}: ორგანიზაცია მზადაა", info.Slug);
        return info;
    }

    private static async Task SeedBasicsAsync(
        TenantDbContext db, TenantInfo info, CreateTenantRequest request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        if (!await db.User.AnyAsync(ct))
        {
            db.User.Add(new User
            {
                Username = request.AdminUsername,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.AdminPassword),
                Role = UserRole.SuperAdmin,
                DisplayName = request.AdminDisplayName,
                CreatedAt = now
            });
        }

        // SMS თავიდან გამორთულია, სანამ ორგანიზაცია ტექსტებს და გამგზავნს არ გადაამოწმებს.
        var defaults = new Dictionary<string, string>
        {
            ["sms.enabled"] = "false",
            ["sms.clinicName"] = info.Name,
            ["sms.template.created"] = "ძვირფასო {clientFirstName}, თქვენი ვიზიტი დაჯავშნილია {date} {time}, {specialty}-თან.",
            ["sms.template.dayBefore"] = "{clinicName}: ხვალ {time} გაქვთ ვიზიტი {specialist}-თან.",
            ["sms.template.hoursBefore"] = "{clinicName}: დღეს {time} გაქვთ ვიზიტი {specialist}-თან.",
            ["sms.template.review"] = "{clinicName}: გმადლობთ ვიზიტისთვის! გთხოვთ შეგვაფასოთ: {link}",
        };

        var existing = await db.Setting.Select(s => s.Key).ToListAsync(ct);
        foreach (var (key, value) in defaults.Where(d => !existing.Contains(d.Key)))
            db.Setting.Add(new Setting { Key = key, Value = value, UpdatedAt = now });

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedFromFileAsync(TenantDbContext db, string path, CancellationToken ct)
    {
        // ფარდობითი გზა: ჯერ მიმდინარე საქაღალდე, შემდეგ აპის საქაღალდე (publish-ში seeds/ იქ დევს)
        if (!Path.IsPathRooted(path) && !File.Exists(path))
            path = Path.Combine(AppContext.BaseDirectory, path);

        await using var stream = File.OpenRead(path);
        var seed = await JsonSerializer.DeserializeAsync<TenantSeed>(stream, JsonOptions, ct)
            ?? throw new InvalidOperationException($"seed ფაილი ცარიელია: {path}");
        var now = DateTime.UtcNow;

        if (!await db.Service.AnyAsync(ct))
        {
            var order = 0;
            foreach (var s in seed.Services)
            {
                db.Service.Add(new Service
                {
                    Name = s.Name,
                    Duration = s.Duration,
                    Price = s.Price,
                    Description = s.Description,
                    SortOrder = order++,
                    CreatedAt = now
                });
            }
        }

        if (!await db.Specialist.AnyAsync(ct))
        {
            var order = 0;
            foreach (var sp in seed.Specialists)
            {
                db.Specialist.Add(new Specialist
                {
                    FirstName = sp.FirstName,
                    LastName = sp.LastName,
                    Phone = sp.Phone ?? string.Empty,
                    Specialty = sp.Specialty,
                    Color = sp.Color ?? "#8b6f5c",
                    SortOrder = order++,
                    CreatedAt = now
                });
            }
        }

        foreach (var (key, value) in seed.Settings)
        {
            var setting = await db.Setting.FirstOrDefaultAsync(x => x.Key == key, ct);
            if (setting is null)
                db.Setting.Add(new Setting { Key = key, Value = value, UpdatedAt = now });
            else
            {
                setting.Value = value;
                setting.UpdatedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);
        _logger.LogInformation(
            "seed: {Services} სერვისი, {Specialists} სპეციალისტი, {Settings} პარამეტრი",
            seed.Services.Count, seed.Specialists.Count, seed.Settings.Count);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{2,49}$")]
    private static partial Regex SlugRegex();

    private sealed class TenantSeed
    {
        public List<SeedService> Services { get; init; } = [];
        public List<SeedSpecialist> Specialists { get; init; } = [];
        public Dictionary<string, string> Settings { get; init; } = [];
    }

    private sealed record SeedService(string Name, int Duration, decimal Price, string? Description);

    private sealed record SeedSpecialist(string FirstName, string LastName, string? Specialty, string? Phone, string? Color);
}
