using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Infrastructure.Services;

public class UserQueryService : IUserQueryService
{
    private readonly IdentityDbContext _dbContext;

    public UserQueryService(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => u.Id == userId)
            .Select(u => new UserDto(u.Id, u.Email, u.FullName))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<UserDto>> GetUsersByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new UserDto(u.Id, u.Email, u.FullName))
            .ToListAsync(cancellationToken);
    }
}
