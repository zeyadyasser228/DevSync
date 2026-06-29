using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record OrganizationCreatedIntegrationEvent(Guid OrganizationId, Guid CreatorUserId) : DomainEvent;
