namespace Javshani.Domain.Entities;

public class SpecialistService
{
    public int SpecialistId { get; set; }
    public int ServiceId { get; set; }

    public Specialist Specialist { get; set; } = null!;
    public Service Service { get; set; } = null!;
}
