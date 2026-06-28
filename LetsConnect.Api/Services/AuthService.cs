using System.Security.Cryptography;
using LetsConnect.Api.Data;
using LetsConnect.Api.Domain;
using LetsConnect.Api.Dtos;
using LetsConnect.Api.Infrastructure;
using LetsConnect.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LetsConnect.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AppUser?> ValidateTokenAsync(string? token, CancellationToken cancellationToken);
}

public sealed class AuthService(
    LetsConnectDbContext dbContext,
    IUserRepository users,
    IPasswordHasher passwordHasher) : IAuthService
{
    public async Task<AuthResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken)
    {
        var username = NormalizeUsername(request.Username);
        if (username.Length is < 3 or > 32)
        {
            throw new InvalidOperationException("Username must be between 3 and 32 characters.");
        }

        if (await users.GetByUsernameAsync(username, cancellationToken) is not null)
        {
            throw new InvalidOperationException("Username is already taken.");
        }

        var password = passwordHasher.Hash(request.Password);
        var user = new AppUser
        {
            Username = username,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? username : request.DisplayName.Trim(),
            PasswordHash = password.Hash,
            PasswordSalt = password.Salt
        };

        await users.AddAsync(user, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await IssueTokenAsync(user, cancellationToken);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.GetByUsernameAsync(request.Username, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            return null;
        }

        return await IssueTokenAsync(user, cancellationToken);
    }

    public async Task<AppUser?> ValidateTokenAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        byte[] rawToken;
        try
        {
            rawToken = Convert.FromBase64String(token);
        }
        catch (FormatException)
        {
            return null;
        }

        var tokenHash = SHA256.HashData(rawToken);
        var session = await dbContext.SessionTokens
            .Include(session => session.User)
            .FirstOrDefaultAsync(session => session.TokenHash == tokenHash && session.ExpiresAt > DateTimeOffset.UtcNow, cancellationToken);

        return session?.User;
    }

    private async Task<AuthResponse> IssueTokenAsync(AppUser user, CancellationToken cancellationToken)
    {
        var rawToken = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(rawToken);
        var expiresAt = DateTimeOffset.UtcNow.AddDays(7);

        dbContext.SessionTokens.Add(new SessionToken
        {
            UserId = user.Id,
            TokenHash = SHA256.HashData(rawToken),
            ExpiresAt = expiresAt
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(user.Id, user.Username, user.DisplayName, token, expiresAt);
    }

    private static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }
}
