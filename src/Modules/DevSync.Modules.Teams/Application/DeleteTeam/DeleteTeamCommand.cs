using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.DeleteTeam;

public record DeleteTeamCommand(Guid TeamId) : ICommand;

public class DeleteTeamCommandHandler : ICommandHandler<DeleteTeamCommand>
{
    private readonly TeamsDbContext _dbContext;

    public DeleteTeamCommandHandler(TeamsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        DeleteTeamCommand request,
        CancellationToken cancellationToken)
    {
        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team == null)
        {
            return Result.Failure(new Error("Team.NotFound", "Team not found."));
        }

        team.Deactivate();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
