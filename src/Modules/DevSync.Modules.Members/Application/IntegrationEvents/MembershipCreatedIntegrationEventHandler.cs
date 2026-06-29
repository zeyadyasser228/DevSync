using MediatR;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Events;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.Application.IntegrationEvents;

public class MembershipCreatedIntegrationEventHandler : INotificationHandler<MembershipCreatedIntegrationEvent>
{
    private readonly MembersDbContext _dbContext;

    public MembershipCreatedIntegrationEventHandler(MembersDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(
        MembershipCreatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Members.AnyAsync(m => m.Id == notification.MembershipId, cancellationToken);
        if (exists)
        {
            return;
        }

        // Initialize default profile using MembershipId as Member PK
        var member = Member.CreateDefault(notification.MembershipId, notification.UserId, notification.OrganizationId);
        _dbContext.Members.Add(member);

        // Log join activity
        var log = MemberActivityLog.Create(
            notification.OrganizationId,
            notification.MembershipId,
            "JoinedOrganization",
            notification.UserId,
            "{\"Details\":\"Member profile auto-initialized via membership join.\"}");

        _dbContext.MemberActivityLogs.Add(log);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
