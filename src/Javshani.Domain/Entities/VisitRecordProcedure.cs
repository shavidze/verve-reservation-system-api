namespace Javshani.Domain.Entities;

/// <summary>
/// ვიზიტზე ჩატარებული პროცედურა. სახელი და კოდი ასლია, რომ სერვისის შემდგომმა ცვლილებამ ჩანაწერი არ შეცვალოს.
/// </summary>
public class VisitRecordProcedure
{
    public int Id { get; set; }
    public int VisitRecordId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NcspCode { get; set; }

    /// <summary>პროცედურის ფასი ლარებში, რომელიც EHR-ს გადაეცემა. ძველ ჩანაწერებში ცარიელია.</summary>
    public decimal? Price { get; set; }
    public int SortOrder { get; set; }

    public VisitRecord VisitRecord { get; set; } = null!;
}
