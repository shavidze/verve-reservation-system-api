namespace Javshani.Infrastructure.Services;

using System.Net.Http.Headers;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Javshani.Application.Configuration;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;

/// <summary>
/// სამინისტროს EHR ვებსერვისი (ASMX, SOAP 1.1). მოთხოვნა პაროლს შეიცავს, ამიტომ ლოგში არ იწერება,
/// ხოლო სერვისის შეცდომის ტექსტიდან პაროლი იშლება, სანამ მომხმარებელს ეჩვენება.
/// </summary>
public class EhrSoapClient : IEhrClient
{
    private const int BadGateway = 502;
    private const int MaxErrorLength = 300;

    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace Service = "http://tempuri.org/";
    private static readonly XNamespace Schema = "http://www.w3.org/2001/XMLSchema";

    private readonly HttpClient _httpClient;
    private readonly EhrSettings _settings;
    private readonly ILogger<EhrSoapClient> _logger;

    public EhrSoapClient(HttpClient httpClient, IOptions<EhrSettings> settings, ILogger<EhrSoapClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<List<Dictionary<string, string>>> GetClassificationListAsync(string userName, string password)
        => ToRows(await CallAsync("GetClassificationList", userName, password), password);

    public async Task<List<Dictionary<string, string>>> GetClassificationAsync(
        string userName, string password, int classId)
        => ToRows(await CallAsync("GetClassificationByID", userName, password, new XElement(Service + "ClassID", classId)), password);

    private async Task<XElement> CallAsync(
        string method, string userName, string password, params XElement[] arguments)
    {
        var envelope = new XDocument(
            new XElement(Soap + "Envelope",
                new XElement(Soap + "Body",
                    new XElement(Service + method,
                        new XElement(Service + "UserName", userName),
                        new XElement(Service + "UserPass", password),
                        arguments))));

        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.ServiceUrl)
        {
            Content = new StringContent(
                envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, new MediaTypeHeaderValue("text/xml", "utf-8"))
        };
        request.Headers.Add("SOAPAction", $"\"{Service.NamespaceName}{method}\"");

        try
        {
            using var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("EHR {Method} failed with HTTP {Status}", method, (int)response.StatusCode);
                // ASMX შეცდომას HTTP 500-ით და SOAP Fault-ით აბრუნებს.
                throw new BusinessException(
                    FaultText(body) is { } fault
                        ? $"EHR სერვისის პასუხი: {Clean(fault, password)}"
                        : $"EHR სერვისმა შეცდომა დააბრუნა (HTTP {(int)response.StatusCode})",
                    BadGateway);
            }

            return Parse(body).Descendants(Service + $"{method}Result").FirstOrDefault()
                ?? throw new BusinessException("EHR სერვისის პასუხი ცარიელია", BadGateway);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning("EHR {Method} unreachable: {Error} {Reason}",
                method, ex.GetType().Name, (ex as HttpRequestException)?.HttpRequestError);
            throw new BusinessException("EHR სერვისს ვერ დავუკავშირდით. სცადეთ მოგვიანებით", BadGateway);
        }
        catch (XmlException)
        {
            _logger.LogWarning("EHR {Method} returned invalid XML", method);
            throw new BusinessException("EHR სერვისის პასუხი ვერ წავიკითხეთ", BadGateway);
        }
    }

    private static XDocument Parse(string xml)
    {
        using var reader = XmlReader.Create(
            new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    private static string? FaultText(string body)
    {
        try
        {
            var text = Parse(body).Descendants("faultstring").FirstOrDefault()?.Value.Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static string Clean(string text, string password)
    {
        text = text.Replace(password, "***").Trim();
        return text.Length > MaxErrorLength ? text[..MaxErrorLength] : text;
    }

    /// <summary>
    /// დოკუმენტაცია პასუხის აგებულებას არ აღწერს, ამიტომ ჩანაწერად ითვლება ელემენტი, რომელსაც რამდენიმე
    /// ველი აქვს და ჩადგმული ელემენტები არა. თუ ასეთი არ არის, პასუხი შეცდომის ტექსტია.
    /// </summary>
    private static List<Dictionary<string, string>> ToRows(XElement result, string password)
    {
        // პასუხი შეიძლება ტექსტად ჩაწერილი XML იყოს.
        if (!result.HasElements && result.Value.TrimStart().StartsWith('<'))
        {
            try
            {
                result = new XElement(result.Name, Parse(result.Value).Root);
            }
            catch (XmlException)
            {
                throw new BusinessException("EHR სერვისის პასუხი ვერ წავიკითხეთ", BadGateway);
            }
        }

        var rows = result.Descendants()
            .Where(e => e.Name.Namespace != Schema
                && e.Elements().Skip(1).Any()
                && e.Elements().All(c => !c.HasElements && c.Name.Namespace != Schema))
            .Select(e => e.Elements()
                .GroupBy(c => c.Name.LocalName)
                .ToDictionary(g => g.Key, g => g.First().Value.Trim()))
            .ToList();
        if (rows.Count > 0)
            return rows;

        var text = Clean(result.Value, password);
        throw new BusinessException(
            text.Length > 0 ? $"EHR სერვისის პასუხი: {text}" : "EHR სერვისის პასუხი ცარიელია", BadGateway);
    }
}
