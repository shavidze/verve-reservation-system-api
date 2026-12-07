namespace Javshani.Application.DTOs.Appointments;

public class AppointmentDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public int? SpecialistId { get; set; }
    public string? SpecialistName { get; set; }
    public string? SpecialistColor { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsEndTimeAuto { get; set; }
    public string Status { get; set; } = "";
    public string? Notes { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? PaymentAmount { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Gross price before any discount (sum of AppointmentService rows, fallback to legacy Service.Price).</summary>
    public decimal TotalPrice { get; set; }
    /// <summary>Discount applied to this appointment, if any. Null when no discount.</summary>
    public decimal? DiscountAmount { get; set; }
    /// <summary>Net price after discount (TotalPrice - DiscountAmount). Equals TotalPrice when no discount.</summary>
    public decimal FinalPrice { get; set; }
    /// <summary>სპეციალისტის საკომისიო პროცენტი (0–100). Null — სპეციალისტის გარეშე.</summary>
    public decimal? CommissionRate { get; set; }
    /// <summary>სპეციალისტის წილი თავდაპირველ თანხაზე (TotalPrice × Rate%).</summary>
    public decimal? SpecialistShareGross => CommissionRate.HasValue ? Math.Round(TotalPrice * CommissionRate.Value / 100m, 2) : null;
    /// <summary>სპეციალისტის წილი ფასდაკლების გათვალისწინებით (FinalPrice × Rate%).</summary>
    public decimal? SpecialistShareNet => CommissionRate.HasValue ? Math.Round(FinalPrice * CommissionRate.Value / 100m, 2) : null;
}

public class AppointmentDetailDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientFirstName { get; set; } = "";
    public string ClientLastName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public int ServiceDuration { get; set; }
    public decimal ServicePrice { get; set; }
    public int? SpecialistId { get; set; }
    public string? SpecialistName { get; set; }
    public string? SpecialistColor { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsEndTimeAuto { get; set; }
    public string Status { get; set; } = "";
    public string? Notes { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? PaymentAmount { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    /// <summary>Gross price before any discount (sum of AppointmentService rows, fallback to legacy Service.Price).</summary>
    public decimal TotalPrice { get; set; }
    public decimal? DiscountAmount { get; set; }
    /// <summary>Net price after discount (TotalPrice - DiscountAmount). Equals TotalPrice when no discount.</summary>
    public decimal FinalPrice { get; set; }
    /// <summary>სპეციალისტის საკომისიო პროცენტი (0–100). Null — სპეციალისტის გარეშე.</summary>
    public decimal? CommissionRate { get; set; }
    /// <summary>სპეციალისტის წილი თავდაპირველ თანხაზე (TotalPrice × Rate%).</summary>
    public decimal? SpecialistShareGross => CommissionRate.HasValue ? Math.Round(TotalPrice * CommissionRate.Value / 100m, 2) : null;
    /// <summary>სპეციალისტის წილი ფასდაკლების გათვალისწინებით (FinalPrice × Rate%).</summary>
    public decimal? SpecialistShareNet => CommissionRate.HasValue ? Math.Round(FinalPrice * CommissionRate.Value / 100m, 2) : null;
    public string? DiscountCode { get; set; }
    public string? DiscountSource { get; set; }  // "Code" | "Manual" | null
    public string? DiscountType { get; set; }    // "Percentage" | "Fixed" | null
    public decimal? DiscountValue { get; set; }  // original % or ₾
    public string? DiscountReason { get; set; }  // manual reason
    public List<SmsReminderDto> Reminders { get; set; } = [];
    public List<AppointmentServiceDto> Services { get; set; } = [];
}

public class SmsReminderDto
{
    public int Id { get; set; }
    public string Type { get; set; } = "";
    public DateTime ScheduledAt { get; set; }
    public string Status { get; set; } = "";
    public DateTime? SentAt { get; set; }
}

public class AppointmentServiceDto
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public string? ServiceDescription { get; set; }
    public decimal Price { get; set; }
    public int Duration { get; set; }
    public int SortOrder { get; set; }
    public List<AppointmentServiceProductDto> Products { get; set; } = [];
}

public class AppointmentServiceProductDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public record ServiceInput(
    int ServiceId,
    List<ProductInput>? Products = null
);

public record ProductInput(
    int ProductId,
    int Quantity
);

public record ManualDiscountInput(
    string Type,        // "Percentage" or "Fixed"
    decimal Value,
    string? Reason = null
);

public record CreateAppointmentRequest(
    int ClientId,
    int? SpecialistId,
    DateTime StartTime,
    string? Notes,
    int? ServiceId = null,
    List<ServiceInput>? Services = null,
    DateTime? EndTime = null,
    string? DiscountCode = null,
    ManualDiscountInput? ManualDiscount = null
);

public record UpdateAppointmentRequest(
    int? ClientId,
    int? ServiceId,
    int? SpecialistId,
    DateTime? StartTime,
    string? Status,
    string? Notes,
    string? PaymentMethod = null,
    List<ServiceInput>? Services = null,
    DateTime? EndTime = null,
    bool? IsEndTimeAuto = null,
    string? DiscountCode = null,
    ManualDiscountInput? ManualDiscount = null,
    bool RemoveDiscount = false
);

public class AppointmentHistoryDto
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
}

public record AppointmentFilterRequest(
    int Page = 1,
    int PageSize = 20,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    int? ClientId = null,
    string? Status = null,
    int? SpecialistId = null,
    int? ServiceId = null,
    string? PaymentMethod = null,
    /// <summary>Field to sort by: "startTime" (default) or "createdAt". Case-insensitive.</summary>
    string? SortBy = null,
    /// <summary>Sort direction: "asc" or "desc" (default). Case-insensitive.</summary>
    string? SortDir = null
);
