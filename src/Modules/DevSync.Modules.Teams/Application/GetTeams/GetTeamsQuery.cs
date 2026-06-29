using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.GetTeams;

public record TeamDto(
    Guid Id,
    string Name,
    string? Description,
    string? TeamCode,
    Guid? TeamLeadId,
    string? TeamLeadName,
    bool IsActive);

public record GetTeamsQuery : IQuery<List<TeamDto>>;

public class GetTeamsQueryHandler : IQueryHandler<GetTeamsQuery, List<TeamDto>>
{
    private readonly TeamsDbContext _dbContext;
    private readonly IMembershipQueryService _membershipQuery;
    private readonly IUserQueryService _userQuery;

    public GetTeamsQueryHandler(
        TeamsDbContext dbContext,
        IMembershipQueryService membershipQuery,
        IUserQueryService userQuery)
    {
        _dbContext = dbContext;
        _membershipQuery = membershipQuery;
        _userQuery = userQuery;
    }

    public async Task<Result<List<TeamDto>>> Handle(
        GetTeamsQuery request,
        CancellationToken cancellationToken)
    {
        var teams = await _dbContext.Teams
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        var dtos = new List<TeamDto>();

        foreach (var team in teams)
        {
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

            dtos.Add(new TeamDto(
                team.Id,
                team.Name,
                team.Description,
                team.TeamCode,
                team.TeamLeadId,
                leadName,
                team.IsActive));
        }

        return Result.Success(dtos);
    }
}
