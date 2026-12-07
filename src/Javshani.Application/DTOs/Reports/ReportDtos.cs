namespace Javshani.Application.DTOs.Reports;

public record ReportFilterRequest(
    DateTime StartDate,
    DateTime EndDate,
    int? SpecialistId = null,
    string? PaymentMethod = null
);

public class RevenueSummaryDto
{
    public int TotalAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CashRevenue { get; set; }
    public decimal CardRevenue { get; set; }
    public int UnpaidCount { get; set; }
}

public class RevenueBySpecialistDto
{
    public int? SpecialistId { get; set; }
    public string? SpecialistName { get; set; }
    public string? SpecialistColor { get; set; }
    public int AppointmentCount { get; set; }
    public decimal Revenue { get; set; }
}

public class RevenueByDayDto
{
    public DateTime Date { get; set; }
    public int AppointmentCount { get; set; }
    public decimal Revenue { get; set; }
}

public record RevenueReportDto(
    RevenueSummaryDto Summary,
    List<RevenueBySpecialistDto> BySpecialist,
    List<RevenueByDayDto> ByDay
);

public class ProcedureReportItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public int Count { get; set; }
    public decimal TotalRevenue { get; set; }
    public int AvgDuration { get; set; }
}

public class ProductUsageReportItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? Brand { get; set; }
    public string Unit { get; set; } = "";
    public int TotalUsed { get; set; }
    public decimal TotalCost { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsLowStock { get; set; }
}

public record FullReportDto(
    RevenueReportDto Revenue,
    List<ProcedureReportItemDto> Procedures,
    List<ProductUsageReportItemDto> ProductUsage
);
