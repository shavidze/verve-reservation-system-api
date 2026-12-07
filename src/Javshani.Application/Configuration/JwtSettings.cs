namespace Javshani.Application.Configuration;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Javshani";
    public string Audience { get; set; } = "JavshaniApp";
    public int ExpirationDays { get; set; } = 30;
}
