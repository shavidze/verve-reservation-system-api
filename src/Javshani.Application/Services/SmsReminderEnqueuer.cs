namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Sms;
using Javshani.Application.Interfaces;
using Javshani.Application.Sms;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class SmsReminderEnqueuer : ISmsReminderEnqueuer
{
    private readonly TenantDbContext _db;
    private readonly SmsTemplateRenderer _templateRenderer;
    private readonly ISmsService _smsService;
    private readonly ISmsQueueService _smsQueueService;
    private readonly ILogger<SmsReminderEnqueuer> _logger;

    public SmsReminderEnqueuer(
        TenantDbContext db,
        SmsTemplateRenderer templateRenderer,
        ISmsService smsService,
        ISmsQueueService smsQueueService,
        ILogger<SmsReminderEnqueuer> logger)
    {
        _db = db;
        _templateRenderer = templateRenderer;
        _smsService = smsService;
        _smsQueueService = smsQueueService;
        _logger = logger;
    }

    public async Task EnqueueForAppointmentAsync(int appointmentId)
    {
        var appointment = await _db.Appointment
            .Include(a => a.Client)
            .Include(a => a.Service)
            .Include(a => a.Specialist)
            .Include(a => a.AppointmentServices)
                .ThenInclude(aps => aps.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            _logger.LogWarning("SMS reminder enqueue: ჯავშანი ვერ მოიძებნა {AppointmentId}", appointmentId);
            return;
        }

        var phone = appointment.Client?.Phone?.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            _logger.LogWarning(
                "SMS reminder enqueue: კლიენტის ტელეფონი ცარიელია (ჯავშანი {AppointmentId})",
                appointmentId);
            return;
        }

        var now = DateTime.UtcNow;
        // DayBefore reminders are owned by DailyAppointmentReminderWorker (14:00 Tbilisi sweep)
        // and are NOT enqueued here. Only the 2h-before reminder is per-appointment.
        var schedules = new[]
        {
            (Type: ReminderType.HoursBefore, ScheduledAt: appointment.StartTime.AddHours(-2))
        };

        foreach (var (type, scheduledAt) in schedules)
        {
            if (scheduledAt <= now)
            {
                _logger.LogInformation(
                    "SMS reminder {Type} გამოტოვებულია — დრო წარსულშია (ჯავშანი {AppointmentId})",
                    type, appointmentId);
                continue;
            }

            string message;
            try
            {
                message = await _templateRenderer.RenderAsync(type, appointment, appointment.Client!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "SMS template render ჩავარდა — reminder {Type} გამოტოვებული (ჯავშანი {AppointmentId})",
                    type, appointmentId);
                continue;
            }

            _db.SmsReminder.Add(new SmsReminder
            {
                AppointmentId = appointmentId,
                Phone = phone,
                Message = message,
                Type = type,
                ScheduledAt = scheduledAt,
                Status = ReminderStatus.Pending,
                MaxRetries = 3,
                CreatedAt = now
            });
        }

        await _db.SaveChangesAsync();
    }

    public async Task CancelPendingForAppointmentAsync(int appointmentId)
    {
        var pending = await _db.SmsReminder
            .Where(r => r.AppointmentId == appointmentId && r.Status == ReminderStatus.Pending)
            .ToListAsync();

        if (pending.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var r in pending)
        {
            r.Status = ReminderStatus.Cancelled;
            r.UpdatedAt = now;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation(
            "SMS reminders გაუქმდა (ჯავშანი {AppointmentId}, რაოდენობა {Count})",
            appointmentId, pending.Count);
    }

    public async Task<SmsTemplateDto> GetTemplateAsync(ReminderType type)
    {
        var templateKey = type switch
        {
            ReminderType.DayBefore => "sms.template.dayBefore",
            ReminderType.HoursBefore => "sms.template.hoursBefore",
            ReminderType.DailySweep => "sms.template.dailySweep",
            _ => throw new ValidationException("type", $"უცნობი reminder type: {type}")
        };

        var settings = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == templateKey || s.Key == "sms.clinicName")
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        var template = settings.GetValueOrDefault(templateKey)
            ?? throw new NotFoundException($"SMS template არ მოიძებნა: {templateKey}");
        var clinicName = settings.GetValueOrDefault("sms.clinicName") ?? string.Empty;

        return new SmsTemplateDto(type, template, clinicName);
    }

    public async Task<SendRemindersResultDto> SendManualRemindersAsync(int[] appointmentIds, ReminderType type)
    {
        if (appointmentIds is null || appointmentIds.Length == 0)
            throw new ValidationException("appointmentIds", "მინიმუმ ერთი ჯავშანი უნდა იყოს არჩეული");

        if (!await _smsQueueService.IsSmsEnabledAsync())
            throw new BusinessException("SMS გაგზავნა გათიშულია (sms.enabled = false)", 409);

        var distinctIds = appointmentIds.Distinct().ToList();

        var appointments = await _db.Appointment
            .Include(a => a.Client)
            .Include(a => a.Service)
            .Include(a => a.Specialist)
            .Include(a => a.AppointmentServices)
                .ThenInclude(aps => aps.Service)
            .Where(a => distinctIds.Contains(a.Id))
            .ToListAsync();

        int sent = 0, failed = 0, skippedNoPhone = 0;
        var foundIds = appointments.Select(a => a.Id).ToHashSet();
        var skippedNotFound = distinctIds.Count - foundIds.Count;
        var errors = new System.Collections.Concurrent.ConcurrentBag<string>();

        // Phase 1: Template render (sequential — DbContext thread-safe არაა)
        var payloads = new List<(int AppointmentId, string Phone, string Message)>();
        foreach (var appointment in appointments)
        {
            var phone = appointment.Client?.Phone?.Trim();
            if (string.IsNullOrWhiteSpace(phone))
            {
                skippedNoPhone++;
                continue;
            }

            try
            {
                var message = await _templateRenderer.RenderAsync(type, appointment, appointment.Client!);
                payloads.Add((appointment.Id, phone, message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Manual SMS template render ჩავარდა (ჯავშანი {AppointmentId})",
                    appointment.Id);
                failed++;
                errors.Add($"#{appointment.Id}: template render error");
            }
        }

        // Phase 2: პარალელური გაგზავნა — Task.WhenAll, max 5 concurrent რომ provider-ის
        // rate limit-ში არ ჩავარდეთ.
        using var gate = new SemaphoreSlim(5);
        var sendTasks = payloads.Select(async p =>
        {
            await gate.WaitAsync();
            try
            {
                await _smsService.SendSmsAsync(p.Phone, p.Message);
                return (Success: true, Error: (string?)null, AppointmentId: p.AppointmentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Manual SMS გაგზავნა ჩავარდა (ჯავშანი {AppointmentId})",
                    p.AppointmentId);
                return (Success: false, Error: (string?)ex.Message, AppointmentId: p.AppointmentId);
            }
            finally
            {
                gate.Release();
            }
        });

        var results = await Task.WhenAll(sendTasks);
        foreach (var r in results)
        {
            if (r.Success) sent++;
            else
            {
                failed++;
                errors.Add($"#{r.AppointmentId}: {r.Error}");
            }
        }

        _logger.LogInformation(
            "Manual SMS reminders: requested={Requested} sent={Sent} failed={Failed} " +
            "skippedNoPhone={NoPhone} skippedNotFound={NotFound}",
            distinctIds.Count, sent, failed, skippedNoPhone, skippedNotFound);

        return new SendRemindersResultDto(sent, failed, skippedNoPhone, skippedNotFound, errors.ToArray());
    }
}
