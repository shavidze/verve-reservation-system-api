namespace Javshani.Application.DTOs.EpilationReminders;

public record EpilationReminderDto(
    int ClientId,
    string ClientName,
    string ClientPhone,
    int AppointmentId,
    DateTime LastVisit,
    string ServiceName,
    string? SpecialistName,
    int DaysSinceLastVisit,
    int DaysUntilDue
);
