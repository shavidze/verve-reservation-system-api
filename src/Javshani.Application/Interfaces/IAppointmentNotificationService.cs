namespace Javshani.Application.Interfaces;

public interface IAppointmentNotificationService
{
    Task SendCreatedAsync(int appointmentId);
}
