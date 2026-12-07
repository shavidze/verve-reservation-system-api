namespace Javshani.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Javshani.Application.Configuration;
using Javshani.Application.Interfaces;
using Javshani.Infrastructure.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SmsOfficeSettings>(configuration.GetSection("SmsOffice"));

        services.AddHttpClient<ISmsService, SmsOfficeSmsService>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<SmsOfficeSettings>>().Value;
            if (!string.IsNullOrEmpty(settings.BaseUrl))
                client.BaseAddress = new Uri(settings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.Configure<WebPushSettings>(configuration.GetSection("WebPush"));
        services.AddScoped<IPushNotificationService, WebPushNotificationService>();

        return services;
    }
}
