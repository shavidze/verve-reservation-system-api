namespace Javshani.Application.DTOs.Products;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Brand { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public string Unit { get; set; } = "";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsLowStock { get; set; }
    public List<int> ServiceIds { get; set; } = [];
}

public record CreateProductRequest(
    string Name,
    string? Brand,
    decimal Price,
    int StockQuantity = 0,
    int LowStockThreshold = 5,
    string Unit = "ერთეული",
    int SortOrder = 0,
    List<int>? ServiceIds = null
);

public record UpdateProductRequest(
    string? Name,
    string? Brand,
    decimal? Price,
    int? StockQuantity,
    int? LowStockThreshold,
    string? Unit,
    bool? IsActive,
    int? SortOrder,
    List<int>? ServiceIds = null
);

public record AdjustStockRequest(
    int Quantity,
    string? Reason
);
