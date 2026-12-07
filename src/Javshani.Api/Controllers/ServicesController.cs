namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Products;
using Javshani.Application.DTOs.Services;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/services")]
[Authorize]
public class ServicesController : BaseApiController
{
    private readonly IServiceService _serviceService;
    private readonly IProductService _productService;

    public ServicesController(IServiceService serviceService, IProductService productService)
    {
        _serviceService = serviceService;
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ServiceDto>>>> GetServices([FromQuery] bool? activeOnly)
        => OkResponse(await _serviceService.GetServicesAsync(activeOnly));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ServiceDto>>> GetService(int id)
        => OkResponse(await _serviceService.GetServiceByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<ServiceDto>>> CreateService(CreateServiceRequest request)
        => CreatedResponse(await _serviceService.CreateServiceAsync(request));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<ServiceDto>>> UpdateService(int id, UpdateServiceRequest request)
        => OkResponse(await _serviceService.UpdateServiceAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteService(int id)
    {
        await _serviceService.DeleteServiceAsync(id);
        return OkResponse(true, "სერვისი წაიშალა");
    }

    [HttpGet("{id:int}/products")]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetServiceProducts(int id)
    {
        var allProducts = await _productService.GetProductsAsync();
        var filtered = allProducts.Where(p => p.ServiceIds.Contains(id)).ToList();
        return OkResponse(filtered);
    }
}
