namespace Javshani.Domain.Entities;

public class ServiceProduct
{
    public int ServiceId { get; set; }
    public int ProductId { get; set; }

    public Service Service { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
