namespace Javshani.Application.DTOs.VisitRecords;

/// <summary>State: Pending, Submitted, Exempt. Missing: პაციენტის/ჩანაწერის ველები, რომლებიც გადაცემამდე უნდა შეივსოს.</summary>
public record VisitRecordListItemDto(
    int AppointmentId,
    int ClientId,
    string ClientName,
    string? SpecialistName,
    DateTime VisitEnd,
    List<string> Procedures,
    string State,
    DateOnly Deadline,
    int DaysLeft,
    DateTime? SubmittedAt,
    List<string> Missing);

public record VisitRecordSummaryDto(int Pending, int Overdue, int DueSoon);

public record VisitRecordDetailDto(
    int AppointmentId,
    int ClientId,
    string ClientName,
    string? SpecialistName,
    DateTime VisitStart,
    DateTime VisitEnd,
    PatientIdentityDto Patient,
    string? PrimaryDiagnosis,
    List<string> SecondaryDiagnoses,
    string? Notes,
    List<VisitProcedureDto> Procedures,
    string State,
    DateOnly Deadline,
    int DaysLeft,
    string? ExemptReason,
    string? ExternalNumber,
    DateTime? SubmittedAt,
    string? UpdatedByName,
    List<string> Missing);

public record VisitProcedureDto(string Name, string? NcspCode, decimal? Price);

public record PatientIdentityDto(string? PersonalNumber, DateOnly? BirthDate, bool HasNoPersonalNumber);

/// <summary>ექიმის მონაცემები, რომლებსაც EHR ითხოვს.</summary>
public record DoctorIdentityDto(
    int SpecialistId, string Name, bool IsActive, string? PersonalNumber, DateOnly? BirthDate);

public record SaveDoctorIdentityRequest(string? PersonalNumber, DateOnly? BirthDate);

public record ServiceCodeDto(int ServiceId, string Name, string? NcspCode);

public record VisitRecordFilterRequest(int Page = 1, int PageSize = 20, string State = "Pending", string? Search = null);

/// <summary>სრული ჩანაცვლება: გამოტოვებული ველი სუფთავდება.</summary>
public record SaveVisitRecordRequest(
    string? PrimaryDiagnosis,
    List<string>? SecondaryDiagnoses,
    string? Notes,
    List<VisitProcedureDto>? Procedures);

public record MarkSubmittedRequest(string? ExternalNumber);

public record MarkExemptRequest(string? Reason);

public record SaveServiceCodeRequest(string? NcspCode);

/// <summary>Action: VisitRecordAction-ის მნიშვნელობა. ClientName და VisitStart ცარიელია, თუ კლიენტი ან ჯავშანი წაშლილია.</summary>
public class VisitRecordAccessLogDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Action { get; set; } = "";
    public string UserName { get; set; } = "";
    public int? AppointmentId { get; set; }
    public DateTime? VisitStart { get; set; }
    public int? ClientId { get; set; }
    public string? ClientName { get; set; }
    public int? SpecialistId { get; set; }
    public string? SpecialistName { get; set; }
}

public record VisitRecordAccessLogFilterRequest(int Page = 1, int PageSize = 20, bool ChangesOnly = false);
