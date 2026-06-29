using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Events;

public record MemberAddedToTeamIntegrationEvent(
    Guid TeamId,
    Guid MemberId,
    Guid OrganizationId) : DomainEvent;
