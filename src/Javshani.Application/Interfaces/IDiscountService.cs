namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Discounts;
using Javshani.Domain.Entities;

public interface IDiscountService
{
    Task<List<DiscountCodeDto>> GetAllAsync();
    Task<DiscountCodeDto> CreateAsync(CreateDiscountRequest request, int createdByUserId);
    Task DeactivateAsync(int id);
    Task<ValidateDiscountResponse> ValidateAsync(ValidateDiscountRequest request);

    // Code-based: applies a saved DiscountCode to an appointment
    Task<AppointmentDiscount?> ApplyAsync(string code, int appointmentId, decimal totalPrice,
        int changedByUserId = 0, string changedByName = "");

    // Manual (ad-hoc): applies a one-off discount without a code
    Task<AppointmentDiscount> ApplyManualAsync(int appointmentId, ManualDiscountDto manual, decimal totalPrice,
        int changedByUserId = 0, string changedByName = "");

    // Removes an existing discount from an appointment
    Task RemoveAsync(int appointmentId, int changedByUserId = 0, string changedByName = "");

    // Reports
    Task<DiscountReportDto> GetReportAsync(DateTime startDate, DateTime endDate);
}
