namespace Javshani.Application.Configuration;

public class SmsOfficeSettings
{
    public string BaseUrl { get; set; } = "https://smsoffice.ge/api/v2/";
    public string ApiKey { get; set; } = string.Empty;
    public string Sender { get; set; } = "smsoffice";
    public bool Urgent { get; set; } = true;
}
