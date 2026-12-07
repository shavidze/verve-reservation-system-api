namespace Javshani.Application.Services;

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Javshani.Application.DTOs.EpilationReminders;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Time;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class EpilationReminderService : IEpilationReminderService
{
    // ეპილაცია მეორდება ყოველ 21 დღეში — კლიენტს ვურეკავთ ერთი დღით ადრე (მე-20 დღეს).
    private const int RepeatIntervalDays = 21;
    private const int CallDaysBefore = 1;

    // ვიზიტი ითვლება ეპილაციად, თუ მის რომელიმე სერვისს (მთავარს ან დამატებითს)
    // სახელში აქვს "ეპილაცია" ან "ლაზერ".
    private static readonly Expression<Func<Appointment, bool>> IsEpilation = a =>
        a.Service.Name.Contains("ეპილაცია")
        || a.Service.Name.Contains("ლაზერ")
        || a.AppointmentServices.Any(s =>
            s.Service.Name.Contains("ეპილაცია") || s.Service.Name.Contains("ლაზერ"));

    private readonly TenantDbContext _db;

    public EpilationReminderService(TenantDbContext db)
    {
        _db = db;
    }

    public async Task<List<EpilationReminderDto>> GetDueAsync()
    {
        var todayTbilisi = TimeZoneHelper.ToTbilisi(DateTime.UtcNow).Date;
        // მხოლოდ ის კლიენტები, ვისაც ხვალ უწევს მოსვლა (ბოლო ეპილაციიდან ზუსტად მე-20 დღე).
        var callDay = RepeatIntervalDays - CallDaysBefore;
        // ერთი დღის მარაგი, რადგან StartTime UTC-შია, დღეებს კი თბილისის დროით ვითვლით.
        var cutoffUtc = TimeZoneHelper.ToUtc(todayTbilisi.AddDays(-callDay - 1));

        var visits = await _db.Appointment.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Completed && a.StartTime >= cutoffUtc)
            .Where(IsEpilation)
            .Select(a => new
            {
                a.Id,
                a.ClientId,
                ClientName = (a.Client.FirstName + " " + a.Client.LastName).Trim(),
                ClientPhone = a.Client.Phone,
                a.StartTime,
                ServiceName = a.Service.Name,
                SpecialistName = a.Specialist != null
                    ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim()
                    : null
            })
            .ToListAsync();

        // თითოეული კლიენტის ბოლო ჩატარებული ეპილაცია.
        var lastVisits = visits
            .GroupBy(v => v.ClientId)
            .Select(g => g.OrderByDescending(v => v.StartTime).First())
            .Select(v => new
            {
                Visit = v,
                DaysSince = (todayTbilisi - TimeZoneHelper.ToTbilisi(v.StartTime).Date).Days
            })
            .Where(x => x.DaysSince == callDay)
            .ToList();

        if (lastVisits.Count == 0)
            return [];

        var appointmentIds = lastVisits.Select(x => x.Visit.Id).ToList();
        var clientIds = lastVisits.Select(x => x.Visit.ClientId).ToList();

        var calledIds = await _db.EpilationReminderCall.AsNoTracking()
            .Where(c => appointmentIds.Contains(c.AppointmentId))
            .Select(c => c.AppointmentId)
            .ToListAsync();

        // ვისაც შემდეგი ეპილაცია უკვე ჩაწერილი აქვს, იმას დარეკვა აღარ სჭირდება.
        var bookedClientIds = await _db.Appointment.AsNoTracking()
            .Where(a => clientIds.Contains(a.ClientId)
                && a.Status == AppointmentStatus.Scheduled
                && a.StartTime >= cutoffUtc)
            .Where(IsEpilation)
            .Select(a => new { a.ClientId, a.StartTime })
            .ToListAsync();

        var calledSet = calledIds.ToHashSet();

        return lastVisits
            .Where(x => !calledSet.Contains(x.Visit.Id))
            .Where(x => !bookedClientIds.Any(b => b.ClientId == x.Visit.ClientId && b.StartTime > x.Visit.StartTime))
            .OrderBy(x => x.Visit.ClientName)
            .Select(x => new EpilationReminderDto(
                x.Visit.ClientId,
                x.Visit.ClientName,
                x.Visit.ClientPhone,
                x.Visit.Id,
                x.Visit.StartTime,
                x.Visit.ServiceName,
                x.Visit.SpecialistName,
                x.DaysSince,
                RepeatIntervalDays - x.DaysSince))
            .ToList();
    }

    public async Task MarkCalledAsync(int appointmentId, int userId, string userName)
    {
        var appointment = await _db.Appointment.AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .Select(a => new { a.Id, a.ClientId })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("ჯავშანი", appointmentId);

        var alreadyCalled = await _db.EpilationReminderCall
            .AnyAsync(c => c.AppointmentId == appointmentId);
        if (alreadyCalled)
            return;

        _db.EpilationReminderCall.Add(new EpilationReminderCall
        {
            ClientId = appointment.ClientId,
            AppointmentId = appointment.Id,
            CalledByUserId = userId == 0 ? null : userId,
            CalledByName = userName,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
    }
}
