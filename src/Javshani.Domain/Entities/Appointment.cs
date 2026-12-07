namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

public class Appointment : BaseEntity
{
    public int ClientId { get; set; }
    public int ServiceId { get; set; }
    public int? SpecialistId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsEndTimeAuto { get; set; } = true;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public string? Notes { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public decimal? PaymentAmount { get; set; }
    public DateTime? PaidAt { get; set; }

    public Client Client { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public Specialist? Specialist { get; set; }
    public ICollection<SmsReminder> SmsReminders { get; set; } = [];
    public ICollection<AppointmentServiceEntity> AppointmentServices { get; set; } = [];
    public ICollection<AppointmentHistory> ChangeHistory { get; set; } = [];
    public AppointmentDiscount? Discount { get; set; }
}
