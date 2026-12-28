namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Clients;
using Javshani.Common.Models;

public interface IClientService
{
    Task<PagedResult<ClientDto>> GetClientsAsync(ClientFilterRequest filter);
    Task<ClientDetailDto> GetClientByIdAsync(int id);
    Task<ClientDto> CreateClientAsync(CreateClientRequest request);
    Task<ClientDto> UpdateClientAsync(int id, UpdateClientRequest request);
    Task DeleteClientAsync(int id, int userId, string userName);
    Task<List<ClientDto>> SearchByPhoneAsync(string phone);
}
