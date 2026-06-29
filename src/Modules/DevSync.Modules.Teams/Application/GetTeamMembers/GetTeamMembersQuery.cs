using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.GetTeamMembers;

public record TeamMemberDto(
    Guid MemberId,
    string FullName,
    string Email,
    DateTime JoinedAt,
    bool IsActive);

public record GetTeamMembersQuery(Guid TeamId) : IQuery<List<TeamMemberDto>>;

public class GetTeamMembersQueryHandler : IQueryHandler<GetTeamMembersQuery, List<TeamMemberDto>>
{
    private readonly TeamsDbContext _dbContext;
    private readonly IMembershipQueryService _membershipQuery;
    private readonly IUserQueryService _userQuery;

    public GetTeamMembersQueryHandler(
        TeamsDbContext dbContext,
        IMembershipQueryService membershipQuery,
        IUserQueryService userQuery)
    {
        _dbContext = dbContext;
        _membershipQuery = membershipQuery;
        _userQuery = userQuery;
    }

    public async Task<Result<List<TeamMemberDto>>> Handle(
        GetTeamMembersQuery request,
        CancellationToken cancellationToken)
    {
        var teamExists = await _dbContext.Teams.AnyAsync(t => t.Id == request.TeamId, cancellationToken);
        if (!teamExists)
        {
            return Result.Failure<List<TeamMemberDto>>(new Error("Team.NotFound", "Team not found."));
        }

        var teamMembers = await _dbContext.TeamMembers
            .Where(tm => tm.TeamId == request.TeamId)
            .ToListAsync(cancellationToken);

        var dtos = new List<TeamMemberDto>();

        foreach (var member in teamMembers)
        {
            var userId = await _membershipQuery.GetUserIdForMembershipAsync(member.MemberId, cancellationToken);
            if (userId.HasValue)
            {
                var user = await _userQuery.GetUserByIdAsync(userId.Value, cancellationToken);
                if (user != null)
                {
                    dtos.Add(new TeamMemberDto(
                        member.MemberId,
                        user.FullName,
                        user.Email,
                        member.JoinedAt,
                        member.IsActive));
                }
            }
        }

        return Result.Success(dtos);
    }
}
