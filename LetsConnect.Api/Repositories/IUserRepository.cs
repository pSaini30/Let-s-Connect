using LetsConnect.Api.Domain;

namespace LetsConnect.Api.Repositories;

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken);
    Task<IReadOnlyList<AppUser>> SearchAsync(string username, Guid currentUserId, CancellationToken cancellationToken);
    Task AddAsync(AppUser user, CancellationToken cancellationToken);
}
