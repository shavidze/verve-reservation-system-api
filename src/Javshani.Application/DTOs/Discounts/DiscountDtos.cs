namespace Javshani.Application.DTOs.Discounts;

public class DiscountCodeDto
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Value { get; set; }
    public int? MaxUses { get; set; }
    public int UsedCount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record CreateDiscountRequest(
    string Type,
    decimal Value,
    string? Code = null,
    int? MaxUses = null,
    DateTime? ExpiresAt = null
);

public record ValidateDiscountRequest(string Code, decimal TotalPrice);

public record ValidateDiscountResponse(
    string Code,
    string Type,
    decimal Value,
    decimal DiscountAmount,
    decimal FinalPrice
);

// Manual (ad-hoc) discount - applied directly to appointment without a code
public record ManualDiscountDto(
    string Type,        // "Percentage" or "Fixed"
    decimal Value,
    string? Reason = null
);

public record ApplyManualDiscountRequest(
    string Type,
    decimal Value,
    string? Reason = null
);

// Reports
public record DiscountReasonBreakdown(string? Reason, int Count, decimal TotalAmount);

public record DiscountReportDto(
    decimal TotalDiscountAmount,
    int TotalDiscountCount,
    decimal CodeBasedAmount,
    int CodeBasedCount,
    decimal ManualAmount,
    int ManualCount,
    List<DiscountReasonBreakdown> ByReason
);
