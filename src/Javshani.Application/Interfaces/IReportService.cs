namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Reports;

public interface IReportService
{
    Task<RevenueReportDto> GetRevenueReportAsync(ReportFilterRequest filter);
    Task<List<ProcedureReportItemDto>> GetProcedureReportAsync(ReportFilterRequest filter);
    Task<List<ProductUsageReportItemDto>> GetProductUsageReportAsync(ReportFilterRequest filter);
    Task<FullReportDto> GetFullReportAsync(ReportFilterRequest filter);
}
