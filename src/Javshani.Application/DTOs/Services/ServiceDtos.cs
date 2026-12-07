using Javshani.Domain.Enums;

namespace Javshani.Application.DTOs.Services;

public class ServiceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Duration { get; set; }
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public Gender Gender { get; set; } = Gender.Unisex;
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public List<int> SpecialistIds { get; set; } = [];
}

public record CreateServiceRequest(
    string Name,
    int Duration,
    decimal Price,
    string? Description,
    Gender? Gender = null,
    int SortOrder = 0,
    List<int>? SpecialistIds = null
);

public record UpdateServiceRequest(
    string? Name,
    int? Duration,
    decimal? Price,
    string? Description,
    Gender? Gender,
    bool? IsActive,
    int? SortOrder,
    List<int>? SpecialistIds = null
);
