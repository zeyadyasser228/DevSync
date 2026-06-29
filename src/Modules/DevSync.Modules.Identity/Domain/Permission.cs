namespace DevSync.Modules.Identity.Domain;

public class Permission
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // Strongly-typed catalog constant strings
    public static class Constants
    {
        public const string OrganizationManage = "Organization.Manage";
        public const string MemberInvite = "Member.Invite";
        public const string TeamManage = "Team.Manage";
        public const string TeamCreate = "Team.Create";
        public const string TeamView = "Team.View";
        public const string TeamUpdate = "Team.Update";
        public const string TeamDelete = "Team.Delete";
        public const string TeamManageMembers = "Team.ManageMembers";
        public const string TeamAssignLead = "Team.AssignLead";
        public const string ProjectCreate = "Project.Create";
        public const string ProjectUpdate = "Project.Update";
        public const string RepositoryConnect = "Repository.Connect";
        public const string RepositorySync = "Repository.Sync";
        public const string TaskAssign = "Task.Assign";
        public const string SprintManage = "Sprint.Manage";
        public const string AnalyticsView = "Analytics.View";
    }

    // Static catalog mapping names to fixed GUIDs for consistent seed migration
    public static readonly Dictionary<string, Guid> Catalog = new()
    {
        { Constants.OrganizationManage, Guid.Parse("11111111-1111-1111-1111-111111111111") },
        { Constants.MemberInvite, Guid.Parse("22222222-2222-2222-2222-222222222222") },
        { Constants.TeamManage, Guid.Parse("33333333-3333-3333-3333-333333333333") },
        { Constants.TeamCreate, Guid.Parse("33333333-3333-3333-3333-333333333001") },
        { Constants.TeamView, Guid.Parse("33333333-3333-3333-3333-333333333002") },
        { Constants.TeamUpdate, Guid.Parse("33333333-3333-3333-3333-333333333003") },
        { Constants.TeamDelete, Guid.Parse("33333333-3333-3333-3333-333333333004") },
        { Constants.TeamManageMembers, Guid.Parse("33333333-3333-3333-3333-333333333005") },
        { Constants.TeamAssignLead, Guid.Parse("33333333-3333-3333-3333-333333333006") },
        { Constants.ProjectCreate, Guid.Parse("44444444-4444-4444-4444-444444444444") },
        { Constants.ProjectUpdate, Guid.Parse("55555555-5555-5555-5555-555555555555") },
        { Constants.RepositoryConnect, Guid.Parse("66666666-6666-6666-6666-666666666666") },
        { Constants.RepositorySync, Guid.Parse("77777777-7777-7777-7777-777777777777") },
        { Constants.TaskAssign, Guid.Parse("88888888-8888-8888-8888-888888888888") },
        { Constants.SprintManage, Guid.Parse("99999999-9999-9999-9999-999999999999") },
        { Constants.AnalyticsView, Guid.Parse("00000000-0000-0000-0000-000000000010") }
    };

    private Permission()
    {
    }

    public Permission(Guid id, string name)
    {
        Id = id;
        Name = name;
    }
}
