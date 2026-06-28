using LetsConnect.Api.Data;
using LetsConnect.Api.Domain;
using LetsConnect.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LetsConnect.Api.Services;

public interface IConnectionService
{
    Task<ConnectionRequestResponse> SendRequestAsync(Guid requesterId, Guid receiverId, CancellationToken cancellationToken);
    Task AcceptRequestAsync(Guid receiverId, Guid requestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConnectionRequestDto>> GetPendingAsync(Guid receiverId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ContactDto>> GetContactsAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> AreConnectedAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken);
}

public sealed class ConnectionService(LetsConnectDbContext dbContext) : IConnectionService
{
    public async Task<ConnectionRequestResponse> SendRequestAsync(Guid requesterId, Guid receiverId, CancellationToken cancellationToken)
    {
        if (requesterId == receiverId)
        {
            throw new InvalidOperationException("You cannot connect with yourself.");
        }

        if (await AreConnectedAsync(requesterId, receiverId, cancellationToken))
        {
            throw new InvalidOperationException("You are already connected.");
        }

        var exists = await dbContext.ConnectionRequests.AnyAsync(request =>
            request.RequesterId == requesterId && request.ReceiverId == receiverId ||
            request.RequesterId == receiverId && request.ReceiverId == requesterId,
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("A connection request already exists.");
        }

        var connectionRequest = new ConnectionRequest
        {
            RequesterId = requesterId,
            ReceiverId = receiverId
        };

        dbContext.ConnectionRequests.Add(connectionRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ConnectionRequestResponse(connectionRequest.Id);
    }

    public async Task AcceptRequestAsync(Guid receiverId, Guid requestId, CancellationToken cancellationToken)
    {
        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(request => request.Id == requestId && request.ReceiverId == receiverId, cancellationToken)
            ?? throw new InvalidOperationException("Connection request was not found.");

        if (request.Status != ConnectionRequestStatus.Pending)
        {
            throw new InvalidOperationException("Connection request has already been handled.");
        }

        var normalized = UserConnection.Normalize(request.RequesterId, request.ReceiverId);

        request.Status = ConnectionRequestStatus.Accepted;
        request.RespondedAt = DateTimeOffset.UtcNow;

        dbContext.UserConnections.Add(new UserConnection
        {
            UserAId = normalized.UserAId,
            UserBId = normalized.UserBId
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConnectionRequestDto>> GetPendingAsync(Guid receiverId, CancellationToken cancellationToken)
    {
        return await dbContext.ConnectionRequests
            .Include(request => request.Requester)
            .Where(request => request.ReceiverId == receiverId && request.Status == ConnectionRequestStatus.Pending)
            .OrderByDescending(request => request.CreatedAt)
            .Select(request => new ConnectionRequestDto(
                request.Id,
                new UserSummary(request.Requester.Id, request.Requester.Username, request.Requester.DisplayName),
                request.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ContactDto>> GetContactsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.UserConnections
            .Where(connection => connection.UserAId == userId || connection.UserBId == userId)
            .Select(connection => connection.UserAId == userId ? connection.UserB : connection.UserA)
            .OrderBy(user => user.Username)
            .Select(user => new ContactDto(user.Id, user.Username, user.DisplayName))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> AreConnectedAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken)
    {
        var normalized = UserConnection.Normalize(firstUserId, secondUserId);

        return dbContext.UserConnections.AnyAsync(connection =>
            connection.UserAId == normalized.UserAId && connection.UserBId == normalized.UserBId,
            cancellationToken);
    }
}
