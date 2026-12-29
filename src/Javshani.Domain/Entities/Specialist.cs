namespace Javshani.Domain.Entities;

public class Specialist : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public string Color { get; set; } = "#8b6f5c";
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    /// <summary>საკომისიო პროცენტი (0–100) — რამდენ პროცენტში ზის სპეციალისტი პროცედურის ღირებულებაზე.</summary>
    public decimal CommissionRate { get; set; }

    /// <summary>EHR-ში ექიმი პირადი ნომრით და დაბადების თარიღით იდენტიფიცირდება. სპეციალისტის ჩვეულებრივ DTO-ებში არ ბრუნდება.</summary>
    public string? PersonalNumber { get; set; }
    public DateOnly? BirthDate { get; set; }

    public ICollection<SpecialistWorkingDate> WorkingDates { get; set; } = [];
    public ICollection<SpecialistService> SpecialistServices { get; set; } = [];
    public ICollection<Appointment> Appointments { get; set; } = [];
}
