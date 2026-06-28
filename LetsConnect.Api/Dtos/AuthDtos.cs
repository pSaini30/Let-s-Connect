namespace LetsConnect.Api.Dtos;

public sealed record SignupRequest(string Username, string DisplayName, string Password);
public sealed record LoginRequest(string Username, string Password);
public sealed record AuthResponse(Guid UserId, string Username, string DisplayName, string Token, DateTimeOffset ExpiresAt);
public sealed record UserSummary(Guid Id, string Username, string DisplayName);
