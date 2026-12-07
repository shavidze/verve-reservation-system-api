namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

public class AppointmentDiscount : BaseEntity
{
    public int AppointmentId { get; set; }
    public int? DiscountCodeId { get; set; }
    public DiscountType Type { get; set; }
    public decimal Value { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? Reason { get; set; }
    public DateTime AppliedAt { get; set; }

    public Appointment Appointment { get; set; } = null!;
    public DiscountCode? DiscountCode { get; set; }
}
