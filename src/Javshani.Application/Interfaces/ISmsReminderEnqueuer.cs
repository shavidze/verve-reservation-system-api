namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Sms;
using Javshani.Domain.Enums;

public interface ISmsReminderEnqueuer
{
    Task EnqueueForAppointmentAsync(int appointmentId);
    Task CancelPendingForAppointmentAsync(int appointmentId);
    Task<SendRemindersResultDto> SendManualRemindersAsync(int[] appointmentIds, ReminderType type);
    Task<SmsTemplateDto> GetTemplateAsync(ReminderType type);
}
