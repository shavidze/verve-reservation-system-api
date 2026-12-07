namespace Javshani.Application.Sms;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Common.Time;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class SmsTemplateRenderer
{
    private const int UcsTwoSmsCharCeiling = 70;

    private readonly TenantDbContext _db;
    private readonly ILogger<SmsTemplateRenderer> _logger;

    public SmsTemplateRenderer(TenantDbContext db, ILogger<SmsTemplateRenderer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<string> RenderAsync(ReminderType type, Appointment appointment, Client client)
    {
        var templateKey = type switch
        {
            ReminderType.DayBefore => "sms.template.dayBefore",
            ReminderType.HoursBefore => "sms.template.hoursBefore",
            ReminderType.DailySweep => "sms.template.dailySweep",
            _ => throw new InvalidOperationException($"უცნობი reminder type: {type}")
        };

        var settings = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == templateKey || s.Key == "sms.clinicName")
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        var template = settings.GetValueOrDefault(templateKey)
            ?? throw new InvalidOperationException($"SMS template არ მოიძებნა: {templateKey}");

        return await RenderAsync(template, appointment, client);
    }

    public async Task<string> RenderAsync(string template, Appointment appointment, Client client)
    {
        var clinicName = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == "sms.clinicName")
            .Select(s => s.Value)
            .FirstOrDefaultAsync() ?? string.Empty;

        var tbilisi = TimeZoneHelper.ToTbilisi(appointment.StartTime);
        var serviceName = appointment.Service?.Name ?? string.Empty;
        var servicesList = appointment.AppointmentServices?.Count > 0
            ? string.Join(", ", appointment.AppointmentServices
                .OrderBy(s => s.SortOrder)
                .Select(s => s.Service?.Name ?? string.Empty)
                .Where(n => !string.IsNullOrWhiteSpace(n)))
            : serviceName;
        var specialistName = appointment.Specialist != null
            ? $"{appointment.Specialist.FirstName} {appointment.Specialist.LastName}".Trim()
            : string.Empty;
        var specialty = appointment.Specialist?.Specialty?.Trim() ?? string.Empty;

        var message = template
            .Replace("{clinicName}", clinicName)
            .Replace("{clientFirstName}", client.FirstName ?? string.Empty)
            .Replace("{time}", tbilisi.ToString("HH:mm"))
            .Replace("{date}", tbilisi.ToString("dd.MM.yyyy"))
            .Replace("{services}", servicesList)
            .Replace("{service}", Truncate(serviceName, 30))
            .Replace("{specialty}", specialty)
            .Replace("{specialist}", specialistName);

        if (message.Length > UcsTwoSmsCharCeiling)
        {
            _logger.LogWarning(
                "SMS template გადააჭარბა 70 სიმბოლოს (UCS-2 ლიმიტი): {Length} სიმბოლო. " +
                "შემოკლეთ template ან placeholder-ები.",
                message.Length);
        }

        return message;
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];
}
