using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;

namespace DevSync.Modules.Teams.Domain;

public class TeamMember : AggregateRoot
{
    public Guid OrganizationId { get; private set; }
    public Guid TeamId { get; private set; }
    public Guid MemberId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public Guid AddedBy { get; private set; }
    public bool IsActive { get; private set; } = true;

    private TeamMember()
    {
    }

    public static TeamMember Create(
        Guid teamId,
        Guid memberId,
        Guid organizationId,
        Guid addedBy)
    {
        var teamMember = new TeamMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            TeamId = teamId,
            MemberId = memberId,
            JoinedAt = DateTime.UtcNow,
            AddedBy = addedBy,
            IsActive = true
        };

        teamMember.RaiseDomainEvent(new MemberAddedToTeamIntegrationEvent(teamId, memberId, organizationId));
        return teamMember;
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        IsActive = false;
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;

        RaiseDomainEvent(new MemberRemovedFromTeamIntegrationEvent(TeamId, MemberId, OrganizationId));
    }
}
