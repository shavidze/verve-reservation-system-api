namespace Javshani.Domain.Entities;

public class Review : BaseEntity
{
    public int AppointmentId { get; set; }
    public string Token { get; set; } = string.Empty;
    public int? Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsSubmitted { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public Appointment Appointment { get; set; } = null!;
}
