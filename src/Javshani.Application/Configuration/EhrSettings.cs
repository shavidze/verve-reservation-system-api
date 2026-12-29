namespace Javshani.Application.Configuration;

public class EhrSettings
{
    public string ServiceUrl { get; set; } = "https://ehrsvc.moh.gov.ge/ws.asmx";

    /// <summary>
    /// საქართველოში მდებარე შუამავლის მისამართი (host:port), რადგან სერვისი უცხოური IP-დან მიუწვდომელია.
    /// ცარიელი ნიშნავს პირდაპირ კავშირს. შიფრაცია ბოლომდე ServiceUrl-ის სერვერამდე მიდის,
    /// ამიტომ შუამავალი მოთხოვნას ვერ კითხულობს.
    /// </summary>
    public string? Relay { get; set; }
}
