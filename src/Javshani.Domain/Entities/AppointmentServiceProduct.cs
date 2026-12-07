namespace Javshani.Domain.Entities;

public class AppointmentServiceProduct
{
    public int Id { get; set; }
    public int AppointmentServiceId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }

    public AppointmentServiceEntity AppointmentService { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
