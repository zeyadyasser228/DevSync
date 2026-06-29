using MediatR;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Events;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.IntegrationEvents;

public class InviteAcceptedIntegrationEventHandler : INotificationHandler<InviteAcceptedIntegrationEvent>
{
    private readonly IdentityDbContext _dbContext;

    public InviteAcceptedIntegrationEventHandler(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(
        InviteAcceptedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // 1. Check if membership already exists to prevent duplicate memberships
        var exists = await _dbContext.Memberships
            .AnyAsync(m => m.UserId == notification.UserId &&
                           m.OrganizationId == notification.OrganizationId, cancellationToken);

        if (exists)
        {
            return;
        }

        // 2. Create membership
        var membership = Membership.Create(notification.UserId, notification.OrganizationId);
        _dbContext.Memberships.Add(membership);

        // 3. Assign Developer role
        var membershipRole = new MembershipRole(membership.Id, Role.DeveloperId);
        _dbContext.MembershipRoles.Add(membershipRole);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
