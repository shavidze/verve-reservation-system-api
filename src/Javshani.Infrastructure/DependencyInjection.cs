namespace Javshani.Infrastructure;

using Microsoft.AspNetCore.DataProtection;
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

        services.Configure<EhrSettings>(configuration.GetSection("Ehr"));
        services.AddHttpClient<IEhrClient, EhrSoapClient>(client => client.Timeout = TimeSpan.FromSeconds(60))
            // cookie ორგანიზაციებს შორის არ უნდა გადავიდეს, ხოლო redirect პაროლს სხვა მისამართზე გაგზავნიდა.
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var handler = new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false };
                if (sp.GetRequiredService<IOptions<EhrSettings>>().Value.Relay is { Length: > 0 } value)
                {
                    var relay = EhrRelay.Parse(value);
                    handler.UseProxy = false;
                    handler.ConnectCallback = (context, ct) => EhrRelay.ConnectAsync(relay, context, ct);
                }
                return handler;
            });

        // Azure App Service გასაღებებს მუდმივ HOME დისკზე ინახავს; სახელი მუდმივია, რომ deploy-მა არ შეცვალოს.
        services.AddDataProtection().SetApplicationName("Javshani");
        services.AddScoped<ISecretProtector, DataProtectionSecretProtector>();

        services.Configure<WebPushSettings>(configuration.GetSection("WebPush"));
        services.AddScoped<IPushNotificationService, WebPushNotificationService>();

        return services;
    }
}
