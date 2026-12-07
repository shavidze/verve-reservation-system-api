namespace Javshani.Domain.Entities;

/// <summary>
/// ბრაუზერის/ტელეფონის Web Push გამოწერა — ერთ მომხმარებელს შეიძლება რამდენიმე მოწყობილობა ჰქონდეს.
/// </summary>
public class PushSubscription : BaseEntity
{
    public int UserId { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;

    public User User { get; set; } = null!;
}
