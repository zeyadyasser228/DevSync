using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record MembershipRemovedIntegrationEvent(Guid MembershipId, Guid UserId, Guid OrganizationId) : DomainEvent;
