namespace DevSync.Modules.Identity.Domain;

public class MembershipRole
{
    public Guid MembershipId { get; private set; }
    public Guid RoleId { get; private set; }

    private MembershipRole()
    {
    }

    public MembershipRole(Guid membershipId, Guid roleId)
    {
        MembershipId = membershipId;
        RoleId = roleId;
    }
}
