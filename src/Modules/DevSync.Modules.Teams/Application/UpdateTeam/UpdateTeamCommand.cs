using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.UpdateTeam;

public record UpdateTeamCommand(
    Guid TeamId,
    string Name,
    string? Description,
    string? TeamCode) : ICommand;

public class UpdateTeamCommandValidator : AbstractValidator<UpdateTeamCommand>
{
    public UpdateTeamCommandValidator()
    {
        RuleFor(x => x.TeamId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.TeamCode).MaximumLength(50);
    }
}

public class UpdateTeamCommandHandler : ICommandHandler<UpdateTeamCommand>
{
    private readonly TeamsDbContext _dbContext;

    public UpdateTeamCommandHandler(TeamsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> Handle(
        UpdateTeamCommand request,
        CancellationToken cancellationToken)
    {
        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team == null)
        {
            return Result.Failure(new Error("Team.NotFound", "Team not found."));
        }

        if (!string.IsNullOrWhiteSpace(request.TeamCode))
        {
            var normalizedCode = request.TeamCode.Trim();
            if (team.TeamCode != normalizedCode)
            {
                var isCodeTaken = await _dbContext.Teams
                    .AnyAsync(t => t.OrganizationId == team.OrganizationId && t.TeamCode == normalizedCode, cancellationToken);

                if (isCodeTaken)
                {
                    return Result.Failure(new Error(
                        "Team.DuplicateTeamCode",
                        $"The team code '{request.TeamCode}' is already taken within this organization."));
                }
            }
        }

        team.Update(request.Name, request.Description, request.TeamCode);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
