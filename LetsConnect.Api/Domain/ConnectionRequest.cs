namespace LetsConnect.Api.Domain;

public enum ConnectionRequestStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2
}

public sealed class ConnectionRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequesterId { get; set; }
    public AppUser Requester { get; set; } = default!;
    public Guid ReceiverId { get; set; }
    public AppUser Receiver { get; set; } = default!;
    public ConnectionRequestStatus Status { get; set; } = ConnectionRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }
}
