using LetsConnect.Api.Data;
using LetsConnect.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LetsConnect.Api.Repositories;

public sealed class UserRepository(LetsConnectDbContext dbContext) : IUserRepository
{
    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
    }

    public Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        var normalized = username.Trim().ToLowerInvariant();
        return dbContext.Users.FirstOrDefaultAsync(user => user.Username == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<AppUser>> SearchAsync(string username, Guid currentUserId, CancellationToken cancellationToken)
    {
        var normalized = username.Trim().ToLowerInvariant();

        return await dbContext.Users
            .Where(user => user.Id != currentUserId && user.Username.Contains(normalized))
            .OrderBy(user => user.Username)
            .Take(20)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(AppUser user, CancellationToken cancellationToken)
    {
        dbContext.Users.Add(user);
        return Task.CompletedTask;
    }
}
