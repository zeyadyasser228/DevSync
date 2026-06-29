using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Infrastructure.Services;

public class MemberProfileQueryService : IMemberProfileQueryService
{
    private readonly MembersDbContext _dbContext;

    public MemberProfileQueryService(MembersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsMemberActiveAsync(
        Guid memberId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var member = await _dbContext.Members
            .FirstOrDefaultAsync(m => m.Id == memberId && m.OrganizationId == organizationId, cancellationToken);

        return member != null && member.WorkStatus == WorkStatus.Active;
    }
}
