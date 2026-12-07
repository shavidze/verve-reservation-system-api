using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Javshani.Api.Middleware;
using Javshani.Api.Tenancy;
using Javshani.Application;
using Javshani.Application.Configuration;
using Javshani.Infrastructure;
using Javshani.Persistence;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Configuration.AddJsonFile(
        $"appsettings.{builder.Environment.EnvironmentName}.local.json",
        optional: true,
        reloadOnChange: true);

    // JWT Settings
    var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

    // DI - Layer registration
    builder.Services.AddPersistence(builder.Configuration);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Daily 15:00 Tbilisi — next-day appointment reminder SMS
    builder.Services.AddHostedService<Javshani.Infrastructure.BackgroundServices.NextDayReminderWorker>();

    // Daily 10:00 Tbilisi — push to operators when clients are due for repeat epilation tomorrow
    builder.Services.AddHostedService<Javshani.Infrastructure.BackgroundServices.EpilationReminderPushWorker>();

    // Authentication
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            ClockSkew = TimeSpan.Zero
        };

        // Read JWT from cookie
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Cookies["auth-token"];
                if (!string.IsNullOrEmpty(token))
                    context.Token = token;
                return Task.CompletedTask;
            },

            // ტოკენი მხოლოდ იმ ორგანიზაციაში მუშაობს, სადაც გაიცა
            OnTokenValidated = context =>
            {
                var tenant = context.HttpContext.RequestServices
                    .GetRequiredService<Javshani.Common.Tenancy.ITenantContext>().Current;
                var claim = context.Principal?.FindFirst(Javshani.Common.Tenancy.TenantClaims.Tenant)?.Value;
                if (tenant is null || !string.Equals(claim, tenant.Slug, StringComparison.OrdinalIgnoreCase))
                    context.Fail("ტოკენი სხვა ორგანიზაციას ეკუთვნის");
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.AddAuthorization();

    // Controllers
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

    // OpenAPI
    builder.Services.AddOpenApi();

    // CORS
    var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowFrontend", policy =>
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .WithExposedHeaders(Javshani.Common.Tenancy.TenantClaims.Header)
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });

    var app = builder.Build();

    // CLI: `dotnet run -- tenant create ...` ქმნის ორგანიზაციას და გამოდის
    if (args.Length > 0 && args[0] == "tenant")
    {
        await TenantCli.RunAsync(app.Services, args[1..]);
        return;
    }

    // კატალოგის და ყველა ორგანიზაციის ბაზის მიგრაცია
    await Javshani.Persistence.DatabaseInitializer.ApplyMigrationsAsync(app.Services);

    // Middleware pipeline
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.UseCors("AllowFrontend");
    app.UseMiddleware<TenantResolutionMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapGet("/health", () => Results.Ok("ok")).AllowAnonymous();

    Log.Information("Javshani API starting on {Urls}", app.Urls);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
