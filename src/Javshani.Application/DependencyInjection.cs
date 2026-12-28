namespace Javshani.Application;

using Microsoft.Extensions.DependencyInjection;
using Javshani.Application.Interfaces;
using Javshani.Application.Services;
using Javshani.Application.Sms;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IServiceService, ServiceService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<ISpecialistService, SpecialistServiceImpl>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IDiscountService, DiscountService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IVisitRecordService, VisitRecordService>();
        services.AddScoped<IEhrConnectionService, EhrConnectionService>();
        services.AddScoped<IEpilationReminderService, EpilationReminderService>();
        services.AddScoped<IAppointmentNotificationService, AppointmentNotificationService>();

        services.AddScoped<ISmsReminderEnqueuer, SmsReminderEnqueuer>();
        services.AddScoped<ISmsQueueService, SmsQueueService>();
        services.AddScoped<SmsTemplateRenderer>();

        services.AddTransient<Tenancy.TenantProvisioner>();

        return services;
    }
}
