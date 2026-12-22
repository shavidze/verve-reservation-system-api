using Javshani.Domain.Enums;

namespace Javshani.Domain.Entities;

public class Service : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public int Duration { get; set; }
    public decimal Price { get; set; }
    public string? Description { get; set; }

    /// <summary>პროცედურის NCSP კოდი EHR-ში გადასაცემად.</summary>
    public string? NcspCode { get; set; }
    public Gender Gender { get; set; } = Gender.Unisex;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public int SortOrder { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = [];
    public ICollection<SpecialistService> SpecialistServices { get; set; } = [];
    public ICollection<ServiceProduct> ServiceProducts { get; set; } = [];
}
