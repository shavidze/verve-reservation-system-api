namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Products;

public interface IProductService
{
    Task<List<ProductDto>> GetProductsAsync(bool activeOnly = false, bool lowStockOnly = false);
    Task<ProductDto> GetProductByIdAsync(int id);
    Task<ProductDto> CreateProductAsync(CreateProductRequest request);
    Task<ProductDto> UpdateProductAsync(int id, UpdateProductRequest request);
    Task DeleteProductAsync(int id);
    Task AdjustStockAsync(int id, AdjustStockRequest request);
}
