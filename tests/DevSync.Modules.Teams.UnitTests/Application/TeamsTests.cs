using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Teams.Application.CreateTeam;
using DevSync.Modules.Teams.Application.UpdateTeam;
using DevSync.Modules.Teams.Application.DeleteTeam;
using DevSync.Modules.Teams.Application.AssignTeamLead;
using DevSync.Modules.Teams.Application.AddTeamMember;
using DevSync.Modules.Teams.Application.RemoveTeamMember;
using DevSync.Modules.Teams.Application.GetTeams;
using DevSync.Modules.Teams.Application.GetTeamDetails;
using DevSync.Modules.Teams.Application.GetTeamMembers;
using DevSync.Modules.Teams.Application.IntegrationEvents;
using DevSync.Modules.Teams.Domain;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams.UnitTests.Application;

public class TeamsTests
{
    private readonly Mock<ITenantProvider> _mockTenantProvider;
    private readonly Mock<ICurrentUserProvider> _mockCurrentUserProvider;
    private readonly Mock<IMembershipQueryService> _mockMembershipQuery;
    private readonly Mock<IMemberProfileQueryService> _mockMemberProfileQuery;
    private readonly Mock<IUserQueryService> _mockUserQuery;

    public TeamsTests()
    {
        _mockTenantProvider = new Mock<ITenantProvider>();
        _mockCurrentUserProvider = new Mock<ICurrentUserProvider>();
        _mockMembershipQuery = new Mock<IMembershipQueryService>();
        _mockMemberProfileQuery = new Mock<IMemberProfileQueryService>();
        _mockUserQuery = new Mock<IUserQueryService>();
    }

    private TeamsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TeamsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new TeamsDbContext(options, _mockTenantProvider.Object, _mockCurrentUserProvider.Object);
    }

    [Fact]
    public async Task CreateTeam_ShouldCreateTeam_WhenNameIsValid()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        _mockTenantProvider.Setup(t => t.TenantId).Returns(orgId);

        var handler = new CreateTeamCommandHandler(dbContext, _mockTenantProvider.Object);
        var command = new CreateTeamCommand("Engineering Team", "Our core developers", "ENG01");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var team = await dbContext.Teams.FirstOrDefaultAsync(t => t.Id == result.Value);
        Assert.NotNull(team);
        Assert.Equal("Engineering Team", team.Name);
        Assert.Equal("ENG01", team.TeamCode);
        Assert.Equal(orgId, team.OrganizationId);
    }

    [Fact]
    public async Task CreateTeam_ShouldFail_WhenTeamCodeIsDuplicate()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        _mockTenantProvider.Setup(t => t.TenantId).Returns(orgId);

        var existingTeam = Team.Create("Old Team", "Desc", "DUPE", orgId);
        dbContext.Teams.Add(existingTeam);
        await dbContext.SaveChangesAsync();

        var handler = new CreateTeamCommandHandler(dbContext, _mockTenantProvider.Object);
        var command = new CreateTeamCommand("New Team", "Desc", "DUPE");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Team.DuplicateTeamCode", result.Error.Code);
    }

    [Fact]
    public async Task UpdateTeam_ShouldModifyDetails()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var team = Team.Create("Old Name", "Old Desc", "OLD", orgId);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateTeamCommandHandler(dbContext);
        var command = new UpdateTeamCommand(team.Id, "New Name", "New Desc", "NEW");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var updated = await dbContext.Teams.FirstAsync(t => t.Id == team.Id);
        Assert.Equal("New Name", updated.Name);
        Assert.Equal("NEW", updated.TeamCode);
    }

    [Fact]
    public async Task DeleteTeam_ShouldSoftDeleteTeam()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var team = Team.Create("Team to delete", "Desc", "DEL", orgId);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync();

        var handler = new DeleteTeamCommandHandler(dbContext);
        var command = new DeleteTeamCommand(team.Id);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var deleted = await dbContext.Teams.IgnoreQueryFilters().FirstAsync(t => t.Id == team.Id);
        Assert.False(deleted.IsActive);
        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAt);
    }

    [Fact]
    public async Task AddTeamMember_ShouldAddMember_WhenValid()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        _mockTenantProvider.Setup(t => t.TenantId).Returns(orgId);
        _mockCurrentUserProvider.Setup(c => c.UserId).Returns(userId);

        var team = Team.Create("Team", "Desc", "T1", orgId);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync();

        _mockMembershipQuery.Setup(m => m.GetUserIdForMembershipAsync(memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        _mockMembershipQuery.Setup(m => m.IsMemberAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMemberProfileQuery.Setup(m => m.IsMemberActiveAsync(memberId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new AddTeamMemberCommandHandler(
            dbContext,
            _mockTenantProvider.Object,
            _mockCurrentUserProvider.Object,
            _mockMembershipQuery.Object,
            _mockMemberProfileQuery.Object);

        var command = new AddTeamMemberCommand(team.Id, memberId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var membership = await dbContext.TeamMembers.FirstOrDefaultAsync(tm => tm.TeamId == team.Id && tm.MemberId == memberId);
        Assert.NotNull(membership);
        Assert.True(membership.IsActive);
        Assert.Equal(userId, membership.AddedBy);
    }

    [Fact]
    public async Task AddTeamMember_ShouldFail_WhenMemberIsInactive()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        _mockTenantProvider.Setup(t => t.TenantId).Returns(orgId);

        var team = Team.Create("Team", "Desc", "T1", orgId);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync();

        _mockMembershipQuery.Setup(m => m.GetUserIdForMembershipAsync(memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        _mockMembershipQuery.Setup(m => m.IsMemberAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMemberProfileQuery.Setup(m => m.IsMemberActiveAsync(memberId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false); // Inactive member

        var handler = new AddTeamMemberCommandHandler(
            dbContext,
            _mockTenantProvider.Object,
            _mockCurrentUserProvider.Object,
            _mockMembershipQuery.Object,
            _mockMemberProfileQuery.Object);

        var command = new AddTeamMemberCommand(team.Id, memberId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Team.MemberNotActive", result.Error.Code);
    }

    [Fact]
    public async Task AssignTeamLead_ShouldFail_WhenLeadIsNotInTeam()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var team = Team.Create("Team", "Desc", "T1", orgId);
        dbContext.Teams.Add(team);
        await dbContext.SaveChangesAsync();

        var leadMemberId = Guid.NewGuid();

        var handler = new AssignTeamLeadCommandHandler(
            dbContext,
            _mockTenantProvider.Object,
            _mockMembershipQuery.Object,
            _mockMemberProfileQuery.Object);

        var command = new AssignTeamLeadCommand(team.Id, leadMemberId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Team.LeadMustBeTeamMember", result.Error.Code);
    }

    [Fact]
    public async Task AssignTeamLead_ShouldAssign_WhenLeadIsValidMember()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var team = Team.Create("Team", "Desc", "T1", orgId);
        dbContext.Teams.Add(team);

        var leadMemberId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var teamMember = TeamMember.Create(team.Id, leadMemberId, orgId, Guid.NewGuid());
        dbContext.TeamMembers.Add(teamMember);
        await dbContext.SaveChangesAsync();

        _mockTenantProvider.Setup(t => t.TenantId).Returns(orgId);
        _mockMembershipQuery.Setup(m => m.GetUserIdForMembershipAsync(leadMemberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        _mockMembershipQuery.Setup(m => m.IsMemberAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMemberProfileQuery.Setup(m => m.IsMemberActiveAsync(leadMemberId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new AssignTeamLeadCommandHandler(
            dbContext,
            _mockTenantProvider.Object,
            _mockMembershipQuery.Object,
            _mockMemberProfileQuery.Object);

        var command = new AssignTeamLeadCommand(team.Id, leadMemberId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        var updatedTeam = await dbContext.Teams.FirstAsync(t => t.Id == team.Id);
        Assert.Equal(leadMemberId, updatedTeam.TeamLeadId);
    }

    [Fact]
    public async Task MembershipRemovedIntegrationEvent_ShouldDeactivateMemberAndRemoveLead()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var orgId = Guid.NewGuid();
        var team = Team.Create("Team", "Desc", "T1", orgId);
        var leadMemberId = Guid.NewGuid();

        team.AssignLead(leadMemberId);
        dbContext.Teams.Add(team);

        var teamMember = TeamMember.Create(team.Id, leadMemberId, orgId, Guid.NewGuid());
        dbContext.TeamMembers.Add(teamMember);
        await dbContext.SaveChangesAsync();

        var integrationHandler = new MembershipRemovedIntegrationEventHandler(dbContext);
        var notification = new MembershipRemovedIntegrationEvent(leadMemberId, Guid.NewGuid(), orgId);

        // Act
        await integrationHandler.Handle(notification, CancellationToken.None);

        // Assert
        var updatedTeam = await dbContext.Teams.FirstAsync(t => t.Id == team.Id);
        Assert.Null(updatedTeam.TeamLeadId);

        var updatedMember = await dbContext.TeamMembers.IgnoreQueryFilters().FirstAsync(tm => tm.TeamId == team.Id && tm.MemberId == leadMemberId);
        Assert.False(updatedMember.IsActive);
        Assert.True(updatedMember.IsDeleted);
    }
}
