using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.CreateTeam;

public record CreateTeamCommand(string Name, string? Description, string? TeamCode) : ICommand<Guid>;

public class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.TeamCode).MaximumLength(50);
    }
}

public class CreateTeamCommandHandler : ICommandHandler<CreateTeamCommand, Guid>
{
    private readonly TeamsDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;

    public CreateTeamCommandHandler(
        TeamsDbContext dbContext,
        ITenantProvider tenantProvider)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
    }

    public async Task<Result<Guid>> Handle(
        CreateTeamCommand request,
        CancellationToken cancellationToken)
    {
        var organizationId = _tenantProvider.TenantId;
        if (organizationId == Guid.Empty)
        {
            return Result.Failure<Guid>(new Error("Team.TenantRequired", "Tenant context is required."));
        }

        if (!string.IsNullOrWhiteSpace(request.TeamCode))
        {
            var normalizedCode = request.TeamCode.Trim();
            var isCodeTaken = await _dbContext.Teams
                .AnyAsync(t => t.OrganizationId == organizationId && t.TeamCode == normalizedCode, cancellationToken);

            if (isCodeTaken)
            {
                return Result.Failure<Guid>(new Error(
                    "Team.DuplicateTeamCode",
                    $"The team code '{request.TeamCode}' is already taken within this organization."));
            }
        }

        var team = Team.Create(request.Name, request.Description, request.TeamCode, organizationId);
        _dbContext.Teams.Add(team);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(team.Id);
    }
}
