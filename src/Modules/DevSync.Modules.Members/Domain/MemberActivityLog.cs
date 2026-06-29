using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Members.Domain;

public class MemberActivityLog : Entity
{
    public Guid OrganizationId { get; private set; }
    public Guid MemberId { get; private set; }
    public string ActivityType { get; private set; } = string.Empty;
    public Guid PerformedBy { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string? Metadata { get; private set; } // JSON formatted metadata details

    private MemberActivityLog()
    {
    }

    public static MemberActivityLog Create(
        Guid organizationId,
        Guid memberId,
        string activityType,
        Guid performedBy,
        string? metadata = null)
    {
        return new MemberActivityLog
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            MemberId = memberId,
            ActivityType = activityType,
            PerformedBy = performedBy,
            OccurredAt = DateTime.UtcNow,
            Metadata = metadata
        };
    }
}
