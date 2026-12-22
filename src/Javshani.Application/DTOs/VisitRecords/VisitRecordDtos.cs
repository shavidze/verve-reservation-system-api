namespace Javshani.Application.DTOs.VisitRecords;

/// <summary>State: Pending, Submitted, Exempt. Missing: პაციენტის/ჩანაწერის ველები, რომლებიც გადაცემამდე უნდა შეივსოს.</summary>
public record VisitRecordListItemDto(
    int AppointmentId,
    int ClientId,
    string ClientName,
    string? SpecialistName,
    DateTime VisitEnd,
    List<string> Procedures,
    string? PrimaryDiagnosis,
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

public record VisitProcedureDto(string Name, string? NcspCode);

public record PatientIdentityDto(string? PersonalNumber, DateOnly? BirthDate, bool HasNoPersonalNumber);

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
