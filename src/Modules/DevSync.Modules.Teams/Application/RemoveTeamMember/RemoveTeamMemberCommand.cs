using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.RemoveTeamMember;

public record RemoveTeamMemberCommand(Guid TeamId, Guid MemberId) : ICommand;

public class RemoveTeamMemberCommandHandler : ICommandHandler<RemoveTeamMemberCommand>
{
    private readonly TeamsDbContext _dbContext;

    public RemoveTeamMemberCommandHandler(TeamsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        RemoveTeamMemberCommand request,
        CancellationToken cancellationToken)
    {
        var membership = await _dbContext.TeamMembers
            .FirstOrDefaultAsync(tm => tm.TeamId == request.TeamId && tm.MemberId == request.MemberId, cancellationToken);

        if (membership == null)
        {
            return Result.Failure(new Error("Team.MembershipNotFound", "The member is not part of this team."));
        }

        membership.Deactivate();

        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team != null && team.TeamLeadId == request.MemberId)
        {
            team.AssignLead(null);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
