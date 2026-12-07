namespace Javshani.Application.DTOs.Clients;

public class ClientDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ClientDetailDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int AppointmentCount { get; set; }
}

public record CreateClientRequest(
    string FirstName,
    string LastName,
    string Phone,
    string? Notes
);

public record UpdateClientRequest(
    string? FirstName,
    string? LastName,
    string? Phone,
    string? Notes
);

public record ClientFilterRequest(
    int Page = 1,
    int PageSize = 20,
    string? Search = null
);
