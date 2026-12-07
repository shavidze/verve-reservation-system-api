namespace Javshani.Application.DTOs.Reviews;

public record PublicReviewDto(
    string ClinicName,
    string ClientFirstName,
    string ServiceName,
    string SpecialistName,
    DateTime AppointmentDate,
    bool AlreadySubmitted,
    int? Rating,
    string? Comment
);

public record SubmitReviewRequest(int Rating, string? Comment);

public record AdminReviewDto(
    int Id,
    int AppointmentId,
    string ClientName,
    string ServiceName,
    int Rating,
    string? Comment,
    DateTime SubmittedAt
);

public record ReviewFilterRequest(
    int Page = 1,
    int PageSize = 20
);
