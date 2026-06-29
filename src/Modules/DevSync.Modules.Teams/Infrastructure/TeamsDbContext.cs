using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Infrastructure.Database;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Teams.Domain;

namespace DevSync.Modules.Teams.Infrastructure;

public class TeamsDbContext : BaseDbContext
{
    public TeamsDbContext(
        DbContextOptions<TeamsDbContext> options,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider)
        : base(options, tenantProvider, currentUserProvider)
    {
    }

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Team Configuration
        modelBuilder.Entity<Team>(builder =>
        {
            builder.ToTable("Teams", "team");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(256).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(1000);
            builder.Property(x => x.TeamCode).HasMaxLength(50);

            // Unique index on TeamCode within the organization
            builder.HasIndex(x => new { x.OrganizationId, x.TeamCode })
                .IsUnique()
                .HasFilter("[TeamCode] IS NOT NULL");
        });

        // 2. TeamMember Configuration
        modelBuilder.Entity<TeamMember>(builder =>
        {
            builder.ToTable("TeamMembers", "team");
            builder.HasKey(x => x.Id);

            // Unique constraint preventing duplicate memberships in a team
            builder.HasIndex(x => new { x.TeamId, x.MemberId })
                .IsUnique();

            builder.HasOne<Team>()
                .WithMany()
                .HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
