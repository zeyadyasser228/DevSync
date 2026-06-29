using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record TeamLeadChangedIntegrationEvent(
    Guid TeamId,
    Guid? OldLeadId,
    Guid? NewLeadId,
    Guid OrganizationId) : DomainEvent;
