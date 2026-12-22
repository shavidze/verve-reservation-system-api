namespace Javshani.Domain.Entities;

using Javshani.Domain.Enums;

/// <summary>
/// დასრულებული ვიზიტის სამედიცინო ჩანაწერი, რომელიც EHR სისტემას უნდა გადაეცეს.
/// </summary>
public class VisitRecord : BaseEntity
{
    public int AppointmentId { get; set; }

    /// <summary>ძირითადი დიაგნოზი, ICD-10 კოდი.</summary>
    public string? PrimaryDiagnosis { get; set; }

    /// <summary>თანმხლები დიაგნოზები, მძიმით გამოყოფილი ICD-10 კოდები.</summary>
    public string? SecondaryDiagnoses { get; set; }

    public string? Notes { get; set; }
    public VisitRecordStatus Status { get; set; } = VisitRecordStatus.Draft;
    public string? ExemptReason { get; set; }

    /// <summary>ჩანაწერის ნომერი EHR პორტალში, თუ თანამშრომელმა მიუთითა.</summary>
    public string? ExternalNumber { get; set; }

    public DateTime? SubmittedAt { get; set; }

    /// <summary>ვინ შეცვალა ჩანაწერი ბოლოს (გადაცემულად მონიშვნის ჩათვლით).</summary>
    public int? UpdatedByUserId { get; set; }
    public string UpdatedByName { get; set; } = string.Empty;

    public Appointment Appointment { get; set; } = null!;
    public ICollection<VisitRecordProcedure> Procedures { get; set; } = [];
}
