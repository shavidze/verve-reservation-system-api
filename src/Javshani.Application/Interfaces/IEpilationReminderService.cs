namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.EpilationReminders;

public interface IEpilationReminderService
{
    Task<List<EpilationReminderDto>> GetDueAsync();
    Task MarkCalledAsync(int appointmentId, int userId, string userName);
}
