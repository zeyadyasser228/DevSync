using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.GetMe;

public record GetMeQuery : IQuery<UserInfoDto>;

public record UserInfoDto(
    Guid Id,
    string Email,
    string FullName,
    string? GitHubUsername,
    List<UserMembershipDto> Memberships);

public record UserMembershipDto(Guid OrganizationId, List<string> Roles);

public class GetMeQueryHandler : IQueryHandler<GetMeQuery, UserInfoDto>
{
    private readonly IdentityDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public GetMeQueryHandler(
        IdentityDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result<UserInfoDto>> Handle(
        GetMeQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        if (userId == null)
        {
            return Result.Failure<UserInfoDto>(new Error("Identity.Unauthorized", "User is not authenticated."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            return Result.Failure<UserInfoDto>(new Error("Identity.UserNotFound", "User details not found."));
        }

        var memberships = await _dbContext.Memberships
            .Where(m => m.UserId == user.Id)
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

        return Result.Success(new UserInfoDto(
            user.Id,
            user.Email,
            user.FullName,
            user.GitHubUsername,
            membershipDtos));
    }
}
