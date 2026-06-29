using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Infrastructure.Services;

public class MembershipQueryService : IMembershipQueryService
{
    private readonly IdentityDbContext _dbContext;

    public MembershipQueryService(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> GetMemberCountAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Memberships
            .Where(m => m.OrganizationId == organizationId)
            .CountAsync(cancellationToken);
    }

    public async Task<bool> IsMemberAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Memberships
            .AnyAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);
    }

    public async Task<bool> IsEmailMemberAsync(
        string email,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return await _dbContext.Memberships
            .Where(m => m.OrganizationId == organizationId)
            .Join(_dbContext.Users,
                m => m.UserId,
                u => u.Id,
                (m, u) => u.Email)
            .AnyAsync(e => e == normalizedEmail, cancellationToken);
    }

    public async Task<Guid?> GetUserIdForMembershipAsync(
        Guid membershipId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
        return membership?.UserId;
    }

    public async Task<List<Guid>> GetOrganizationIdsForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Memberships
            .Where(m => m.UserId == userId)
            .Select(m => m.OrganizationId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetUserIdsForOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Memberships
            .Where(m => m.OrganizationId == organizationId)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);
    }

    public async Task RemoveMemberAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);

        if (membership != null)
        {
            membership.Remove();
            _dbContext.Memberships.Remove(membership);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
