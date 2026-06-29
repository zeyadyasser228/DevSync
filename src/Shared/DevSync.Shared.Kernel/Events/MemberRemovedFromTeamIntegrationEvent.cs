using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record MemberRemovedFromTeamIntegrationEvent(
    Guid TeamId,
    Guid MemberId,
    Guid OrganizationId) : DomainEvent;
