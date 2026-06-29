using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Application.GetMe;

namespace DevSync.Modules.Identity.Application.GetOrganizations;

public record GetOrganizationsQuery : IQuery<List<UserMembershipDto>>;

public class GetOrganizationsQueryHandler : IQueryHandler<GetOrganizationsQuery, List<UserMembershipDto>>
{
    private readonly IdentityDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public GetOrganizationsQueryHandler(
        IdentityDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result<List<UserMembershipDto>>> Handle(
        GetOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        if (userId == null)
        {
            return Result.Failure<List<UserMembershipDto>>(new Error("Identity.Unauthorized", "User is not authenticated."));
        }

        var memberships = await _dbContext.Memberships
            .Where(m => m.UserId == userId)
            .ToListAsync(cancellationToken);

        var membershipDtos = new List<UserMembershipDto>();

        foreach (var membership in memberships)
        {
            var roles = await _dbContext.MembershipRoles
                .Where(mr => mr.MembershipId == membership.Id)
                .Join(_dbContext.Roles,
                    mr => mr.RoleId,
                    r => r.Id,
                    (mr, r) => r.Name)
                .ToListAsync(cancellationToken);

            membershipDtos.Add(new UserMembershipDto(membership.OrganizationId, roles));
        }

        return Result.Success(membershipDtos);
    }
}
