using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Organizations.Domain;

public class Organization : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public Guid SubscriptionPlanId { get; private set; }
    public string SubscriptionStatus { get; private set; } = string.Empty;

    private Organization()
    {
    }

    public static Organization Create(string name, Guid subscriptionPlanId)
    {
        return new Organization
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            SubscriptionPlanId = subscriptionPlanId,
            SubscriptionStatus = "Active"
        };
    }

    public void UpdateProfile(string name)
    {
        Name = name.Trim();
    }

    public void UpdateSubscription(Guid planId, string status)
    {
        SubscriptionPlanId = planId;
        SubscriptionStatus = status;
    }

    public void RaiseCreatedEvent(Guid creatorUserId)
    {
        RaiseDomainEvent(new DevSync.Shared.Kernel.Events.OrganizationCreatedIntegrationEvent(Id, creatorUserId));
    }

    public void Deactivate()
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        SubscriptionStatus = "Inactive";
    }
}
