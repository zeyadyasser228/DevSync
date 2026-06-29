using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record InviteAcceptedIntegrationEvent(Guid OrganizationId, Guid UserId) : DomainEvent;
