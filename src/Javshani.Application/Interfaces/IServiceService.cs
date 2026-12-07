namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Services;

public interface IServiceService
{
    Task<List<ServiceDto>> GetServicesAsync(bool? activeOnly = null);
    Task<ServiceDto> GetServiceByIdAsync(int id);
    Task<ServiceDto> CreateServiceAsync(CreateServiceRequest request);
    Task<ServiceDto> UpdateServiceAsync(int id, UpdateServiceRequest request);
    Task DeleteServiceAsync(int id);
}
