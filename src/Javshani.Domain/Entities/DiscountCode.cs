namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

public class DiscountCode : BaseEntity
{
    public string Code { get; set; } = "";
    public DiscountType Type { get; set; }
    public decimal Value { get; set; }
    public int? MaxUses { get; set; }
    public int UsedCount { get; set; } = 0;
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedByUserId { get; set; }

    public ICollection<AppointmentDiscount> AppointmentDiscounts { get; set; } = [];
}
