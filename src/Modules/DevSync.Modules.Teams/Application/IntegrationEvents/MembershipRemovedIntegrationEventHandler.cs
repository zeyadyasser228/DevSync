using MediatR;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Events;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.Application.IntegrationEvents;

public class MembershipRemovedIntegrationEventHandler : INotificationHandler<MembershipRemovedIntegrationEvent>
{
    private readonly TeamsDbContext _dbContext;

    public MembershipRemovedIntegrationEventHandler(TeamsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(
        MembershipRemovedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // 1. Deactivate team memberships
        var teamMemberships = await _dbContext.TeamMembers
            .Where(tm => tm.MemberId == notification.MembershipId && tm.OrganizationId == notification.OrganizationId)
            .ToListAsync(cancellationToken);

        foreach (var membership in teamMemberships)
        {
            membership.Deactivate();
        }

        // 2. Clear lead assignments
        var ledTeams = await _dbContext.Teams
            .Where(t => t.TeamLeadId == notification.MembershipId && t.OrganizationId == notification.OrganizationId)
            .ToListAsync(cancellationToken);

        foreach (var team in ledTeams)
        {
            team.AssignLead(null);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
