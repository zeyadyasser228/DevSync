using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Members.Application.IntegrationEvents;
using DevSync.Modules.Members.Application.UpdateMemberProfile;
using DevSync.Modules.Members.Application.UpdateMemberStatus;
using DevSync.Modules.Members.Application.UpdateMemberSkills;
using DevSync.Modules.Members.Domain;
using DevSync.Modules.Members.Domain.Enums;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members.UnitTests.Application;

public class MembersTests
{
    private (MembersDbContext, Mock<ICurrentUserProvider>) CreateDbContextAndMocks()
    {
        var options = new DbContextOptionsBuilder<MembersDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var mockTenant = new Mock<ITenantProvider>();
        var mockCurrentUser = new Mock<ICurrentUserProvider>();
        var context = new MembersDbContext(options, mockTenant.Object, mockCurrentUser.Object);
        context.Database.EnsureCreated();
        return (context, mockCurrentUser);
    }

    [Fact]
    public async Task MembershipCreated_ShouldAutoCreateProfileAndActivityLog()
    {
        // Arrange
        var (dbContext, _) = CreateDbContextAndMocks();
        var handler = new MembershipCreatedIntegrationEventHandler(dbContext);

        var membershipId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var integrationEvent = new MembershipCreatedIntegrationEvent(membershipId, userId, organizationId);

        // Act
        await handler.Handle(integrationEvent, CancellationToken.None);

        // Assert
        var member = await dbContext.Members.FirstOrDefaultAsync(m => m.Id == membershipId);
        Assert.NotNull(member);
        Assert.Equal(userId, member.UserId);
        Assert.Equal(organizationId, member.OrganizationId);
        Assert.Equal(WorkStatus.Onboarding, member.WorkStatus);

        var log = await dbContext.MemberActivityLogs.FirstOrDefaultAsync(l => l.MemberId == membershipId);
        Assert.NotNull(log);
        Assert.Equal("JoinedOrganization", log.ActivityType);
    }

    [Fact]
    public async Task UpdateMemberProfile_ShouldModifyProfileAndLogActivity()
    {
        // Arrange
        var (dbContext, mockCurrentUser) = CreateDbContextAndMocks();
        var memberId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        var member = Member.CreateDefault(memberId, userId, orgId);
        dbContext.Members.Add(member);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateMemberProfileCommandHandler(dbContext, mockCurrentUser.Object);
        var command = new UpdateMemberProfileCommand(
            memberId,
            "Senior Architect",
            SeniorityLevel.Principal,
            EmploymentType.FullTime,
            "EMP-001",
            "Core Developer Bio",
            "avatar.png",
            "EST"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var updatedMember = await dbContext.Members.FirstAsync(m => m.Id == memberId);
        Assert.Equal("Senior Architect", updatedMember.JobTitle);
        Assert.Equal(SeniorityLevel.Principal, updatedMember.SeniorityLevel);
        Assert.Equal("EMP-001", updatedMember.EmployeeNumber);

        var log = await dbContext.MemberActivityLogs.FirstOrDefaultAsync(l => l.ActivityType == "ProfileUpdated");
        Assert.NotNull(log);
        Assert.Equal(memberId, log.MemberId);
        Assert.Equal(userId, log.PerformedBy);
    }

    [Fact]
    public async Task UpdateMemberStatus_ShouldChangeStatusAndLogActivity()
    {
        // Arrange
        var (dbContext, mockCurrentUser) = CreateDbContextAndMocks();
        var memberId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        var member = Member.CreateDefault(memberId, userId, orgId);
        dbContext.Members.Add(member);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateMemberStatusCommandHandler(dbContext, mockCurrentUser.Object);
        var command = new UpdateMemberStatusCommand(memberId, WorkStatus.Vacation);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var updatedMember = await dbContext.Members.FirstAsync(m => m.Id == memberId);
        Assert.Equal(WorkStatus.Vacation, updatedMember.WorkStatus);

        var log = await dbContext.MemberActivityLogs.FirstOrDefaultAsync(l => l.ActivityType == "StatusChanged");
        Assert.NotNull(log);
        Assert.Contains("Vacation", log.Metadata);
    }

    [Fact]
    public async Task UpdateMemberSkills_ShouldOverwriteSkillsAndLogActivity()
    {
        // Arrange
        var (dbContext, mockCurrentUser) = CreateDbContextAndMocks();
        var memberId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        var member = Member.CreateDefault(memberId, userId, orgId);
        member.AddOrUpdateSkill("Java", 3, "Expert");
        dbContext.Members.Add(member);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new UpdateMemberSkillsCommandHandler(dbContext, mockCurrentUser.Object);
        var skillsInput = new List<SkillInputDto>
        {
            new SkillInputDto("C#", 5, "Expert"),
            new SkillInputDto("TypeScript", 2, "Intermediate")
        };
        var command = new UpdateMemberSkillsCommand(memberId, skillsInput);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var updatedMember = await dbContext.Members.Include(m => m.Skills).FirstAsync(m => m.Id == memberId);
        Assert.Equal(2, updatedMember.Skills.Count);
        Assert.Contains(updatedMember.Skills, s => s.SkillName == "c#");
        Assert.DoesNotContain(updatedMember.Skills, s => s.SkillName == "java");

        var log = await dbContext.MemberActivityLogs.FirstOrDefaultAsync(l => l.ActivityType == "SkillsUpdated");
        Assert.NotNull(log);
        Assert.Contains("C#", log.Metadata);
    }
}
