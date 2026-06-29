using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Identity.Domain;

public class User : AggregateRoot
{
    public string Email { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? GitHubId { get; private set; }
    public string? GitHubUsername { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockoutEndUtc { get; private set; }

    private User()
    {
    }

    public static User Create(string email, string? passwordHash, string fullName, string? gitHubId = null, string? gitHubUsername = null)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            GitHubId = gitHubId,
            GitHubUsername = gitHubUsername,
            FailedLoginAttempts = 0
        };
    }

    public void UpdateProfile(string fullName)
    {
        FullName = fullName.Trim();
    }

    public void UpdatePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        FailedLoginAttempts = 0;
        LockoutEndUtc = null;
    }

    public void LinkGitHub(string gitHubId, string gitHubUsername)
    {
        GitHubId = gitHubId;
        GitHubUsername = gitHubUsername;
    }

    public void IncrementFailedLogin()
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= 5)
        {
            LockoutEndUtc = DateTime.UtcNow.AddMinutes(15);
        }
    }

    public void ResetFailedLogin()
    {
        FailedLoginAttempts = 0;
        LockoutEndUtc = null;
    }

    public bool IsLockedOut()
    {
        if (LockoutEndUtc == null) return false;
        if (LockoutEndUtc > DateTime.UtcNow) return true;
        
        // Lockout expired
        ResetFailedLogin();
        return false;
    }
}
