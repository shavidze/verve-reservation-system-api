namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Appointments;
using Javshani.Common.Models;

public interface IAppointmentService
{
    Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentFilterRequest filter);
    Task<AppointmentDetailDto> GetAppointmentByIdAsync(int id);
    Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request, int changedByUserId = 0, string changedByName = "");
    Task<AppointmentDto> UpdateAppointmentAsync(int id, UpdateAppointmentRequest request, int changedByUserId = 0, string changedByName = "", bool isSuperAdmin = false);
    Task<List<AppointmentHistoryDto>> GetAppointmentHistoryAsync(int appointmentId);
    Task DeleteAppointmentAsync(int id, int userId, string userName);
    Task<List<AppointmentDto>> GetByDateRangeAsync(DateTime startDate, DateTime endDate, int? specialistId = null, string? status = null);
}
