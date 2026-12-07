namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Payments;

public interface IPaymentService
{
    Task MarkPaymentAsync(MarkPaymentRequest request, bool isSuperAdmin = false);
    Task BatchMarkPaymentAsync(BatchMarkPaymentRequest request);
    Task<List<UnpaidAppointmentDto>> GetUnpaidAppointmentsAsync(DateTime? startDate = null, DateTime? endDate = null, int? specialistId = null);
}
