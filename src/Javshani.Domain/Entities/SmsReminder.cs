namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

public class SmsReminder : BaseEntity
{
    public int AppointmentId { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ReminderType Type { get; set; }
    public DateTime ScheduledAt { get; set; }
    public ReminderStatus Status { get; set; } = ReminderStatus.Pending;
    public DateTime? SentAt { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;

    public Appointment Appointment { get; set; } = null!;
}
