namespace Javshani.Application.Interfaces;

/// <summary>სამინისტროს EHR სერვისი (SOAP). ყოველი ჩანაწერი არის ველის სახელი და მნიშვნელობა.</summary>
public interface IEhrClient
{
    Task<List<Dictionary<string, string>>> GetClassificationListAsync(string userName, string password);
    Task<List<Dictionary<string, string>>> GetClassificationAsync(string userName, string password, int classId);
}
