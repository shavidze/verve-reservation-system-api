namespace Javshani.Application.DTOs.Payments;

public record MarkPaymentRequest(
    int AppointmentId,
    string PaymentMethod,
    /// <summary>Amount actually paid. When null, the services' price minus any discount is used.</summary>
    decimal? Amount = null
);

public record BatchMarkPaymentRequest(
    List<int> AppointmentIds,
    string PaymentMethod
);

public class UnpaidAppointmentDto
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
    public string Status { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>თავდაპირველი (ფასდაკლებამდე) ჯამური ღირებულება.</summary>
    public decimal TotalPrice { get; set; }
    /// <summary>ფასდაკლების თანხა, თუ არსებობს. Null — ფასდაკლების გარეშე.</summary>
    public decimal? DiscountAmount { get; set; }
    /// <summary>ფასდაკლების შემდეგ ღირებულება (TotalPrice − DiscountAmount).</summary>
    public decimal FinalPrice { get; set; }
    /// <summary>სპეციალისტის საკომისიო პროცენტი (0–100). Null — სპეციალისტის გარეშე.</summary>
    public decimal? CommissionRate { get; set; }
    /// <summary>რამდენი მიაქვს სპეციალისტს თავდაპირველი თანხის მიხედვით (TotalPrice × Rate%).</summary>
    public decimal? SpecialistShareGross { get; set; }
    /// <summary>რამდენი მიაქვს სპეციალისტს ფასდაკლების გათვალისწინებით (FinalPrice × Rate%).</summary>
    public decimal? SpecialistShareNet { get; set; }
}
