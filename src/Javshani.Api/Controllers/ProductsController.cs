namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.Products;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Products)]
[Route("api/products")]
[Authorize]
public class ProductsController : BaseApiController
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetProducts(
        [FromQuery] bool activeOnly = false, [FromQuery] bool lowStockOnly = false)
        => OkResponse(await _productService.GetProductsAsync(activeOnly, lowStockOnly));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(int id)
        => OkResponse(await _productService.GetProductByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct(CreateProductRequest request)
        => CreatedResponse(await _productService.CreateProductAsync(request));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdateProduct(int id, UpdateProductRequest request)
        => OkResponse(await _productService.UpdateProductAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteProduct(int id)
    {
        await _productService.DeleteProductAsync(id);
        return OkResponse(true, "პროდუქტი წაიშალა");
    }

    [HttpPost("{id:int}/stock")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> AdjustStock(int id, AdjustStockRequest request)
    {
        await _productService.AdjustStockAsync(id, request);
        return OkResponse(true, "მარაგი განახლდა");
    }
}
