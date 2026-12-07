namespace Javshani.Infrastructure.Services;

using System.Text.Json;
using System.Web;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Javshani.Application.Configuration;
using Javshani.Application.Interfaces;
using Javshani.Common.Tenancy;

public class SmsOfficeSmsService : ISmsService
{
    private readonly HttpClient _httpClient;
    private readonly SmsOfficeSettings _settings;
    private readonly ILogger<SmsOfficeSmsService> _logger;
    private readonly ITenantContext _tenant;

    public SmsOfficeSmsService(
        HttpClient httpClient,
        IOptions<SmsOfficeSettings> settings,
        ILogger<SmsOfficeSmsService> logger,
        ITenantContext tenant)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        _tenant = tenant;
    }

    public async Task SendSmsAsync(string phone, string message)
    {
        if (string.IsNullOrEmpty(_settings.ApiKey))
            throw new InvalidOperationException("SmsOffice არ არის კონფიგურირებული (ApiKey ცარიელია)");

        var query = HttpUtility.ParseQueryString(string.Empty);
        query["key"] = _settings.ApiKey;
        query["destination"] = phone;
        // ორგანიზაციის საკუთარი გამგზავნის სახელი, თუ მითითებულია
        query["sender"] = _tenant.Current?.Branding.SmsSender ?? _settings.Sender;
        query["content"] = message;
        query["urgent"] = _settings.Urgent ? "true" : "false";

        var requestUri = $"send/?{query}";

        var response = await _httpClient.GetAsync(requestUri);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "SmsOffice SMS ჩავარდა: {Phone}, status: {Status}, response: {Body}",
                phone, (int)response.StatusCode, body);
            throw new HttpRequestException(
                $"SmsOffice API-მ დააბრუნა {(int)response.StatusCode}: {body}");
        }

        // SmsOffice ყოველთვის 200 OK-ს ბრუნებს — წარმატება/შეცდომა body-ში "Success" ველშია.
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            var success = root.TryGetProperty("Success", out var s) && s.ValueKind == JsonValueKind.True;

            if (!success)
            {
                var apiMessage = root.TryGetProperty("Message", out var m) ? m.GetString() : null;
                var errorCode = root.TryGetProperty("ErrorCode", out var e) ? e.ToString() : null;
                _logger.LogError(
                    "SmsOffice SMS ჩავარდა (200 OK, Success=false): {Phone}, ErrorCode: {Code}, Message: {Message}, body: {Body}",
                    phone, errorCode, apiMessage, body);
                throw new HttpRequestException(
                    $"SmsOffice: {apiMessage ?? "უცნობი შეცდომა"} (ErrorCode: {errorCode})");
            }
        }
        catch (JsonException)
        {
            _logger.LogWarning(
                "SmsOffice response JSON ვერ წავიკითხეთ — ვთვლით წარმატებულად. Body: {Body}", body);
        }

        _logger.LogInformation(
            "SMS გაიგზავნა SmsOffice-დან: {Phone}, response: {Body}", phone, body);
    }
}
