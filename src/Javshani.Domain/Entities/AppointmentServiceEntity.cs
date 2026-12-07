namespace Javshani.Domain.Entities;

public class AppointmentServiceEntity
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int ServiceId { get; set; }
    public decimal Price { get; set; }
    public int Duration { get; set; }
    public int SortOrder { get; set; }

    public Appointment Appointment { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public ICollection<AppointmentServiceProduct> Products { get; set; } = [];
}
