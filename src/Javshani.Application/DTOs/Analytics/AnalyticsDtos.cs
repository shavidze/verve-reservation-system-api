namespace Javshani.Application.DTOs.Analytics;

public class TopClientDto
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public int AppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public DateTime LastVisit { get; set; }
}

public class TopClientAppointmentDto
{
    public int AppointmentId { get; set; }
    public int ClientId { get; set; }
    public string ServiceName { get; set; } = "";
    public string? SpecialistName { get; set; }
    public DateTime StartTime { get; set; }
    public decimal Amount { get; set; }
    public string? PaymentMethod { get; set; }
}

public record TopClientsResult(
    List<TopClientDto> Clients,
    List<TopClientAppointmentDto> Appointments
);

public class PassiveClientDto
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public DateTime LastVisit { get; set; }
    public int TotalAppointments { get; set; }
    public int DaysSinceLastVisit { get; set; }
}

public class SpecialistPerformanceDto
{
    public int SpecialistId { get; set; }
    public string SpecialistName { get; set; } = "";
    public string? SpecialistColor { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledCount { get; set; }
    public int NoShowCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public int UniqueClients { get; set; }
    public int WorkingDays { get; set; }
}

/// <summary>კლიენტების დაბრუნების მაჩვენებლები (მხოლოდ ჩატარებული ვიზიტები).</summary>
public class ClientRetentionStatsDto
{
    public int TotalClients { get; set; }
    /// <summary>ზუსტად 1 ჩატარებული ვიზიტი პერიოდში.</summary>
    public int OneTimeClients { get; set; }
    /// <summary>2+ ჩატარებული ვიზიტი პერიოდში.</summary>
    public int RepeatClients { get; set; }
    /// <summary>1-ჯერ მოსულებიდან, ვისაც ამ ვიზიტის შემდეგ დღემდე არცერთი ჩატარებული ვიზიტი არ აქვს.</summary>
    public int LostClients { get; set; }
}

public class VisitCountBucketDto
{
    /// <summary>ვიზიტების რაოდენობა (1–5). IsOrMore=true ნიშნავს "Visits-ზე მეტს".</summary>
    public int Visits { get; set; }
    public bool IsOrMore { get; set; }
    public int Clients { get; set; }
}

public class SpecialistRetentionDto : ClientRetentionStatsDto
{
    public int SpecialistId { get; set; }
    public string SpecialistName { get; set; } = "";
    public string? SpecialistColor { get; set; }
}

public class LostClientDto
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public DateTime VisitDate { get; set; }
    public string ServiceName { get; set; } = "";
    public string? SpecialistName { get; set; }
}

public record ClientRetentionResult(
    ClientRetentionStatsDto Summary,
    List<VisitCountBucketDto> Distribution,
    List<SpecialistRetentionDto> BySpecialist,
    List<LostClientDto> LostClients
);