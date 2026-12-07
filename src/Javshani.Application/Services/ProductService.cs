using Javshani.Application.DTOs.Products;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Persistence;

namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
public class ProductService : IProductService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<ProductService> _logger;

    public ProductService(TenantDbContext db, ILogger<ProductService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ProductDto>> GetProductsAsync(bool activeOnly = false, bool lowStockOnly = false)
    {
        var query = _db.Product.AsNoTracking().AsQueryable();
        if (activeOnly)
            query = query.Where(p => p.IsActive);
        if (lowStockOnly)
            query = query.Where(p => p.StockQuantity <= p.LowStockThreshold);

        var products = await query
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Brand = p.Brand,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                Unit = p.Unit,
                IsActive = p.IsActive,
                SortOrder = p.SortOrder,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                IsLowStock = p.StockQuantity <= p.LowStockThreshold
            })
            .ToListAsync();

        var productIds = products.Select(p => p.Id).ToList();
        var serviceLinks = await _db.ServiceProduct.AsNoTracking()
            .Where(sp => productIds.Contains(sp.ProductId))
            .ToListAsync();
        var serviceLookup = serviceLinks
            .GroupBy(sp => sp.ProductId)
            .ToDictionary(g => g.Key, g => g.Select(sp => sp.ServiceId).ToList());

        foreach (var p in products)
            p.ServiceIds = serviceLookup.GetValueOrDefault(p.Id, []);

        return products;
    }

    public async Task<ProductDto> GetProductByIdAsync(int id)
    {
        var product = await _db.Product.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Brand = p.Brand,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                Unit = p.Unit,
                IsActive = p.IsActive,
                SortOrder = p.SortOrder,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                IsLowStock = p.StockQuantity <= p.LowStockThreshold
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("პროდუქტი", id);

        product.ServiceIds = await _db.ServiceProduct.AsNoTracking()
            .Where(sp => sp.ProductId == id)
            .Select(sp => sp.ServiceId)
            .ToListAsync();

        return product;
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name,
            Brand = request.Brand,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            LowStockThreshold = request.LowStockThreshold,
            Unit = request.Unit,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };

        _db.Product.Add(product);
        await _db.SaveChangesAsync();

        if (request.ServiceIds is { Count: > 0 })
        {
            foreach (var serviceId in request.ServiceIds)
            {
                _db.ServiceProduct.Add(new ServiceProduct
                {
                    ServiceId = serviceId,
                    ProductId = product.Id
                });
            }
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation("პროდუქტი შეიქმნა: {ProductId}", product.Id);
        var dto = MapToDto(product);
        dto.ServiceIds = request.ServiceIds ?? [];
        return dto;
    }

    public async Task<ProductDto> UpdateProductAsync(int id, UpdateProductRequest request)
    {
        var product = await _db.Product.FindAsync(id)
            ?? throw new NotFoundException("პროდუქტი", id);

        if (request.Name is not null) product.Name = request.Name;
        if (request.Brand is not null) product.Brand = request.Brand;
        if (request.Price.HasValue) product.Price = request.Price.Value;
        if (request.StockQuantity.HasValue) product.StockQuantity = request.StockQuantity.Value;
        if (request.LowStockThreshold.HasValue) product.LowStockThreshold = request.LowStockThreshold.Value;
        if (request.Unit is not null) product.Unit = request.Unit;
        if (request.IsActive.HasValue) product.IsActive = request.IsActive.Value;
        if (request.SortOrder.HasValue) product.SortOrder = request.SortOrder.Value;

        product.UpdatedAt = DateTime.UtcNow;

        if (request.ServiceIds is not null)
        {
            var existing = await _db.ServiceProduct
                .Where(sp => sp.ProductId == id)
                .ToListAsync();
            _db.ServiceProduct.RemoveRange(existing);

            foreach (var serviceId in request.ServiceIds)
            {
                _db.ServiceProduct.Add(new ServiceProduct
                {
                    ServiceId = serviceId,
                    ProductId = id
                });
            }
        }

        await _db.SaveChangesAsync();

        var dto = MapToDto(product);
        dto.ServiceIds = await _db.ServiceProduct.AsNoTracking()
            .Where(sp => sp.ProductId == id)
            .Select(sp => sp.ServiceId)
            .ToListAsync();
        return dto;
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _db.Product.FindAsync(id)
            ?? throw new NotFoundException("პროდუქტი", id);

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task AdjustStockAsync(int id, AdjustStockRequest request)
    {
        var product = await _db.Product.FindAsync(id)
            ?? throw new NotFoundException("პროდუქტი", id);

        product.StockQuantity += request.Quantity;
        if (product.StockQuantity < 0) product.StockQuantity = 0;

        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("მარაგი შეიცვალა: {ProductId}, ცვლილება: {Quantity}, მიზეზი: {Reason}",
            id, request.Quantity, request.Reason);
    }

    private static ProductDto MapToDto(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Brand = p.Brand,
        Price = p.Price,
        StockQuantity = p.StockQuantity,
        LowStockThreshold = p.LowStockThreshold,
        Unit = p.Unit,
        IsActive = p.IsActive,
        SortOrder = p.SortOrder,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        IsLowStock = p.StockQuantity <= p.LowStockThreshold
    };
}
