namespace LetsConnect.Api.Dtos;

public sealed record SendMessageRequest(Guid ReceiverId, string Body);
public sealed record ChatMessageDto(Guid Id, Guid SenderId, Guid ReceiverId, string Body, DateTimeOffset SentAt);
