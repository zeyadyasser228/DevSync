using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;

namespace DevSync.Modules.Teams.Domain;

public class Team : AggregateRoot
{
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? TeamCode { get; private set; }
    public Guid? TeamLeadId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Team()
    {
    }

    public static Team Create(string name, string? description, string? teamCode, Guid organizationId)
    {
        var team = new Team
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = name.Trim(),
            Description = description?.Trim(),
            TeamCode = string.IsNullOrWhiteSpace(teamCode) ? null : teamCode.Trim(),
            IsActive = true
        };

        team.RaiseDomainEvent(new TeamCreatedIntegrationEvent(team.Id, organizationId, team.Name, null));
        return team;
    }

    public void Update(string name, string? description, string? teamCode)
    {
        Name = name.Trim();
        Description = description?.Trim();
        TeamCode = string.IsNullOrWhiteSpace(teamCode) ? null : teamCode.Trim();

        RaiseDomainEvent(new TeamUpdatedIntegrationEvent(Id, OrganizationId, Name, Description, TeamCode));
    }

    public void AssignLead(Guid? leadId)
    {
        if (TeamLeadId == leadId) return;

        var oldLeadId = TeamLeadId;
        TeamLeadId = leadId;

        RaiseDomainEvent(new TeamLeadChangedIntegrationEvent(Id, oldLeadId, TeamLeadId, OrganizationId));
    }

    public void Deactivate()
    {
        IsActive = false;
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;

        RaiseDomainEvent(new TeamDeletedIntegrationEvent(Id, OrganizationId));
    }
}
