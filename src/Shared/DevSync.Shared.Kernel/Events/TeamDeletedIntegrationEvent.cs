using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record TeamDeletedIntegrationEvent(
    Guid TeamId,
    Guid OrganizationId) : DomainEvent;
