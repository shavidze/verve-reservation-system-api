namespace Javshani.Application.Services;

using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.VisitRecords;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Common.Time;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public partial class VisitRecordService : IVisitRecordService
{
    // მინისტრის ბრძანება №64/ნ (2023-08-24): ვიზიტის დასრულებიდან 14 კალენდარული დღე.
    private const int DeadlineDays = 14;
    private const int DueSoonDays = 3;
    private const int MaxSecondaryDiagnoses = 10;
    private const int MaxProcedures = 30;

    private const string DuplicatePersonalNumber = "ეს პირადი ნომერი სხვა კლიენტს უკვე აქვს მითითებული";

    private const string DuplicateDoctorNumber = "ეს პირადი ნომერი სხვა ექიმს უკვე აქვს მითითებული";
    private const decimal MaxPrice = 1_000_000m;

    private const string StatePending = "Pending";
    private const string StateSubmitted = "Submitted";
    private const string StateExempt = "Exempt";

    private readonly TenantDbContext _db;
    private readonly ILogger<VisitRecordService> _logger;

    public VisitRecordService(TenantDbContext db, ILogger<VisitRecordService> logger)
    {
        _db = db;
        _logger = logger;
    }

    [GeneratedRegex(@"^[A-Z][0-9]{2}(\.[0-9]{1,2})?$")]
    private static partial Regex Icd10Pattern();

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9.\-]{0,19}$")]
    private static partial Regex NcspPattern();

    [GeneratedRegex(@"^[0-9]{11}$")]
    private static partial Regex PersonalNumberPattern();

    public async Task<PagedResult<VisitRecordListItemDto>> GetListAsync(VisitRecordFilterRequest filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = CompletedVisits().Where(FilterByState(filter.State));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(v =>
                EF.Functions.Like(v.Appointment.Client.FirstName + " " + v.Appointment.Client.LastName, $"%{s}%") ||
                EF.Functions.Like(v.Appointment.Client.Phone, $"%{s}%"));
        }

        var totalCount = await query.CountAsync();

        // მოსამზადებელში ჯერ ყველაზე ახლო ვადა, დანარჩენში ჯერ ყველაზე ახალი ვიზიტი.
        var ordered = filter.State == StatePending
            ? query.OrderBy(v => v.Appointment.EndTime).ThenBy(v => v.Appointment.Id)
            : query.OrderByDescending(v => v.Appointment.EndTime).ThenByDescending(v => v.Appointment.Id);

        var visits = await LoadAsync(ordered.Skip((page - 1) * pageSize).Take(pageSize));

        // დიაგნოზი სიაში განზრახ არ ბრუნდება: მისი ნახვა ჟურნალში პაციენტის მიხედვით უნდა ჩაიწეროს.
        return new PagedResult<VisitRecordListItemDto>
        {
            Items = visits.Select(v => new VisitRecordListItemDto(
                v.AppointmentId,
                v.ClientId,
                v.ClientName,
                v.SpecialistName,
                v.End,
                v.EffectiveProcedures.Select(p => p.Name).ToList(),
                v.State,
                v.Deadline,
                v.DaysLeft,
                v.Record?.SubmittedAt,
                v.Missing)).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<VisitRecordSummaryDto> GetSummaryAsync()
    {
        var today = TimeZoneHelper.ToTbilisi(DateTime.UtcNow).Date;
        // ვადის ბოლო დღე ჯერ ვადაშია, ვადაგასულია მხოლოდ მომდევნო დღიდან.
        var overdueBefore = TimeZoneHelper.ToUtc(today.AddDays(-DeadlineDays));
        var dueSoonBefore = TimeZoneHelper.ToUtc(today.AddDays(-DeadlineDays + DueSoonDays + 1));

        var pending = CompletedVisits().Where(FilterByState(StatePending)).Select(v => v.Appointment.EndTime);

        return new VisitRecordSummaryDto(
            await pending.CountAsync(),
            await pending.CountAsync(end => end < overdueBefore),
            await pending.CountAsync(end => end >= overdueBefore && end < dueSoonBefore));
    }

    public async Task<VisitRecordDetailDto> GetByAppointmentAsync(int appointmentId, int userId, string userName)
    {
        var visit = await LoadVisitAsync(appointmentId);
        AddLog(VisitRecordAction.Viewed, userId, userName, appointmentId, visit.ClientId);
        await _db.SaveChangesAsync();
        return ToDetail(visit);
    }

    public async Task<VisitRecordDetailDto> SaveAsync(
        int appointmentId, SaveVisitRecordRequest request, int userId, string userName)
    {
        var visit = await LoadVisitAsync(appointmentId);

        var errors = new Dictionary<string, string>();

        var primary = NormalizeCode(request.PrimaryDiagnosis);
        if (primary is not null && !Icd10Pattern().IsMatch(primary))
            errors["primaryDiagnosis"] = "დიაგნოზის კოდი არასწორია, სწორი ფორმაა მაგ. K02.1";

        var secondary = (request.SecondaryDiagnoses ?? [])
            .Select(NormalizeCode).OfType<string>().Where(c => c != primary).Distinct().ToList();
        if (secondary.Count > MaxSecondaryDiagnoses)
            errors["secondaryDiagnoses"] = $"თანმხლები დიაგნოზი {MaxSecondaryDiagnoses}-ზე მეტი ვერ იქნება";
        else if (secondary.Any(c => !Icd10Pattern().IsMatch(c)))
            errors["secondaryDiagnoses"] = "თანმხლები დიაგნოზის კოდი არასწორია, სწორი ფორმაა მაგ. K05.1";

        var notes = NullIfBlank(request.Notes);
        if (notes is { Length: > 2000 })
            errors["notes"] = "შენიშვნა ძალიან გრძელია";

        var procedures = (request.Procedures ?? [])
            .Select(p => new VisitProcedureDto(p.Name?.Trim() ?? string.Empty, NormalizeCode(p.NcspCode), p.Price))
            .ToList();
        if (procedures.Count == 0)
            errors["procedures"] = "მიუთითეთ მინიმუმ ერთი პროცედურა";
        else if (procedures.Count > MaxProcedures)
            errors["procedures"] = $"პროცედურა {MaxProcedures}-ზე მეტი ვერ იქნება";
        else if (procedures.Any(p => p.Name.Length is 0 or > 200))
            errors["procedures"] = "პროცედურის სახელი სავალდებულოა";
        else if (procedures.Any(p => p.NcspCode is not null && !NcspPattern().IsMatch(p.NcspCode)))
            errors["procedures"] = "პროცედურის NCSP კოდი არასწორია";
        else if (procedures.Any(p => p.Price is { } price
            && (price < 0 || price > MaxPrice || decimal.Round(price, 2) != price)))
            errors["procedures"] = "პროცედურის ფასი არასწორია";

        if (errors.Count > 0)
            throw new ValidationException(errors);

        var record = await GetOrCreateRecordAsync(appointmentId);
        EnsureNotSubmitted(record);

        record.PrimaryDiagnosis = primary;
        record.SecondaryDiagnoses = secondary.Count > 0 ? string.Join(',', secondary) : null;
        record.Notes = notes;
        SetProcedures(record, procedures);

        return await StampAndSaveAsync(record, visit.ClientId, VisitRecordAction.Saved, userId, userName);
    }

    public async Task<VisitRecordDetailDto> MarkSubmittedAsync(
        int appointmentId, MarkSubmittedRequest request, int userId, string userName)
    {
        var visit = await LoadVisitAsync(appointmentId);
        if (visit.State == StateExempt)
            throw new ConflictException("ეს ვიზიტი EHR-ში გადაცემას არ საჭიროებს");
        if (visit.Missing.Count > 0)
            throw new ValidationException(visit.Missing.ToDictionary(m => m, MissingMessage));

        var externalNumber = NullIfBlank(request.ExternalNumber);
        if (externalNumber is { Length: > 100 })
            throw new ValidationException("externalNumber", "ნომერი ძალიან გრძელია");

        var record = await GetOrCreateRecordAsync(appointmentId);
        EnsureNotSubmitted(record);

        // ჯავშნიდან წამოღებული სიაც ინახება, რომ სერვისის ცვლილებამ გადაცემული ჩანაწერი არ შეცვალოს.
        if (record.Procedures.Count == 0)
            SetProcedures(record, visit.EffectiveProcedures);

        record.Status = VisitRecordStatus.Submitted;
        record.SubmittedAt = DateTime.UtcNow;
        record.ExternalNumber = externalNumber;
        return await StampAndSaveAsync(record, visit.ClientId, VisitRecordAction.Submitted, userId, userName);
    }

    public async Task<VisitRecordDetailDto> MarkExemptAsync(
        int appointmentId, MarkExemptRequest request, int userId, string userName)
    {
        var visit = await LoadVisitAsync(appointmentId);

        var reason = NullIfBlank(request.Reason)
            ?? throw new ValidationException("reason", "მიზეზი სავალდებულოა");
        if (reason.Length > 300)
            throw new ValidationException("reason", "მიზეზი ძალიან გრძელია");

        var record = await GetOrCreateRecordAsync(appointmentId);
        EnsureNotSubmitted(record);

        record.Status = VisitRecordStatus.Exempt;
        record.ExemptReason = reason;
        return await StampAndSaveAsync(record, visit.ClientId, VisitRecordAction.Exempted, userId, userName);
    }

    public async Task<VisitRecordDetailDto> ReopenAsync(int appointmentId, int userId, string userName)
    {
        var visit = await LoadVisitAsync(appointmentId);

        var record = await GetOrCreateRecordAsync(appointmentId);
        record.Status = VisitRecordStatus.Draft;
        record.SubmittedAt = null;
        record.ExemptReason = null;
        return await StampAndSaveAsync(record, visit.ClientId, VisitRecordAction.Reopened, userId, userName);
    }

    public async Task<PatientIdentityDto> GetPatientAsync(int clientId, int userId, string userName)
    {
        var patient = await _db.Client.AsNoTracking()
            .Where(c => c.Id == clientId)
            .Select(c => new PatientIdentityDto(c.PersonalNumber, c.BirthDate, c.HasNoPersonalNumber))
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("კლიენტი", clientId);

        AddLog(VisitRecordAction.PatientViewed, userId, userName, clientId: clientId);
        await _db.SaveChangesAsync();
        return patient;
    }

    public async Task<PatientIdentityDto> SavePatientAsync(
        int clientId, PatientIdentityDto request, int userId, string userName)
    {
        var client = await _db.Client.FindAsync(clientId)
            ?? throw new NotFoundException("კლიენტი", clientId);

        var number = request.HasNoPersonalNumber ? null : NullIfBlank(request.PersonalNumber);
        EnsureValidIdentity(number, request.BirthDate);

        if (number is not null && await _db.Client.AnyAsync(c => c.PersonalNumber == number && c.Id != clientId))
            throw new ConflictException(DuplicatePersonalNumber);

        client.PersonalNumber = number;
        client.BirthDate = request.BirthDate;
        client.HasNoPersonalNumber = request.HasNoPersonalNumber;
        client.UpdatedAt = DateTime.UtcNow;
        AddLog(VisitRecordAction.PatientSaved, userId, userName, clientId: clientId);
        await SaveOrConflictAsync(DuplicatePersonalNumber);

        return new PatientIdentityDto(client.PersonalNumber, client.BirthDate, client.HasNoPersonalNumber);
    }

    public async Task<List<DoctorIdentityDto>> GetDoctorsAsync(int userId, string userName)
    {
        var doctors = await _db.Specialist.AsNoTracking()
            // გამორთულ ექიმსაც შეიძლება გადასაცემი ვიზიტი ჰქონდეს ან პირადი ნომერი ეკავოს.
            .Where(s => s.IsActive || s.PersonalNumber != null || s.Appointments.Any())
            .OrderByDescending(s => s.IsActive).ThenBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new DoctorIdentityDto(
                s.Id, (s.FirstName + " " + s.LastName).Trim(), s.IsActive, s.PersonalNumber, s.BirthDate))
            .ToListAsync();

        AddLog(VisitRecordAction.DoctorsViewed, userId, userName);
        await _db.SaveChangesAsync();
        return doctors;
    }

    public async Task<DoctorIdentityDto> SaveDoctorAsync(
        int specialistId, SaveDoctorIdentityRequest request, int userId, string userName)
    {
        var specialist = await _db.Specialist.FindAsync(specialistId)
            ?? throw new NotFoundException("სპეციალისტი", specialistId);

        var number = NullIfBlank(request.PersonalNumber);
        EnsureValidIdentity(number, request.BirthDate);

        if (number is not null
            && await _db.Specialist.AnyAsync(s => s.PersonalNumber == number && s.Id != specialistId))
            throw new ConflictException(DuplicateDoctorNumber);

        specialist.PersonalNumber = number;
        specialist.BirthDate = request.BirthDate;
        specialist.UpdatedAt = DateTime.UtcNow;
        AddLog(VisitRecordAction.DoctorSaved, userId, userName, specialistId: specialistId);
        await SaveOrConflictAsync(DuplicateDoctorNumber);

        return new DoctorIdentityDto(
            specialist.Id,
            $"{specialist.FirstName} {specialist.LastName}".Trim(),
            specialist.IsActive,
            specialist.PersonalNumber,
            specialist.BirthDate);
    }

    private static void EnsureValidIdentity(string? personalNumber, DateOnly? birthDate)
    {
        var errors = new Dictionary<string, string>();

        if (personalNumber is not null && !PersonalNumberPattern().IsMatch(personalNumber))
            errors["personalNumber"] = "პირადი ნომერი 11 ციფრისგან უნდა შედგებოდეს";

        var today = DateOnly.FromDateTime(TimeZoneHelper.ToTbilisi(DateTime.UtcNow));
        if (birthDate is { } date && (date > today || date.Year < 1900))
            errors["birthDate"] = "დაბადების თარიღი არასწორია";

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    public async Task<List<ServiceCodeDto>> GetServiceCodesAsync()
        => await _db.Service.AsNoTracking()
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .Select(s => new ServiceCodeDto(s.Id, s.Name, s.NcspCode))
            .ToListAsync();

    public async Task<ServiceCodeDto> SaveServiceCodeAsync(int serviceId, SaveServiceCodeRequest request)
    {
        var service = await _db.Service.FirstOrDefaultAsync(s => s.Id == serviceId && !s.IsDeleted)
            ?? throw new NotFoundException("სერვისი", serviceId);

        var code = NormalizeCode(request.NcspCode);
        if (code is not null && !NcspPattern().IsMatch(code))
            throw new ValidationException("ncspCode", "NCSP კოდი არასწორია");

        service.NcspCode = code;
        service.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return new ServiceCodeDto(service.Id, service.Name, service.NcspCode);
    }

    public async Task<PagedResult<VisitRecordAccessLogDto>> GetAccessLogAsync(VisitRecordAccessLogFilterRequest filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _db.VisitRecordAccessLog.AsNoTracking();
        if (filter.ChangesOnly)
        {
            query = query.Where(l => l.Action != VisitRecordAction.Viewed
                && l.Action != VisitRecordAction.PatientViewed
                && l.Action != VisitRecordAction.DoctorsViewed);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(l => new VisitRecordAccessLogDto
            {
                Id = l.Id,
                CreatedAt = l.CreatedAt,
                Action = l.Action.ToString(),
                UserName = l.UserName,
                AppointmentId = l.AppointmentId,
                VisitStart = _db.Appointment
                    .Where(a => a.Id == l.AppointmentId)
                    .Select(a => (DateTime?)a.StartTime)
                    .FirstOrDefault(),
                ClientId = l.ClientId,
                ClientName = _db.Client
                    .Where(c => c.Id == l.ClientId)
                    .Select(c => (c.FirstName + " " + c.LastName).Trim())
                    .FirstOrDefault(),
                SpecialistId = l.SpecialistId,
                SpecialistName = _db.Specialist
                    .Where(s => s.Id == l.SpecialistId)
                    .Select(s => (s.FirstName + " " + s.LastName).Trim())
                    .FirstOrDefault()
            })
            .ToListAsync();

        return new PagedResult<VisitRecordAccessLogDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <summary>ჟურნალი იმავე SaveChanges-ით ინახება, რომ ცვლილება მის გარეშე ვერ ჩაიწეროს.</summary>
    private void AddLog(
        VisitRecordAction action, int userId, string userName,
        int? appointmentId = null, int? clientId = null, int? specialistId = null)
        => _db.VisitRecordAccessLog.Add(new VisitRecordAccessLog
        {
            Action = action,
            UserId = userId == 0 ? null : userId,
            UserName = userName,
            AppointmentId = appointmentId,
            ClientId = clientId,
            SpecialistId = specialistId,
            CreatedAt = DateTime.UtcNow
        });

    private IQueryable<VisitRow> CompletedVisits()
        => from a in _db.Appointment.AsNoTracking()
           where a.Status == AppointmentStatus.Completed
           join r in _db.VisitRecord.AsNoTracking() on a.Id equals r.AppointmentId into records
           from r in records.DefaultIfEmpty()
           select new VisitRow { Appointment = a, Record = r };

    private static Expression<Func<VisitRow, bool>> FilterByState(string state) => state switch
    {
        StatePending => v => (v.Record == null || v.Record.Status == VisitRecordStatus.Draft)
            && !v.Appointment.Client.HasNoPersonalNumber,
        StateSubmitted => v => v.Record != null && v.Record.Status == VisitRecordStatus.Submitted,
        StateExempt => v => (v.Record != null && v.Record.Status == VisitRecordStatus.Exempt)
            || (v.Appointment.Client.HasNoPersonalNumber
                && (v.Record == null || v.Record.Status != VisitRecordStatus.Submitted)),
        _ => throw new ValidationException("state", "სტატუსი არასწორია")
    };

    private async Task<Visit> LoadVisitAsync(int appointmentId)
    {
        var visits = await LoadAsync(CompletedVisits().Where(v => v.Appointment.Id == appointmentId));
        if (visits.Count > 0)
            return visits[0];

        if (await _db.Appointment.AnyAsync(a => a.Id == appointmentId))
            throw new ConflictException("ჩანაწერი მხოლოდ დასრულებულ ვიზიტს აქვს");
        throw new NotFoundException("ჯავშანი", appointmentId);
    }

    private static async Task<List<Visit>> LoadAsync(IQueryable<VisitRow> query)
    {
        var visits = await query
            .Select(v => new Visit
            {
                AppointmentId = v.Appointment.Id,
                ClientId = v.Appointment.ClientId,
                ClientName = (v.Appointment.Client.FirstName + " " + v.Appointment.Client.LastName).Trim(),
                PersonalNumber = v.Appointment.Client.PersonalNumber,
                BirthDate = v.Appointment.Client.BirthDate,
                HasNoPersonalNumber = v.Appointment.Client.HasNoPersonalNumber,
                SpecialistName = v.Appointment.Specialist != null
                    ? (v.Appointment.Specialist.FirstName + " " + v.Appointment.Specialist.LastName).Trim()
                    : null,
                Start = v.Appointment.StartTime,
                End = v.Appointment.EndTime,
                Record = v.Record,
                // ჯავშანში 0 ნიშნავს, რომ სერვისს ფასი არ აქვს მითითებული, ამიტომ EHR-ისთვის ცარიელი რჩება.
                MainService = new VisitProcedureDto(v.Appointment.Service.Name, v.Appointment.Service.NcspCode,
                    v.Appointment.Service.Price > 0 ? v.Appointment.Service.Price : null),
                BookedServices = v.Appointment.AppointmentServices
                    .OrderBy(s => s.SortOrder)
                    .Select(s => new VisitProcedureDto(s.Service.Name, s.Service.NcspCode, s.Price > 0 ? s.Price : null)).ToList(),
                RecordedProcedures = v.Record!.Procedures
                    .OrderBy(p => p.SortOrder)
                    .Select(p => new VisitProcedureDto(p.Name, p.NcspCode, p.Price)).ToList()
            })
            .AsSplitQuery()
            .ToListAsync();

        var today = DateOnly.FromDateTime(TimeZoneHelper.ToTbilisi(DateTime.UtcNow));
        foreach (var visit in visits)
        {
            visit.Deadline = DateOnly.FromDateTime(TimeZoneHelper.ToTbilisi(visit.End)).AddDays(DeadlineDays);
            visit.DaysLeft = visit.Deadline.DayNumber - today.DayNumber;
        }

        return visits;
    }

    private async Task<VisitRecord> GetOrCreateRecordAsync(int appointmentId)
    {
        var record = await _db.VisitRecord
            .Include(r => r.Procedures)
            .FirstOrDefaultAsync(r => r.AppointmentId == appointmentId);
        if (record is not null)
            return record;

        record = new VisitRecord { AppointmentId = appointmentId, CreatedAt = DateTime.UtcNow };
        _db.VisitRecord.Add(record);
        return record;
    }

    private static void SetProcedures(VisitRecord record, List<VisitProcedureDto> procedures)
    {
        record.Procedures.Clear();
        for (var i = 0; i < procedures.Count; i++)
        {
            record.Procedures.Add(new VisitRecordProcedure
            {
                Name = procedures[i].Name,
                NcspCode = procedures[i].NcspCode,
                Price = procedures[i].Price,
                SortOrder = i
            });
        }
    }

    /// <summary>
    /// ერთდროული შენახვისას უნიკალური ინდექსის შეცდომა კონფლიქტად ბრუნდება. SQL-ის ტექსტი შეიძლება
    /// პირად ნომერს შეიცავდეს, ამიტომ თავდაპირველი შეცდომა აქედან არ გადის.
    /// </summary>
    private async Task SaveOrConflictAsync(string conflictMessage)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConflictException(conflictMessage);
        }
    }

    private static void EnsureNotSubmitted(VisitRecord record)
    {
        if (record.Status == VisitRecordStatus.Submitted)
            throw new ConflictException("ჩანაწერი უკვე გადაცემულია. შესაცვლელად ჯერ ხელახლა გახსენით");
    }

    private async Task<VisitRecordDetailDto> StampAndSaveAsync(
        VisitRecord record, int clientId, VisitRecordAction action, int userId, string userName)
    {
        record.UpdatedAt = DateTime.UtcNow;
        record.UpdatedByUserId = userId == 0 ? null : userId;
        record.UpdatedByName = userName;
        AddLog(action, userId, userName, record.AppointmentId, clientId);
        await SaveOrConflictAsync("ჩანაწერი ახლახან სხვამ შეინახა. გახსენით თავიდან");

        _logger.LogInformation(
            "Visit record saved: appointment {AppointmentId}, status {Status}, user {UserId}",
            record.AppointmentId, record.Status, userId);

        return ToDetail(await LoadVisitAsync(record.AppointmentId));
    }

    private static VisitRecordDetailDto ToDetail(Visit v) => new(
        v.AppointmentId,
        v.ClientId,
        v.ClientName,
        v.SpecialistName,
        v.Start,
        v.End,
        new PatientIdentityDto(v.PersonalNumber, v.BirthDate, v.HasNoPersonalNumber),
        v.Record?.PrimaryDiagnosis,
        v.Record?.SecondaryDiagnoses?.Split(',').ToList() ?? [],
        v.Record?.Notes,
        v.EffectiveProcedures,
        v.State,
        v.Deadline,
        v.DaysLeft,
        v.Record?.ExemptReason,
        v.Record?.ExternalNumber,
        v.Record?.SubmittedAt,
        NullIfBlank(v.Record?.UpdatedByName),
        v.Missing);

    private static string MissingMessage(string field) => field switch
    {
        "personalNumber" => "პირადი ნომერი სავალდებულოა",
        "birthDate" => "დაბადების თარიღი სავალდებულოა",
        "specialist" => "ვიზიტს სპეციალისტი არ აქვს მითითებული",
        "primaryDiagnosis" => "ძირითადი დიაგნოზი სავალდებულოა",
        _ => "ყველა პროცედურას NCSP კოდი სჭირდება"
    };

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeCode(string? value) => NullIfBlank(value)?.ToUpperInvariant();

    private sealed class VisitRow
    {
        public Appointment Appointment { get; set; } = null!;
        public VisitRecord? Record { get; set; }
    }

    private sealed class Visit
    {
        public int AppointmentId { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string? PersonalNumber { get; set; }
        public DateOnly? BirthDate { get; set; }
        public bool HasNoPersonalNumber { get; set; }
        public string? SpecialistName { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public VisitRecord? Record { get; set; }
        public VisitProcedureDto MainService { get; set; } = null!;
        public List<VisitProcedureDto> BookedServices { get; set; } = [];
        public List<VisitProcedureDto> RecordedProcedures { get; set; } = [];
        public DateOnly Deadline { get; set; }
        public int DaysLeft { get; set; }

        // სანამ ექიმი სიას შეინახავს, პროცედურები ჯავშნიდან მოდის.
        public List<VisitProcedureDto> EffectiveProcedures
            => RecordedProcedures.Count > 0 ? RecordedProcedures
                : BookedServices.Count > 0 ? BookedServices
                : [MainService];

        public string State => Record?.Status switch
        {
            VisitRecordStatus.Submitted => StateSubmitted,
            VisitRecordStatus.Exempt => StateExempt,
            _ => HasNoPersonalNumber ? StateExempt : StatePending
        };

        public List<string> Missing
        {
            get
            {
                if (State != StatePending) return [];
                var missing = new List<string>();
                if (PersonalNumber is null) missing.Add("personalNumber");
                if (BirthDate is null) missing.Add("birthDate");
                if (SpecialistName is null) missing.Add("specialist");
                if (Record?.PrimaryDiagnosis is null) missing.Add("primaryDiagnosis");
                if (EffectiveProcedures.Any(p => p.NcspCode is null)) missing.Add("procedures");
                return missing;
            }
        }
    }
}
