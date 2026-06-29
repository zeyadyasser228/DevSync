using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;

namespace DevSync.Modules.Identity.Domain;

public class Membership : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid OrganizationId { get; private set; }

    private Membership()
    {
    }

    public static Membership Create(Guid userId, Guid organizationId)
    {
        var membership = new Membership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OrganizationId = organizationId
        };

        membership.RaiseDomainEvent(new MembershipCreatedIntegrationEvent(membership.Id, userId, organizationId));
        return membership;
    }

    public void Remove()
    {
        RaiseDomainEvent(new MembershipRemovedIntegrationEvent(Id, UserId, OrganizationId));
    }
}
