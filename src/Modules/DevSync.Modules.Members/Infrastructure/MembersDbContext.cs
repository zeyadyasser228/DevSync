using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Infrastructure.Database;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Members.Domain;

namespace DevSync.Modules.Members.Infrastructure;

public class MembersDbContext : BaseDbContext
{
    public MembersDbContext(
        DbContextOptions<MembersDbContext> options,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider)
        : base(options, tenantProvider, currentUserProvider)
    {
    }

    public DbSet<Member> Members => Set<Member>();
    public DbSet<MemberSkill> MemberSkills => Set<MemberSkill>();
    public DbSet<MemberActivityLog> MemberActivityLogs => Set<MemberActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Member Configuration
        modelBuilder.Entity<Member>(builder =>
        {
            builder.ToTable("Members", "mbr");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.JobTitle).HasMaxLength(150).IsRequired();
            builder.Property(x => x.EmployeeNumber).HasMaxLength(50);
            builder.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            builder.Property(x => x.SeniorityLevel).HasConversion<string>().HasMaxLength(50);
            builder.Property(x => x.EmploymentType).HasConversion<string>().HasMaxLength(50);
            builder.Property(x => x.WorkStatus).HasConversion<string>().HasMaxLength(50);

            // 1-to-many relationship with Skills mapping to backing field
            builder.HasMany(x => x.Skills)
                .WithOne()
                .HasForeignKey(x => x.MemberId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            var navigation = builder.Metadata.FindNavigation(nameof(Member.Skills));
            navigation?.SetPropertyAccessMode(PropertyAccessMode.Field);
        });

        // 2. MemberSkill Configuration
        modelBuilder.Entity<MemberSkill>(builder =>
        {
            builder.ToTable("MemberSkills", "mbr");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.SkillName).HasMaxLength(100).IsRequired();
            builder.Property(x => x.SkillLevel).HasMaxLength(50).IsRequired();
        });

        // 3. MemberActivityLog Configuration
        modelBuilder.Entity<MemberActivityLog>(builder =>
        {
            builder.ToTable("MemberActivityLogs", "mbr");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ActivityType).HasMaxLength(100).IsRequired();
        });
    }
}
