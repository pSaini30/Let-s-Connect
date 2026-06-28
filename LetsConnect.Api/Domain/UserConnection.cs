namespace LetsConnect.Api.Domain;

public sealed class UserConnection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserAId { get; set; }
    public AppUser UserA { get; set; } = default!;
    public Guid UserBId { get; set; }
    public AppUser UserB { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public static (Guid UserAId, Guid UserBId) Normalize(Guid firstUserId, Guid secondUserId)
    {
        return firstUserId.CompareTo(secondUserId) < 0
            ? (firstUserId, secondUserId)
            : (secondUserId, firstUserId);
    }
}
