namespace Javshani.Domain.Entities;

public class AppointmentHistory
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public Guid BatchId { get; set; }
    public string FieldName { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public int ChangedByUserId { get; set; }
    public string ChangedByName { get; set; } = "";
    public DateTime ChangedAt { get; set; }

    public Appointment Appointment { get; set; } = null!;
}
