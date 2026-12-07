namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Reports;
using Javshani.Application.Interfaces;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class ReportService : IReportService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<ReportService> _logger;

    public ReportService(TenantDbContext db, ILogger<ReportService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<RevenueReportDto> GetRevenueReportAsync(ReportFilterRequest filter)
    {
        PaymentMethod? methodFilter = null;
        if (!string.IsNullOrWhiteSpace(filter.PaymentMethod)
            && Enum.TryParse<PaymentMethod>(filter.PaymentMethod, true, out var pm))
        {
            methodFilter = pm;
        }

        var endExclusive = filter.EndDate.Date.AddDays(1);

        var baseQuery = _db.Appointment.AsNoTracking()
            .Where(a => a.StartTime >= filter.StartDate
                && a.StartTime < endExclusive
                && (a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Scheduled));

        if (filter.SpecialistId.HasValue)
            baseQuery = baseQuery.Where(a => a.SpecialistId == filter.SpecialistId.Value);
        if (methodFilter.HasValue)
            baseQuery = baseQuery.Where(a => a.PaymentMethod == methodFilter.Value);

        var summary = await baseQuery
            .GroupBy(a => 1)
            .Select(g => new RevenueSummaryDto
            {
                TotalAppointments = g.Count(),
                TotalRevenue = g.Sum(a => a.PaymentMethod != null ? (a.PaymentAmount ?? 0m) : 0m),
                CashRevenue = g.Sum(a => a.PaymentMethod == PaymentMethod.Cash ? (a.PaymentAmount ?? 0m) : 0m),
                CardRevenue = g.Sum(a => a.PaymentMethod == PaymentMethod.Card ? (a.PaymentAmount ?? 0m) : 0m),
                UnpaidCount = g.Count(a => a.PaymentMethod == null && a.Status == AppointmentStatus.Completed)
            })
            .FirstOrDefaultAsync() ?? new RevenueSummaryDto();

        var bySpecialistQuery = _db.Appointment.AsNoTracking()
            .Where(a => a.StartTime >= filter.StartDate
                && a.StartTime < endExclusive
                && (a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Scheduled));

        if (methodFilter.HasValue)
            bySpecialistQuery = bySpecialistQuery.Where(a => a.PaymentMethod == methodFilter.Value);

        var bySpecialist = await bySpecialistQuery
            .GroupBy(a => new { a.SpecialistId, SpecName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null, SpecColor = a.Specialist != null ? a.Specialist.Color : null })
            .Select(g => new RevenueBySpecialistDto
            {
                SpecialistId = g.Key.SpecialistId,
                SpecialistName = g.Key.SpecName,
                SpecialistColor = g.Key.SpecColor,
                AppointmentCount = g.Count(),
                Revenue = g.Sum(a => a.PaymentMethod != null ? (a.PaymentAmount ?? 0m) : 0m)
            })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync();

        var byDay = await baseQuery
            .GroupBy(a => a.StartTime.Date)
            .Select(g => new RevenueByDayDto
            {
                Date = g.Key,
                AppointmentCount = g.Count(),
                Revenue = g.Sum(a => a.PaymentMethod != null ? (a.PaymentAmount ?? 0m) : 0m)
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        return new RevenueReportDto(summary, bySpecialist, byDay);
    }

    public async Task<List<ProcedureReportItemDto>> GetProcedureReportAsync(ReportFilterRequest filter)
    {
        var endExclusive = filter.EndDate.Date.AddDays(1);

        var query = _db.AppointmentService.AsNoTracking()
            .Where(aps => aps.Appointment.StartTime >= filter.StartDate
                && aps.Appointment.StartTime < endExclusive
                && aps.Appointment.Status == AppointmentStatus.Completed);

        if (filter.SpecialistId.HasValue)
            query = query.Where(aps => aps.Appointment.SpecialistId == filter.SpecialistId.Value);

        return await query
            .GroupBy(aps => new { aps.ServiceId, aps.Service.Name })
            .Select(g => new ProcedureReportItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.Name,
                Count = g.Count(),
                TotalRevenue = g.Sum(x => x.Price),
                AvgDuration = (int)Math.Round(g.Average(x => (double)x.Duration))
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();
    }

    public async Task<List<ProductUsageReportItemDto>> GetProductUsageReportAsync(ReportFilterRequest filter)
    {
        var endExclusive = filter.EndDate.Date.AddDays(1);

        var query = _db.AppointmentServiceProduct.AsNoTracking()
            .Where(asp => asp.AppointmentService.Appointment.StartTime >= filter.StartDate
                && asp.AppointmentService.Appointment.StartTime < endExclusive
                && (asp.AppointmentService.Appointment.Status == AppointmentStatus.Completed
                    || asp.AppointmentService.Appointment.Status == AppointmentStatus.Scheduled));

        if (filter.SpecialistId.HasValue)
            query = query.Where(asp => asp.AppointmentService.Appointment.SpecialistId == filter.SpecialistId.Value);

        return await query
            .GroupBy(asp => new
            {
                asp.ProductId,
                ProductName = asp.Product.Name,
                asp.Product.Brand,
                asp.Product.Unit,
                asp.Product.StockQuantity,
                asp.Product.LowStockThreshold
            })
            .Select(g => new ProductUsageReportItemDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                Brand = g.Key.Brand,
                Unit = g.Key.Unit,
                TotalUsed = g.Sum(x => x.Quantity),
                TotalCost = g.Sum(x => x.Quantity * x.UnitPrice),
                StockQuantity = g.Key.StockQuantity,
                LowStockThreshold = g.Key.LowStockThreshold,
                IsLowStock = g.Key.StockQuantity <= g.Key.LowStockThreshold
            })
            .OrderByDescending(x => x.TotalUsed)
            .ToListAsync();
    }

    public async Task<FullReportDto> GetFullReportAsync(ReportFilterRequest filter)
    {
        var revenue = await GetRevenueReportAsync(filter);
        var procedures = await GetProcedureReportAsync(filter);
        var products = await GetProductUsageReportAsync(filter);

        return new FullReportDto(revenue, procedures, products);
    }
}
