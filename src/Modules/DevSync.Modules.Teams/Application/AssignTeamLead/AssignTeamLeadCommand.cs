using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.AssignTeamLead;

public record AssignTeamLeadCommand(Guid TeamId, Guid? MemberId) : ICommand;

public class AssignTeamLeadCommandValidator : AbstractValidator<AssignTeamLeadCommand>
{
    public AssignTeamLeadCommandValidator()
    {
        RuleFor(x => x.TeamId).NotEmpty();
    }
}

public class AssignTeamLeadCommandHandler : ICommandHandler<AssignTeamLeadCommand>
{
    private readonly TeamsDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;
    private readonly IMembershipQueryService _membershipQuery;
    private readonly IMemberProfileQueryService _memberProfileQuery;

    public AssignTeamLeadCommandHandler(
        TeamsDbContext dbContext,
        ITenantProvider tenantProvider,
        IMembershipQueryService membershipQuery,
        IMemberProfileQueryService memberProfileQuery)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
        _membershipQuery = membershipQuery;
        _memberProfileQuery = memberProfileQuery;
    }

    public async Task<Result> Handle(
        AssignTeamLeadCommand request,
        CancellationToken cancellationToken)
    {
        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team == null)
        {
            return Result.Failure(new Error("Team.NotFound", "Team not found."));
        }

        if (request.MemberId == null || request.MemberId == Guid.Empty)
        {
            team.AssignLead(null);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var memberId = request.MemberId.Value;
        var organizationId = _tenantProvider.TenantId;

        // 1. Verify they belong to the team
        var isTeamMember = await _dbContext.TeamMembers
            .AnyAsync(tm => tm.TeamId == request.TeamId && tm.MemberId == memberId, cancellationToken);

        if (!isTeamMember)
        {
            return Result.Failure(new Error(
                "Team.LeadMustBeTeamMember",
                "The assigned team lead must already be a member of this team."));
        }

        // 2. Verify they belong to the organization
        var userId = await _membershipQuery.GetUserIdForMembershipAsync(memberId, cancellationToken);
        if (!userId.HasValue)
        {
            return Result.Failure(new Error("Team.MemberNotFound", "Member not found."));
        }

        var isOrgMember = await _membershipQuery.IsMemberAsync(userId.Value, organizationId, cancellationToken);
        if (!isOrgMember)
        {
            return Result.Failure(new Error("Team.MemberNotInOrg", "The member does not belong to this organization."));
        }

        // 3. Verify they have Active status
        var isActive = await _memberProfileQuery.IsMemberActiveAsync(memberId, organizationId, cancellationToken);
        if (!isActive)
        {
            return Result.Failure(new Error("Team.MemberNotActive", "Inactive members cannot be assigned as a Team Lead."));
        }

        team.AssignLead(memberId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
