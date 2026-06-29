namespace DevSync.Modules.Organizations.Domain;

public class SubscriptionPlan
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int MaxMembers { get; private set; }
    public int MaxProjects { get; private set; }
    public int MaxGitHubRepos { get; private set; }
    public bool AiFeaturesEnabled { get; private set; }
    public int StorageLimitGb { get; private set; }

    // Predefined IDs for Seeding
    public static readonly Guid FreePlanId = Guid.Parse("F1E2D3C4-B5A6-9788-7766-554433221100");
    public static readonly Guid ProPlanId = Guid.Parse("F1E2D3C4-B5A6-9788-7766-554433221101");
    public static readonly Guid EnterprisePlanId = Guid.Parse("F1E2D3C4-B5A6-9788-7766-554433221102");

    private SubscriptionPlan()
    {
    }

    public SubscriptionPlan(
        Guid id,
        string name,
        int maxMembers,
        int maxProjects,
        int maxGitHubRepos,
        bool aiFeaturesEnabled,
        int storageLimitGb)
    {
        Id = id;
        Name = name;
        MaxMembers = maxMembers;
        MaxProjects = maxProjects;
        MaxGitHubRepos = maxGitHubRepos;
        AiFeaturesEnabled = aiFeaturesEnabled;
        StorageLimitGb = storageLimitGb;
    }
}
