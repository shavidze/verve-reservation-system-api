namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Push;

public interface IPushNotificationService
{
    string GetPublicKey();
    Task SubscribeAsync(int userId, PushSubscribeRequest request);
    Task UnsubscribeAsync(string endpoint);
    /// <summary>აგზავნის ნოტიფიკაციას ყველა გამოწერილ მოწყობილობაზე; აბრუნებს წარმატებით გაგზავნილების რაოდენობას.</summary>
    Task<int> SendToAllAsync(string title, string body, string url, CancellationToken ct = default);
}
