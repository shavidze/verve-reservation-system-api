namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Analytics;
using Javshani.Application.Interfaces;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class AnalyticsService : IAnalyticsService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(TenantDbContext db, ILogger<AnalyticsService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<TopClientsResult> GetTopClientsAsync(DateTime startDate, DateTime endDate, int top = 20)
    {
        var endExclusive = endDate.Date.AddDays(1);

        var clients = await _db.Appointment.AsNoTracking()
            .Where(a => a.StartTime >= startDate
                && a.StartTime < endExclusive
                && a.Status == AppointmentStatus.Completed
                && a.PaymentMethod != null)
            .GroupBy(a => new { a.ClientId, a.Client.FirstName, a.Client.LastName, a.Client.Phone })
            .Select(g => new TopClientDto
            {
                ClientId = g.Key.ClientId,
                ClientName = g.Key.FirstName + " " + g.Key.LastName,
                ClientPhone = g.Key.Phone,
                AppointmentCount = g.Count(),
                TotalRevenue = g.Sum(a => a.PaymentAmount ?? 0m),
                LastVisit = g.Max(a => a.StartTime)
            })
            .OrderByDescending(c => c.TotalRevenue)
            .Take(top)
            .ToListAsync();

        var topClientIds = clients.Select(c => c.ClientId).ToList();

        var appointments = await _db.Appointment.AsNoTracking()
            .Where(a => topClientIds.Contains(a.ClientId)
                && a.StartTime >= startDate
                && a.StartTime < endExclusive
                && a.Status == AppointmentStatus.Completed
                && a.PaymentMethod != null)
            .OrderBy(a => a.ClientId).ThenByDescending(a => a.StartTime)
            .Select(a => new TopClientAppointmentDto
            {
                AppointmentId = a.Id,
                ClientId = a.ClientId,
                ServiceName = a.Service.Name,
                SpecialistName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                StartTime = a.StartTime,
                Amount = a.PaymentAmount ?? 0m,
                PaymentMethod = a.PaymentMethod.HasValue ? a.PaymentMethod.Value.ToString().ToUpper() : null
            })
            .ToListAsync();

        return new TopClientsResult(clients, appointments);
    }

    public async Task<List<PassiveClientDto>> GetPassiveClientsAsync(int inactiveDays = 30)
    {
        var cutoff = DateTime.UtcNow.AddDays(-inactiveDays);
        var now = DateTime.UtcNow;

        return await _db.Appointment.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Scheduled)
            .GroupBy(a => new { a.ClientId, a.Client.FirstName, a.Client.LastName, a.Client.Phone })
            .Where(g => g.Max(a => a.StartTime) < cutoff)
            .Select(g => new PassiveClientDto
            {
                ClientId = g.Key.ClientId,
                ClientName = g.Key.FirstName + " " + g.Key.LastName,
                ClientPhone = g.Key.Phone,
                LastVisit = g.Max(a => a.StartTime),
                TotalAppointments = g.Count(),
                DaysSinceLastVisit = (int)(now - g.Max(a => a.StartTime)).TotalDays
            })
            .OrderByDescending(x => x.LastVisit)
            .ToListAsync();
    }

    public async Task<List<SpecialistPerformanceDto>> GetSpecialistPerformanceAsync(DateTime startDate, DateTime endDate)
    {
        var endExclusive = endDate.Date.AddDays(1);

        return await _db.Specialist.AsNoTracking()
            .Where(sp => sp.IsActive)
            .Select(sp => new SpecialistPerformanceDto
            {
                SpecialistId = sp.Id,
                SpecialistName = (sp.FirstName + " " + sp.LastName).Trim(),
                SpecialistColor = sp.Color,
                CompletedCount = sp.Appointments.Count(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.Completed),
                CancelledCount = sp.Appointments.Count(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.Cancelled),
                NoShowCount = sp.Appointments.Count(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.NoShow),
                TotalRevenue = sp.Appointments
                    .Where(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.Completed && a.PaymentMethod != null)
                    .Sum(a => a.PaymentAmount ?? 0m),
                UniqueClients = sp.Appointments
                    .Where(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.Completed)
                    .Select(a => a.ClientId).Distinct().Count(),
                WorkingDays = sp.Appointments
                    .Where(a => a.StartTime >= startDate && a.StartTime < endExclusive && a.Status == AppointmentStatus.Completed)
                    .Select(a => a.StartTime.Date).Distinct().Count()
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ToListAsync();
    }

    private sealed record RetentionVisit(
        int ClientId,
        string ClientName,
        string ClientPhone,
        int? SpecialistId,
        string? SpecialistName,
        string? SpecialistColor,
        string ServiceName,
        DateTime StartTime);

    private const int MaxVisitBucket = 5;

    public async Task<ClientRetentionResult> GetClientRetentionAsync(
        DateTime startDate, DateTime endDate, int? specialistId, List<int>? serviceIds)
    {
        var endExclusive = endDate.Date.AddDays(1);

        // მხოლოდ ჩატარებული ვიზიტები — Scheduled / Cancelled / NoShow არ ითვლება.
        var query = _db.Appointment.AsNoTracking()
            .Where(a => a.StartTime >= startDate
                && a.StartTime < endExclusive
                && a.Status == AppointmentStatus.Completed);

        if (specialistId.HasValue)
            query = query.Where(a => a.SpecialistId == specialistId.Value);
        if (serviceIds is { Count: > 0 })
            query = query.Where(a => serviceIds.Contains(a.ServiceId)
                || a.AppointmentServices.Any(s => serviceIds.Contains(s.ServiceId)));

        var visits = await query
            .Select(a => new RetentionVisit(
                a.ClientId,
                a.Client.FirstName + " " + a.Client.LastName,
                a.Client.Phone,
                a.SpecialistId,
                a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                a.Specialist != null ? a.Specialist.Color : null,
                a.Service.Name,
                a.StartTime))
            .ToListAsync();

        // კლიენტის ბოლო ჩატარებული ვიზიტი დღემდე — ნებისმიერ სპეციალისტთან და პროცედურაზე.
        // თუ ის არ არის ერთადერთ ვიზიტზე გვიან, კლიენტი "აღარ მოვიდა".
        var clientIds = visits.Select(v => v.ClientId).Distinct().ToList();
        var lastCompleted = await _db.Appointment.AsNoTracking()
            .Where(a => clientIds.Contains(a.ClientId) && a.Status == AppointmentStatus.Completed)
            .GroupBy(a => a.ClientId)
            .Select(g => new { ClientId = g.Key, Last = g.Max(a => a.StartTime) })
            .ToDictionaryAsync(x => x.ClientId, x => x.Last);

        bool IsLost(RetentionVisit onlyVisit) => lastCompleted[onlyVisit.ClientId] <= onlyVisit.StartTime;

        T BuildStats<T>(IEnumerable<RetentionVisit> rows) where T : ClientRetentionStatsDto, new()
        {
            var perClient = rows.GroupBy(v => v.ClientId).ToList();
            var oneTime = perClient.Where(g => g.Count() == 1).ToList();
            return new T
            {
                TotalClients = perClient.Count,
                OneTimeClients = oneTime.Count,
                RepeatClients = perClient.Count - oneTime.Count,
                LostClients = oneTime.Count(g => IsLost(g.Single()))
            };
        }

        var summary = BuildStats<ClientRetentionStatsDto>(visits);

        var visitCounts = visits.GroupBy(v => v.ClientId).Select(g => g.Count()).ToList();
        var distribution = Enumerable.Range(1, MaxVisitBucket)
            .Select(n => new VisitCountBucketDto { Visits = n, Clients = visitCounts.Count(c => c == n) })
            .Append(new VisitCountBucketDto
            {
                Visits = MaxVisitBucket,
                IsOrMore = true,
                Clients = visitCounts.Count(c => c > MaxVisitBucket)
            })
            .ToList();

        var bySpecialist = visits
            .Where(v => v.SpecialistId.HasValue)
            .GroupBy(v => new { Id = v.SpecialistId!.Value, v.SpecialistName, v.SpecialistColor })
            .Select(g =>
            {
                var stats = BuildStats<SpecialistRetentionDto>(g);
                stats.SpecialistId = g.Key.Id;
                stats.SpecialistName = g.Key.SpecialistName ?? "";
                stats.SpecialistColor = g.Key.SpecialistColor;
                return stats;
            })
            .OrderByDescending(s => s.TotalClients)
            .ToList();

        var lostClients = visits
            .GroupBy(v => v.ClientId)
            .Where(g => g.Count() == 1 && IsLost(g.Single()))
            .Select(g => g.Single())
            .OrderByDescending(v => v.StartTime)
            .Select(v => new LostClientDto
            {
                ClientId = v.ClientId,
                ClientName = v.ClientName,
                ClientPhone = v.ClientPhone,
                VisitDate = v.StartTime,
                ServiceName = v.ServiceName,
                SpecialistName = v.SpecialistName
            })
            .ToList();

        return new ClientRetentionResult(summary, distribution, bySpecialist, lostClients);
    }
}
