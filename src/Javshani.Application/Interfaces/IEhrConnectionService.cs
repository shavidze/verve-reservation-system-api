namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.EhrConnection;

public interface IEhrConnectionService
{
    Task<EhrConnectionDto> GetAsync();
    Task<EhrConnectionDto> SaveAsync(SaveEhrConnectionRequest request, string userName);
    Task<List<Dictionary<string, string>>> GetClassificationListAsync();
    Task<List<Dictionary<string, string>>> GetClassificationAsync(int classId);
}
