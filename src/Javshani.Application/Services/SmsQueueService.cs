namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Javshani.Application.DTOs.Sms;
using Javshani.Application.Interfaces;
using Javshani.Common.Time;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class SmsQueueService : ISmsQueueService
{
    private readonly TenantDbContext _db;

    public SmsQueueService(TenantDbContext db)
    {
        _db = db;
    }

    public async Task<SmsQueueStatusDto> GetQueueStatusAsync()
    {
        var todayStartUtc = TimeZoneHelper.TbilisiTodayStartUtc();
        var todayEndUtc = TimeZoneHelper.TbilisiTomorrowStartUtc();

        var pendingCount = await _db.SmsReminder
            .CountAsync(r => r.Status == ReminderStatus.Pending);

        var queuedCount = await _db.SmsReminder
            .CountAsync(r => r.Status == ReminderStatus.Queued);

        var sentToday = await _db.SmsReminder
            .CountAsync(r =>
                r.Status == ReminderStatus.Sent &&
                r.SentAt != null &&
                r.SentAt >= todayStartUtc &&
                r.SentAt < todayEndUtc);

        var failedToday = await _db.SmsReminder
            .CountAsync(r =>
                r.Status == ReminderStatus.Failed &&
                r.UpdatedAt != null &&
                r.UpdatedAt >= todayStartUtc &&
                r.UpdatedAt < todayEndUtc);

        var enabled = await IsSmsEnabledAsync();

        return new SmsQueueStatusDto(pendingCount, queuedCount, sentToday, failedToday, enabled);
    }

    public async Task<bool> IsSmsEnabledAsync()
    {
        var setting = await _db.Setting.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "sms.enabled");

        if (setting is null) return true;
        return string.Equals(setting.Value, "true", StringComparison.OrdinalIgnoreCase);
    }

    public async Task SetSmsEnabledAsync(bool enabled)
    {
        var setting = await _db.Setting.FirstOrDefaultAsync(s => s.Key == "sms.enabled");
        var value = enabled ? "true" : "false";

        if (setting is null)
        {
            _db.Setting.Add(new Setting { Key = "sms.enabled", Value = value });
        }
        else
        {
            setting.Value = value;
        }

        await _db.SaveChangesAsync();
    }
}
