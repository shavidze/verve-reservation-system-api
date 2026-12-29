namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

/// <summary>
/// ვინ და როდის ნახა ან შეცვალა სამედიცინო ჩანაწერი. ბრძანება №01-1/ნ, მუხლი 12: ინახება მინიმუმ 3 წელი.
/// განზრახ არ აქვს foreign key, რომ ჯავშნის ან მომხმარებლის წაშლამ ჟურნალი არ შეცვალოს.
/// პირადი ნომერი და დიაგნოზი აქ არ იწერება.
/// </summary>
public class VisitRecordAccessLog : BaseEntity
{
    public VisitRecordAction Action { get; set; }
    public int? UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public int? ClientId { get; set; }
    public int? SpecialistId { get; set; }
}
