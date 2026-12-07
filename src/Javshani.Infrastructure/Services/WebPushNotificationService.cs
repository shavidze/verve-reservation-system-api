namespace Javshani.Infrastructure.Services;

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Javshani.Application.Configuration;
using Javshani.Application.DTOs.Push;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Persistence;
using WebPush;
using PushSubscriptionEntity = Javshani.Domain.Entities.PushSubscription;

public class WebPushNotificationService : IPushNotificationService
{
    private readonly TenantDbContext _db;
    private readonly WebPushSettings _settings;
    private readonly ILogger<WebPushNotificationService> _logger;

    public WebPushNotificationService(
        TenantDbContext db,
        IOptions<WebPushSettings> settings,
        ILogger<WebPushNotificationService> logger)
    {
        _db = db;
        _settings = settings.Value;
        _logger = logger;
    }

    public string GetPublicKey() => _settings.PublicKey;

    public async Task SubscribeAsync(int userId, PushSubscribeRequest request)
    {
        if (userId == 0)
            throw new UnauthorizedException();

        if (string.IsNullOrWhiteSpace(request.Endpoint)
            || string.IsNullOrWhiteSpace(request.P256dh)
            || string.IsNullOrWhiteSpace(request.Auth))
            throw new ValidationException("endpoint", "არასწორი push გამოწერა");

        var existing = await _db.PushSubscription
            .FirstOrDefaultAsync(s => s.Endpoint == request.Endpoint);

        if (existing is null)
        {
            _db.PushSubscription.Add(new PushSubscriptionEntity
            {
                UserId = userId,
                Endpoint = request.Endpoint,
                P256dh = request.P256dh,
                Auth = request.Auth,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            // იგივე მოწყობილობა — შეიძლება სხვა მომხმარებლით შევიდა ან გასაღებები განახლდა.
            existing.UserId = userId;
            existing.P256dh = request.P256dh;
            existing.Auth = request.Auth;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
    }

    public async Task UnsubscribeAsync(string endpoint)
    {
        var existing = await _db.PushSubscription.FirstOrDefaultAsync(s => s.Endpoint == endpoint);
        if (existing is null)
            return;

        _db.PushSubscription.Remove(existing);
        await _db.SaveChangesAsync();
    }

    public async Task<int> SendToAllAsync(string title, string body, string url, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_settings.PublicKey) || string.IsNullOrEmpty(_settings.PrivateKey))
        {
            _logger.LogWarning("WebPush VAPID გასაღებები არ არის კონფიგურირებული — push გამოტოვებული");
            return 0;
        }

        var subscriptions = await _db.PushSubscription.ToListAsync(ct);
        if (subscriptions.Count == 0)
            return 0;

        var payload = JsonSerializer.Serialize(new { title, body, url });
        var vapid = new VapidDetails(_settings.Subject, _settings.PublicKey, _settings.PrivateKey);
        var client = new WebPushClient();
        var sent = 0;

        foreach (var sub in subscriptions)
        {
            try
            {
                await client.SendNotificationAsync(
                    new PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth), payload, vapid, ct);
                sent++;
            }
            catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // მოწყობილობამ გამოწერა გააუქმა — ვშლით.
                _db.PushSubscription.Remove(sub);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "push გაგზავნა ჩავარდა (subscription {Id})", sub.Id);
            }
        }

        await _db.SaveChangesAsync(ct);
        return sent;
    }
}
