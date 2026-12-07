namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.Interfaces;
using Javshani.Application.Sms;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class AppointmentNotificationService : IAppointmentNotificationService
{
    private const string CreatedTemplateKey = "sms.template.created";

    private const string CreatedFallback =
        "ძვირფასო {clientFirstName}, თქვენი ვიზიტი დაჯავშნილია {date} {time}, პროცედურა: {services}";

    private readonly TenantDbContext _db;
    private readonly ISmsService _smsService;
    private readonly ISmsQueueService _smsQueueService;
    private readonly SmsTemplateRenderer _renderer;
    private readonly ILogger<AppointmentNotificationService> _logger;

    public AppointmentNotificationService(
        TenantDbContext db,
        ISmsService smsService,
        ISmsQueueService smsQueueService,
        SmsTemplateRenderer renderer,
        ILogger<AppointmentNotificationService> logger)
    {
        _db = db;
        _smsService = smsService;
        _smsQueueService = smsQueueService;
        _renderer = renderer;
        _logger = logger;
    }

    public Task SendCreatedAsync(int appointmentId) =>
        SendAsync(appointmentId, CreatedTemplateKey, CreatedFallback, "დადასტურების");

    private async Task SendAsync(int appointmentId, string templateKey, string fallback, string label)
    {
        if (!await _smsQueueService.IsSmsEnabledAsync())
        {
            _logger.LogInformation(
                "ჯავშნის {Label} SMS გამოტოვდა — SMS გათიშულია (ჯავშანი {AppointmentId})", label, appointmentId);
            return;
        }

        var appointment = await _db.Appointment.AsNoTracking()
            .Include(a => a.Client)
            .Include(a => a.Service)
            .Include(a => a.Specialist)
            .Include(a => a.AppointmentServices).ThenInclude(aps => aps.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment?.Client is null)
        {
            _logger.LogWarning(
                "ჯავშნის {Label} SMS გამოტოვდა — ჯავშანი/კლიენტი ვერ მოიძებნა ({AppointmentId})", label, appointmentId);
            return;
        }

        var phone = appointment.Client.Phone?.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            _logger.LogWarning(
                "ჯავშნის {Label} SMS გამოტოვდა — კლიენტის ტელეფონი ცარიელია (ჯავშანი {AppointmentId})", label, appointmentId);
            return;
        }

        var template = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == templateKey)
            .Select(s => s.Value)
            .FirstOrDefaultAsync() ?? fallback;

        var message = await _renderer.RenderAsync(template, appointment, appointment.Client);

        await _smsService.SendSmsAsync(phone, message);
        _logger.LogInformation("ჯავშნის {Label} SMS გაიგზავნა (ჯავშანი {AppointmentId})", label, appointmentId);
    }
}
