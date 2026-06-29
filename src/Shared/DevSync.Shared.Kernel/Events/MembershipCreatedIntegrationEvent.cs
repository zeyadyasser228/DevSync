using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record MembershipCreatedIntegrationEvent(Guid MembershipId, Guid UserId, Guid OrganizationId) : DomainEvent;
