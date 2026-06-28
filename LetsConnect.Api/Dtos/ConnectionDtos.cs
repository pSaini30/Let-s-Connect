namespace LetsConnect.Api.Dtos;

public sealed record SendConnectionRequest(Guid ReceiverId);
public sealed record ConnectionRequestResponse(Guid RequestId);
public sealed record ConnectionRequestDto(Guid Id, UserSummary Requester, DateTimeOffset CreatedAt);
public sealed record ContactDto(Guid Id, string Username, string DisplayName);
