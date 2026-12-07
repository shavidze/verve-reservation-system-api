namespace Javshani.Infrastructure.BackgroundServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Javshani.Application.Interfaces;
using Javshani.Application.Sms;
using Javshani.Common.Time;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

// Runs once a day at 15:00 Tbilisi. Sends a "tomorrow you have an appointment"
// SMS to every Scheduled appointment starting the next day, but only for
// appointments booked more than 2 days ahead (StartTime - CreatedAt > 2 days).
// Sends directly (no queue). SmsReminder rows (Type=DayBefore, Status=Sent) are
// written as an audit trail and to keep the job idempotent within the day.
public class NextDayReminderWorker : BackgroundService
{
    private static readonly TimeSpan TargetTimeOfDayTbilisi = new(15, 0, 0);
    private const int MinLeadDays = 2;

    // Same text as the booking-confirmation SMS (sms.template.created).
    private const string CreatedTemplateKey = "sms.template.created";
    private const string CreatedFallback =
        "ძვირფასო {clientFirstName}, თქვენი ვიზიტი დაჯავშნილია {date} {time}, პროცედურა: {services}";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NextDayReminderWorker> _logger;

    public NextDayReminderWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<NextDayReminderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "NextDayReminderWorker გაეშვა (target: {Target} Tbilisi)", TargetTimeOfDayTbilisi);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = ComputeDelayUntilNextRun();
            _logger.LogInformation(
                "შემდეგი 15:00 reminder run: {NextRunUtc} UTC (გასვლა {Delay})",
                DateTime.UtcNow.Add(delay), delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await TenantScopes.ForEachTenantAsync(
                    _scopeFactory, _logger, (scope, _) => SendNextDayRemindersAsync(scope, stoppingToken), ct: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NextDayReminderWorker tick ჩავარდა");
            }
        }

        _logger.LogInformation("NextDayReminderWorker გაჩერდა");
    }

    private static TimeSpan ComputeDelayUntilNextRun()
    {
        var nowTbilisi = TimeZoneHelper.ToTbilisi(DateTime.UtcNow);
        var todayTarget = nowTbilisi.Date.Add(TargetTimeOfDayTbilisi);
        var nextRunTbilisi = nowTbilisi <= todayTarget ? todayTarget : todayTarget.AddDays(1);
        var delay = TimeZoneHelper.ToUtc(nextRunTbilisi) - DateTime.UtcNow;
        return delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
    }

    private async Task SendNextDayRemindersAsync(IServiceScope scope, CancellationToken ct)
    {
        var db = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
        var queueService = scope.ServiceProvider.GetRequiredService<ISmsQueueService>();
        var smsService = scope.ServiceProvider.GetRequiredService<ISmsService>();
        var templateRenderer = scope.ServiceProvider.GetRequiredService<SmsTemplateRenderer>();

        if (!await queueService.IsSmsEnabledAsync())
        {
            _logger.LogInformation("SMS გათიშულია (sms.enabled = false) — 15:00 reminder გამოტოვებული");
            return;
        }

        // Tomorrow's full day (Tbilisi), converted to UTC for the EF query.
        var tomorrowTbilisi = TimeZoneHelper.ToTbilisi(DateTime.UtcNow).Date.AddDays(1);
        var windowStartUtc = TimeZoneHelper.ToUtc(tomorrowTbilisi);
        var windowEndUtc = TimeZoneHelper.ToUtc(tomorrowTbilisi.AddDays(1));

        var appointments = await db.Appointment
            .Include(a => a.Client)
            .Include(a => a.Service)
            .Include(a => a.Specialist)
            .Include(a => a.AppointmentServices)
                .ThenInclude(aps => aps.Service)
            .Where(a => a.Status == AppointmentStatus.Scheduled
                     && a.StartTime >= windowStartUtc
                     && a.StartTime < windowEndUtc
                     && EF.Functions.DateDiffDay(a.CreatedAt, a.StartTime) > MinLeadDays)
            .ToListAsync(ct);

        if (appointments.Count == 0)
        {
            _logger.LogInformation("15:00 reminder: ხვალისთვის შესაბამისი ჯავშანი არ არსებობს");
            return;
        }

        var appointmentIds = appointments.Select(a => a.Id).ToList();
        var alreadySentIds = (await db.SmsReminder.AsNoTracking()
            .Where(r => r.Type == ReminderType.DayBefore
                     && r.Status == ReminderStatus.Sent
                     && appointmentIds.Contains(r.AppointmentId))
            .Select(r => r.AppointmentId)
            .ToListAsync(ct))
            .ToHashSet();

        var template = await db.Setting.AsNoTracking()
            .Where(s => s.Key == CreatedTemplateKey)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct) ?? CreatedFallback;

        var now = DateTime.UtcNow;
        int sent = 0, failed = 0, skippedNoPhone = 0, skippedDuplicate = 0;

        foreach (var appointment in appointments)
        {
            if (alreadySentIds.Contains(appointment.Id))
            {
                skippedDuplicate++;
                continue;
            }

            var phone = appointment.Client?.Phone?.Trim();
            if (string.IsNullOrWhiteSpace(phone))
            {
                skippedNoPhone++;
                continue;
            }

            string message;
            try
            {
                message = await templateRenderer.RenderAsync(
                    template, appointment, appointment.Client!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Template render ჩავარდა (ჯავშანი {AppointmentId}) — გამოტოვებული", appointment.Id);
                failed++;
                continue;
            }

            try
            {
                await smsService.SendSmsAsync(phone, message);
                db.SmsReminder.Add(new SmsReminder
                {
                    AppointmentId = appointment.Id,
                    Phone = phone,
                    Message = message,
                    Type = ReminderType.DayBefore,
                    ScheduledAt = now,
                    Status = ReminderStatus.Sent,
                    SentAt = now,
                    MaxRetries = 3,
                    CreatedAt = now
                });
                sent++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "reminder SMS გაგზავნა ჩავარდა (ჯავშანი {AppointmentId})", appointment.Id);
                db.SmsReminder.Add(new SmsReminder
                {
                    AppointmentId = appointment.Id,
                    Phone = phone,
                    Message = message,
                    Type = ReminderType.DayBefore,
                    ScheduledAt = now,
                    Status = ReminderStatus.Failed,
                    ErrorMessage = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message,
                    MaxRetries = 3,
                    CreatedAt = now
                });
                failed++;
            }
        }

        await db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "15:00 reminder დასრულდა: appointments={Total} sent={Sent} failed={Failed} " +
            "skippedDuplicate={Duplicate} skippedNoPhone={NoPhone}",
            appointments.Count, sent, failed, skippedDuplicate, skippedNoPhone);
    }
}
