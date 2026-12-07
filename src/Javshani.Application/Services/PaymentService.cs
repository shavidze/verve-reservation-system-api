namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Payments;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class PaymentService : IPaymentService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(TenantDbContext db, ILogger<PaymentService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task MarkPaymentAsync(MarkPaymentRequest request, bool isSuperAdmin = false)
    {
        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var newMethod))
            throw new ValidationException("paymentMethod", "გადახდის მეთოდი უნდა იყოს CASH ან CARD");

        var appointment = await _db.Appointment
            .Include(a => a.AppointmentServices)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == request.AppointmentId)
            ?? throw new NotFoundException("ჯავშანი", request.AppointmentId);

        if (appointment.PaymentMethod is not null && appointment.PaymentMethod != newMethod && !isSuperAdmin)
            throw new ValidationException("paymentMethod", "გადახდის მეთოდის ცვლილების უფლება არ გაქვთ");

        var grossTotal = appointment.AppointmentServices.Any()
            ? appointment.AppointmentServices.Sum(s => s.Price)
            : appointment.Service.Price;

        // Subtract any active discount (code-based or manual)
        var existingDiscount = await _db.AppointmentDiscount
            .AsNoTracking()
            .FirstOrDefaultAsync(ad => ad.AppointmentId == request.AppointmentId);
        var discountAmount = existingDiscount?.DiscountAmount ?? 0m;

        if (request.Amount is < 0)
            throw new ValidationException("amount", "თანხა არ შეიძლება იყოს უარყოფითი");

        appointment.PaymentMethod = newMethod;
        appointment.PaymentAmount = request.Amount ?? Math.Max(0, grossTotal - discountAmount);
        appointment.PaidAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _logger.LogInformation("გადახდა მონიშნულია: {AppointmentId}, მეთოდი: {Method}, თანხა: {Amount}", request.AppointmentId, request.PaymentMethod, appointment.PaymentAmount);
    }

    public async Task BatchMarkPaymentAsync(BatchMarkPaymentRequest request)
    {
        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var method))
            throw new ValidationException("paymentMethod", "გადახდის მეთოდი უნდა იყოს CASH ან CARD");

        var appointments = await _db.Appointment
            .Include(a => a.AppointmentServices)
            .Include(a => a.Service)
            .Where(a => request.AppointmentIds.Contains(a.Id) && a.PaymentMethod == null)
            .ToListAsync();

        var ids = appointments.Select(a => a.Id).ToList();
        var discountsByApt = await _db.AppointmentDiscount
            .AsNoTracking()
            .Where(ad => ids.Contains(ad.AppointmentId))
            .ToDictionaryAsync(ad => ad.AppointmentId, ad => ad.DiscountAmount);

        foreach (var appointment in appointments)
        {
            var grossTotal = appointment.AppointmentServices.Any()
                ? appointment.AppointmentServices.Sum(s => s.Price)
                : appointment.Service.Price;
            var discountAmount = discountsByApt.GetValueOrDefault(appointment.Id, 0m);

            appointment.PaymentMethod = method;
            appointment.PaymentAmount = Math.Max(0, grossTotal - discountAmount);
            appointment.PaidAt = DateTime.UtcNow;
            appointment.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("ჯგუფური გადახდა მონიშნულია: {Count} ჯავშანი, მეთოდი: {Method}", appointments.Count, request.PaymentMethod);
    }

    public async Task<List<UnpaidAppointmentDto>> GetUnpaidAppointmentsAsync(DateTime? startDate = null, DateTime? endDate = null, int? specialistId = null)
    {
        var query = _db.Appointment.AsNoTracking()
            .Where(a => a.PaymentMethod == null
                && (a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Scheduled));

        if (startDate.HasValue)
            query = query.Where(a => a.StartTime >= startDate.Value);
        if (endDate.HasValue)
            query = query.Where(a => a.StartTime <= endDate.Value);
        if (specialistId.HasValue)
            query = query.Where(a => a.SpecialistId == specialistId.Value);

        var rows = await query
            .OrderByDescending(a => a.StartTime)
            .Select(a => new UnpaidAppointmentDto
            {
                Id = a.Id,
                ClientId = a.ClientId,
                ClientName = a.Client.FirstName + " " + a.Client.LastName,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                SpecialistId = a.SpecialistId,
                SpecialistName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                SpecialistColor = a.Specialist != null ? a.Specialist.Color : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                Status = a.Status.ToString(),
                Notes = a.Notes,
                CreatedAt = a.CreatedAt,
                TotalPrice = a.AppointmentServices.Any()
                    ? a.AppointmentServices.Sum(s => s.Price)
                    : a.Service.Price,
                DiscountAmount = a.Discount != null ? a.Discount.DiscountAmount : (decimal?)null,
                CommissionRate = a.Specialist != null ? a.Specialist.CommissionRate : (decimal?)null
            })
            .ToListAsync();

        foreach (var row in rows)
        {
            row.FinalPrice = Math.Max(0, row.TotalPrice - (row.DiscountAmount ?? 0m));

            if (row.CommissionRate is decimal rate)
            {
                row.SpecialistShareGross = Math.Round(row.TotalPrice * rate / 100m, 2);
                row.SpecialistShareNet = Math.Round(row.FinalPrice * rate / 100m, 2);
            }
        }

        return rows;
    }
}
