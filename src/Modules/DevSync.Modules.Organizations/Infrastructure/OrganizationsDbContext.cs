using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Infrastructure.Database;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Organizations.Domain;

namespace DevSync.Modules.Organizations.Infrastructure;

public class OrganizationsDbContext : BaseDbContext
{
    public OrganizationsDbContext(
        DbContextOptions<OrganizationsDbContext> options,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider)
        : base(options, tenantProvider, currentUserProvider)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<OrganizationSettings> OrganizationSettings => Set<OrganizationSettings>();
    public DbSet<Invite> Invites => Set<Invite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Organization Configuration
        modelBuilder.Entity<Organization>(builder =>
        {
            builder.ToTable("Organizations", "org");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(256).IsRequired();
            builder.Property(x => x.SubscriptionStatus).HasMaxLength(50).IsRequired();

            builder.HasOne<SubscriptionPlan>()
                .WithMany()
                .HasForeignKey(x => x.SubscriptionPlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 2. SubscriptionPlan Configuration
        modelBuilder.Entity<SubscriptionPlan>(builder =>
        {
            builder.ToTable("SubscriptionPlans", "org");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
        });

        // 3. OrganizationSettings Configuration
        modelBuilder.Entity<OrganizationSettings>(builder =>
        {
            builder.ToTable("OrganizationSettings", "org");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            builder.Property(x => x.DefaultLanguage).HasMaxLength(10).IsRequired();
            builder.Property(x => x.Theme).HasMaxLength(20).IsRequired();
            builder.Property(x => x.DateFormat).HasMaxLength(30).IsRequired();
            builder.Property(x => x.WorkingDays).HasMaxLength(200).IsRequired();
            builder.Property(x => x.WorkingHours).HasMaxLength(50).IsRequired();

            builder.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // 4. Invite Configuration
        modelBuilder.Entity<Invite>(builder =>
        {
            builder.ToTable("Invites", "org");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.Property(x => x.TokenHash).HasMaxLength(256).IsRequired();
            builder.HasIndex(x => x.TokenHash).IsUnique();
            builder.Property(x => x.Status).HasMaxLength(50).IsRequired();

            builder.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed Subscription Plans
        SeedSubscriptionPlans(modelBuilder);
    }

    private void SeedSubscriptionPlans(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SubscriptionPlan>().HasData(
            new SubscriptionPlan(
                SubscriptionPlan.FreePlanId,
                "Free",
                maxMembers: 5,
                maxProjects: 3,
                maxGitHubRepos: 1,
                aiFeaturesEnabled: false,
                storageLimitGb: 5
            ),
            new SubscriptionPlan(
                SubscriptionPlan.ProPlanId,
                "Pro",
                maxMembers: 50,
                maxProjects: 20,
                maxGitHubRepos: 5,
                aiFeaturesEnabled: true,
                storageLimitGb: 100
            ),
            new SubscriptionPlan(
                SubscriptionPlan.EnterprisePlanId,
                "Enterprise",
                maxMembers: 9999,
                maxProjects: 9999,
                maxGitHubRepos: 9999,
                aiFeaturesEnabled: true,
                storageLimitGb: 1000
            )
        );
    }
}
