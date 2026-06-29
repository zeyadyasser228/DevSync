namespace DevSync.Modules.Identity.Domain;

public class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // Default System Roles Names
    public const string OwnerName = "Owner";
    public const string AdminName = "Admin";
    public const string TeamLeadName = "Team Lead";
    public const string DeveloperName = "Developer";
    public const string ViewerName = "Viewer";

    // Standard Seed GUIDs for Predefined Roles
    public static readonly Guid OwnerId = Guid.Parse("A5B6C7D8-E9F0-1A2B-3C4D-5E6F7A8B9C0D");
    public static readonly Guid AdminId = Guid.Parse("B5B6C7D8-E9F0-1A2B-3C4D-5E6F7A8B9C0D");
    public static readonly Guid TeamLeadId = Guid.Parse("C5B6C7D8-E9F0-1A2B-3C4D-5E6F7A8B9C0D");
    public static readonly Guid DeveloperId = Guid.Parse("D5B6C7D8-E9F0-1A2B-3C4D-5E6F7A8B9C0D");
    public static readonly Guid ViewerId = Guid.Parse("E5B6C7D8-E9F0-1A2B-3C4D-5E6F7A8B9C0D");

    private Role()
    {
    }

    public Role(Guid id, string name)
    {
        Id = id;
        Name = name;
    }
}
