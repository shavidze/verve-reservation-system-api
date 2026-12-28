namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Clients;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/clients")]
[Authorize]
public class ClientsController : BaseApiController
{
    private readonly IClientService _clientService;

    public ClientsController(IClientService clientService)
    {
        _clientService = clientService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ClientDto>>>> GetClients([FromQuery] ClientFilterRequest filter)
        => OkResponse(await _clientService.GetClientsAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ClientDetailDto>>> GetClient(int id)
        => OkResponse(await _clientService.GetClientByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ClientDto>>> CreateClient(CreateClientRequest request)
        => CreatedResponse(await _clientService.CreateClientAsync(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<ClientDto>>> UpdateClient(int id, UpdateClientRequest request)
        => OkResponse(await _clientService.UpdateClientAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteClient(int id)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        await _clientService.DeleteClientAsync(id, userId, userName);
        return OkResponse(true, "კლიენტი წაიშალა");
    }

    [HttpGet("search")]
    public async Task<ActionResult<ApiResponse<List<ClientDto>>>> SearchByPhone([FromQuery] string phone)
        => OkResponse(await _clientService.SearchByPhoneAsync(phone));
}
