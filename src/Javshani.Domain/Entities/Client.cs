namespace Javshani.Domain.Entities;

public class Client : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Notes { get; set; }

    /// <summary>საქართველოს პირადი ნომერი (11 ციფრი). საჭიროა EHR-ში გადასაცემად.</summary>
    public string? PersonalNumber { get; set; }
    public DateOnly? BirthDate { get; set; }

    /// <summary>პაციენტს საქართველოში პირადი ნომერი არ აქვს მინიჭებული, ამიტომ EHR-ის ვალდებულება არ ვრცელდება.</summary>
    public bool HasNoPersonalNumber { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = [];
}
