namespace LetsConnect.Api.Domain;

public sealed class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SenderId { get; set; }
    public AppUser Sender { get; set; } = default!;
    public Guid ReceiverId { get; set; }
    public AppUser Receiver { get; set; } = default!;
    public required byte[] CipherText { get; set; }
    public required byte[] Nonce { get; set; }
    public required byte[] Tag { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
}
