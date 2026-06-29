using MediatR;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Events;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.IntegrationEvents;

public class MembershipRemovedIntegrationEventHandler : INotificationHandler<MembershipRemovedIntegrationEvent>
{
    private readonly MembersDbContext _dbContext;

    public MembershipRemovedIntegrationEventHandler(MembersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(
        MembershipRemovedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var member = await _dbContext.Members
            .FirstOrDefaultAsync(m => m.Id == notification.MembershipId, cancellationToken);

        if (member != null)
        {
            // Soft-deletes and marks as Inactive
            member.Deactivate();

            // Log removal activity
            var log = MemberActivityLog.Create(
                notification.OrganizationId,
                notification.MembershipId,
                "LeftOrganization",
                Guid.Empty, // System event
                "{\"Details\":\"Member profile deactivated due to membership removal.\"}");

            _dbContext.MemberActivityLogs.Add(log);

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
