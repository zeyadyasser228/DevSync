using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Infrastructure.Database;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Identity.Domain;

namespace DevSync.Modules.Identity.Infrastructure;

public class IdentityDbContext : BaseDbContext
{
    public IdentityDbContext(
        DbContextOptions<IdentityDbContext> options,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider)
        : base(options, tenantProvider, currentUserProvider)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<MembershipRole> MembershipRoles => Set<MembershipRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. User Configuration
        modelBuilder.Entity<User>(builder =>
        {
            builder.ToTable("Users", "identity");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.HasIndex(x => x.Email).IsUnique();
            builder.Property(x => x.FullName).HasMaxLength(256).IsRequired();
            builder.Property(x => x.GitHubId).HasMaxLength(100);
            builder.Property(x => x.GitHubUsername).HasMaxLength(100);
        });

        // 2. Role Configuration
        modelBuilder.Entity<Role>(builder =>
        {
            builder.ToTable("Roles", "identity");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });

        // 3. Permission Configuration
        modelBuilder.Entity<Permission>(builder =>
        {
            builder.ToTable("Permissions", "identity");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });

        // 4. Membership Configuration
        modelBuilder.Entity<Membership>(builder =>
        {
            builder.ToTable("Memberships", "identity");
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.UserId, x.OrganizationId }).IsUnique();
        });

        // 5. MembershipRole Configuration (Composite Key)
        modelBuilder.Entity<MembershipRole>(builder =>
        {
            builder.ToTable("MembershipRoles", "identity");
            builder.HasKey(x => new { x.MembershipId, x.RoleId });

            builder.HasOne<Membership>()
                .WithMany()
                .HasForeignKey(x => x.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Role>()
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 6. RolePermission Configuration (Composite Key)
        modelBuilder.Entity<RolePermission>(builder =>
        {
            builder.ToTable("RolePermissions", "identity");
            builder.HasKey(x => new { x.RoleId, x.PermissionId });

            builder.HasOne<Role>()
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Permission>()
                .WithMany()
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 7. RefreshToken Configuration
        modelBuilder.Entity<RefreshToken>(builder =>
        {
            builder.ToTable("RefreshTokens", "identity");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.TokenHash).HasMaxLength(256).IsRequired();
            builder.HasIndex(x => x.TokenHash).IsUnique();

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed Data
        SeedRolesAndPermissions(modelBuilder);
    }

    private void SeedRolesAndPermissions(ModelBuilder modelBuilder)
    {
        // Seed default roles
        var roles = new List<Role>
        {
            new(Role.OwnerId, Role.OwnerName),
            new(Role.AdminId, Role.AdminName),
            new(Role.TeamLeadId, Role.TeamLeadName),
            new(Role.DeveloperId, Role.DeveloperName),
            new(Role.ViewerId, Role.ViewerName)
        };
        modelBuilder.Entity<Role>().HasData(roles);

        // Seed permissions from strong catalog
        var permissions = Permission.Catalog.Select(p => new Permission(p.Value, p.Key)).ToList();
        modelBuilder.Entity<Permission>().HasData(permissions);

        // Map Permissions to Roles
        var rolePermissions = new List<RolePermission>();

        // 1. Owner role has all permissions
        foreach (var permission in Permission.Catalog)
        {
            rolePermissions.Add(new RolePermission(Role.OwnerId, permission.Value));
        }

        // 2. Admin role has all permissions except Organization.Manage
        foreach (var permission in Permission.Catalog.Where(p => p.Key != Permission.Constants.OrganizationManage))
        {
            rolePermissions.Add(new RolePermission(Role.AdminId, permission.Value));
        }

        // 3. Team Lead has Team.Manage, Team.View, Team.Update, Team.ManageMembers, Team.AssignLead, Project.Update, Repository.Sync, Task.Assign, Sprint.Manage, Analytics.View
        var teamLeadPerms = new[]
        {
            Permission.Constants.TeamManage,
            Permission.Constants.TeamView,
            Permission.Constants.TeamUpdate,
            Permission.Constants.TeamManageMembers,
            Permission.Constants.TeamAssignLead,
            Permission.Constants.ProjectUpdate,
            Permission.Constants.RepositorySync,
            Permission.Constants.TaskAssign,
            Permission.Constants.SprintManage,
            Permission.Constants.AnalyticsView
        };
        foreach (var name in teamLeadPerms)
        {
            rolePermissions.Add(new RolePermission(Role.TeamLeadId, Permission.Catalog[name]));
        }

        // 4. Developer has Team.View, Task.Assign, Sprint.Manage, Analytics.View
        var devPerms = new[]
        {
            Permission.Constants.TeamView,
            Permission.Constants.TaskAssign,
            Permission.Constants.SprintManage,
            Permission.Constants.AnalyticsView
        };
        foreach (var name in devPerms)
        {
            rolePermissions.Add(new RolePermission(Role.DeveloperId, Permission.Catalog[name]));
        }

        // 5. Viewer has Team.View, Analytics.View
        rolePermissions.Add(new RolePermission(Role.ViewerId, Permission.Catalog[Permission.Constants.TeamView]));
        rolePermissions.Add(new RolePermission(Role.ViewerId, Permission.Catalog[Permission.Constants.AnalyticsView]));

        modelBuilder.Entity<RolePermission>().HasData(rolePermissions);
    }
}
