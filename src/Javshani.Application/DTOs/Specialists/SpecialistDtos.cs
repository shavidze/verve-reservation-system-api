namespace Javshani.Application.DTOs.Specialists;

using Javshani.Application.DTOs.Services;

public class SpecialistDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Name { get; set; } = ""; // computed: FirstName + " " + LastName, for display
    public string? Specialty { get; set; }
    public string Color { get; set; } = "";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    /// <summary>საკომისიო პროცენტი (0–100).</summary>
    public decimal CommissionRate { get; set; }
    /// <summary>ISO date strings (yyyy-MM-dd) when specialist works.</summary>
    public List<string> WorkingDates { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

public class SpecialistDetailDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Specialty { get; set; }
    public string Color { get; set; } = "";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    /// <summary>საკომისიო პროცენტი (0–100).</summary>
    public decimal CommissionRate { get; set; }
    public List<string> WorkingDates { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<ServiceDto> Services { get; set; } = [];
}

public record CreateSpecialistRequest(
    string FirstName,
    string LastName,
    string Phone,
    string? Specialty,
    string Color,
    List<string>? WorkingDates,
    List<int>? ServiceIds,
    int SortOrder = 0,
    decimal CommissionRate = 0
);

public record UpdateSpecialistRequest(
    string? FirstName,
    string? LastName,
    string? Phone,
    string? Specialty,
    string? Color,
    bool? IsActive,
    int? SortOrder,
    List<string>? WorkingDates,
    List<int>? ServiceIds,
    decimal? CommissionRate = null
);
