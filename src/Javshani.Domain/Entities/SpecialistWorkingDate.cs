namespace Javshani.Domain.Entities;

public class SpecialistWorkingDate
{
    public int SpecialistId { get; set; }
    public DateTime Date { get; set; }

    public Specialist Specialist { get; set; } = null!;
}
