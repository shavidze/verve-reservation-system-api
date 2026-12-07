namespace Javshani.Application.DTOs.Sms;

using Javshani.Domain.Enums;

public record SmsQueueStatusDto(
    int PendingCount,
    int QueuedCount,
    int SentToday,
    int FailedToday,
    bool Enabled
);

public record SendTestSmsDto(string Phone, string Message);

public record SetSmsEnabledRequest(bool Enabled);

public record SendRemindersRequest(int[] AppointmentIds, ReminderType Type = ReminderType.DailySweep);

public record SendRemindersResultDto(
    int Sent,
    int Failed,
    int SkippedNoPhone,
    int SkippedNotFound,
    string[] Errors
);

public record SmsTemplateDto(ReminderType Type, string Template, string ClinicName);
