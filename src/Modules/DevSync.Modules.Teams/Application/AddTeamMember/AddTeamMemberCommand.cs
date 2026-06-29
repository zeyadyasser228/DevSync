using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.AddTeamMember;

public record AddTeamMemberCommand(Guid TeamId, Guid MemberId) : ICommand;

public class AddTeamMemberCommandValidator : AbstractValidator<AddTeamMemberCommand>
{
    public AddTeamMemberCommandValidator()
    {
        RuleFor(x => x.TeamId).NotEmpty();
        RuleFor(x => x.MemberId).NotEmpty();
    }
}

public class AddTeamMemberCommandHandler : ICommandHandler<AddTeamMemberCommand>
{
    private readonly TeamsDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;
    private readonly ICurrentUserProvider _currentUserProvider;
    private readonly IMembershipQueryService _membershipQuery;
    private readonly IMemberProfileQueryService _memberProfileQuery;

    public AddTeamMemberCommandHandler(
        TeamsDbContext dbContext,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider,
        IMembershipQueryService membershipQuery,
        IMemberProfileQueryService memberProfileQuery)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
        _currentUserProvider = currentUserProvider;
        _membershipQuery = membershipQuery;
        _memberProfileQuery = memberProfileQuery;
    }

    public async Task<Result> Handle(
        AddTeamMemberCommand request,
        CancellationToken cancellationToken)
    {
        var organizationId = _tenantProvider.TenantId;
        if (organizationId == Guid.Empty)
        {
            return Result.Failure(new Error("Team.TenantRequired", "Tenant context is required."));
        }

        var team = await _dbContext.Teams
            .FirstOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);

        if (team == null)
        {
            return Result.Failure(new Error("Team.NotFound", "Team not found."));
        }

        var userId = await _membershipQuery.GetUserIdForMembershipAsync(request.MemberId, cancellationToken);
        if (!userId.HasValue)
        {
            return Result.Failure(new Error("Team.MemberNotFound", "Member not found."));
        }

        var isOrgMember = await _membershipQuery.IsMemberAsync(userId.Value, organizationId, cancellationToken);
        if (!isOrgMember)
        {
            return Result.Failure(new Error("Team.MemberNotInOrg", "The member does not belong to this organization."));
        }

        var isActive = await _memberProfileQuery.IsMemberActiveAsync(request.MemberId, organizationId, cancellationToken);
        if (!isActive)
        {
            return Result.Failure(new Error("Team.MemberNotActive", "Inactive members cannot be added to a team."));
        }

        var duplicateExists = await _dbContext.TeamMembers
            .AnyAsync(tm => tm.TeamId == request.TeamId && tm.MemberId == request.MemberId, cancellationToken);

        if (duplicateExists)
        {
            return Result.Failure(new Error("Team.DuplicateMembership", "The member is already a part of this team."));
        }

        var currentUserId = _currentUserProvider.UserId ?? Guid.Empty;
        var teamMember = TeamMember.Create(request.TeamId, request.MemberId, organizationId, currentUserId);
        _dbContext.TeamMembers.Add(teamMember);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
