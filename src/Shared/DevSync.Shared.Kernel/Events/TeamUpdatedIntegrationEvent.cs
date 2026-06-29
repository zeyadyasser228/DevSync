using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record TeamUpdatedIntegrationEvent(
    Guid TeamId,
    Guid OrganizationId,
    string Name,
    string? Description,
    string? TeamCode) : DomainEvent;
