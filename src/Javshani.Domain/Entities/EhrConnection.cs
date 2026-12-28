namespace Javshani.Domain.Entities;

/// <summary>
/// დაწესებულების მომხმარებელი სამინისტროს EHR სერვისისთვის. ბაზაში მაქსიმუმ ერთი ჩანაწერია.
/// </summary>
public class EhrConnection : BaseEntity
{
    public string UserName { get; set; } = string.Empty;

    /// <summary>დაშიფრული პაროლი (ISecretProtector). ღია ტექსტით არსად ინახება და API-დან არ ბრუნდება.</summary>
    public string ProtectedPassword { get; set; } = string.Empty;

    public string UpdatedByName { get; set; } = string.Empty;
}
