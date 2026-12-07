namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Services;
using Javshani.Application.DTOs.Specialists;

public interface ISpecialistService
{
    Task<List<SpecialistDto>> GetSpecialistsAsync(bool activeOnly = false);
    Task<SpecialistDetailDto> GetSpecialistByIdAsync(int id);
    Task<List<ServiceDto>> GetServicesBySpecialistAsync(int specialistId);
    Task<SpecialistDto> CreateSpecialistAsync(CreateSpecialistRequest request);
    Task<SpecialistDto> UpdateSpecialistAsync(int id, UpdateSpecialistRequest request);
    Task DeleteSpecialistAsync(int id);
}
