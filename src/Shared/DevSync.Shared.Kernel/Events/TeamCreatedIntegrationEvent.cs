using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record TeamCreatedIntegrationEvent(
    Guid TeamId,
    Guid OrganizationId,
    string Name,
    Guid? TeamLeadId) : DomainEvent;
