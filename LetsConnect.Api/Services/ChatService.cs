using LetsConnect.Api.Data;
using LetsConnect.Api.Domain;
using LetsConnect.Api.Dtos;
using LetsConnect.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsConnect.Api.Services;

public interface IChatService
{
    Task<ChatMessageDto> SendAsync(Guid senderId, Guid receiverId, string body, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessageDto>> GetConversationAsync(Guid currentUserId, Guid otherUserId, CancellationToken cancellationToken);
}

public sealed class ChatService(
    LetsConnectDbContext dbContext,
    IConnectionService connections,
    IMessageEncryptor encryptor) : IChatService
{
    public async Task<ChatMessageDto> SendAsync(Guid senderId, Guid receiverId, string body, CancellationToken cancellationToken)
    {
        if (!await connections.AreConnectedAsync(senderId, receiverId, cancellationToken))
        {
            throw new InvalidOperationException("You can chat only after the connection request is accepted.");
        }

        var encrypted = encryptor.Encrypt(body);
        var message = new ChatMessage
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            CipherText = encrypted.CipherText,
            Nonce = encrypted.Nonce,
            Tag = encrypted.Tag
        };

        dbContext.ChatMessages.Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ChatMessageDto(message.Id, senderId, receiverId, body, message.SentAt);
    }

    public async Task<IReadOnlyList<ChatMessageDto>> GetConversationAsync(Guid currentUserId, Guid otherUserId, CancellationToken cancellationToken)
    {
        if (!await connections.AreConnectedAsync(currentUserId, otherUserId, cancellationToken))
        {
            throw new InvalidOperationException("You can view chat only after connecting.");
        }

        var messages = await dbContext.ChatMessages
            .Where(message =>
                message.SenderId == currentUserId && message.ReceiverId == otherUserId ||
                message.SenderId == otherUserId && message.ReceiverId == currentUserId)
            .OrderBy(message => message.SentAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return messages
            .Select(message => new ChatMessageDto(
                message.Id,
                message.SenderId,
                message.ReceiverId,
                encryptor.Decrypt(new EncryptedPayload(message.CipherText, message.Nonce, message.Tag)),
                message.SentAt))
            .ToList();
    }
}
