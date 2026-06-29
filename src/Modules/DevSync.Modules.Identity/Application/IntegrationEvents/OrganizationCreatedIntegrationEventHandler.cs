using MediatR;
using DevSync.Shared.Kernel.Events;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.IntegrationEvents;

public class OrganizationCreatedIntegrationEventHandler : INotificationHandler<OrganizationCreatedIntegrationEvent>
{
    private readonly IdentityDbContext _dbContext;

    public OrganizationCreatedIntegrationEventHandler(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(
        OrganizationCreatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // 1. Create organization membership for the user
        var membership = Membership.Create(notification.CreatorUserId, notification.OrganizationId);
        _dbContext.Memberships.Add(membership);

        // 2. Assign Owner role to this membership
        var membershipRole = new MembershipRole(membership.Id, Role.OwnerId);
        _dbContext.MembershipRoles.Add(membershipRole);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
