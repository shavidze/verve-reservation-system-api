namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Analytics;

public interface IAnalyticsService
{
    Task<TopClientsResult> GetTopClientsAsync(DateTime startDate, DateTime endDate, int top = 20);
    Task<List<PassiveClientDto>> GetPassiveClientsAsync(int inactiveDays = 30);
    Task<List<SpecialistPerformanceDto>> GetSpecialistPerformanceAsync(DateTime startDate, DateTime endDate);
    Task<ClientRetentionResult> GetClientRetentionAsync(DateTime startDate, DateTime endDate, int? specialistId, List<int>? serviceIds);
}
