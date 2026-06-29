using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Organizations.Domain;

public class Invite : AggregateRoot
{
    public Guid OrganizationId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public Guid InvitedBy { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string Status { get; private set; } = "Pending";

    // Invitation Status Constants
    public const string StatusPending = "Pending";
    public const string StatusAccepted = "Accepted";
    public const string StatusExpired = "Expired";
    public const string StatusRevoked = "Revoked";

    private Invite()
    {
    }

    public static Invite Create(
        Guid organizationId,
        string email,
        string tokenHash,
        Guid invitedBy,
        DateTime expiresAt)
    {
        return new Invite
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Email = email.Trim().ToLowerInvariant(),
            TokenHash = tokenHash,
            InvitedBy = invitedBy,
            ExpiresAt = expiresAt,
            Status = StatusPending
        };
    }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

    public bool IsValid => Status == StatusPending && !IsExpired;

    public Result Accept(string email, Guid userId)
    {
        if (Status != StatusPending)
        {
            return Result.Failure(new Error("Invite.InvalidState", $"The invitation cannot be accepted because it is '{Status}'."));
        }

        if (IsExpired)
        {
            Status = StatusExpired;
            return Result.Failure(new Error("Invite.Expired", "The invitation has expired."));
        }

        if (Email != email.Trim().ToLowerInvariant())
        {
            return Result.Failure(new Error("Invite.EmailMismatch", "The invitation belongs to a different email address."));
        }

        Status = StatusAccepted;

        // Raise the integration event internally
        RaiseDomainEvent(new DevSync.Shared.Kernel.Events.InviteAcceptedIntegrationEvent(OrganizationId, userId));

        return Result.Success();
    }

    public void Revoke()
    {
        Status = StatusRevoked;
    }
}
