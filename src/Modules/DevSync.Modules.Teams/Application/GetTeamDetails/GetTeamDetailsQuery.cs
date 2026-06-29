using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Teams.Application.GetTeams;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.GetTeamDetails;

public record GetTeamDetailsQuery(Guid TeamId) : IQuery<TeamDto>;

public class GetTeamDetailsQueryHandler : IQueryHandler<GetTeamDetailsQuery, TeamDto>
{
    private readonly TeamsDbContext _dbContext;
    private readonly IMembershipQueryService _membershipQuery;
    private readonly IUserQueryService _userQuery;

    public GetTeamDetailsQueryHandler(
        TeamsDbContext dbContext,
        IMembershipQueryService membershipQuery,
        IUserQueryService userQuery)
    {
        _dbContext = dbContext;
        _membershipQuery = membershipQuery;
        _userQuery = userQuery;
    }

    public async Task<Result<TeamDto>> Handle(
        GetTeamDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team == null)
        {
            return Result.Failure<TeamDto>(new Error("Team.NotFound", "Team not found."));
        }

        string? leadName = null;
        if (team.TeamLeadId.HasValue)
        {
            var userId = await _membershipQuery.GetUserIdForMembershipAsync(team.TeamLeadId.Value, cancellationToken);
            if (userId.HasValue)
            {
                var user = await _userQuery.GetUserByIdAsync(userId.Value, cancellationToken);
                leadName = user?.FullName;
            }
        }

        var dto = new TeamDto(
            team.Id,
            team.Name,
            team.Description,
            team.TeamCode,
            team.TeamLeadId,
            leadName,
            team.IsActive);

        return Result.Success(dto);
    }
}
