using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Kernel.Events;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Organizations.Application.CreateOrganization;
using DevSync.Modules.Organizations.Application.InviteMember;
using DevSync.Modules.Organizations.Application.AcceptInvite;
using DevSync.Modules.Organizations.Domain;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.UnitTests.Application;

public class OrganizationsTests
{
    private (OrganizationsDbContext, Mock<ITenantProvider>, Mock<ICurrentUserProvider>) CreateDbContextAndMocks()
    {
        var options = new DbContextOptionsBuilder<OrganizationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var mockTenant = new Mock<ITenantProvider>();
        var mockCurrentUser = new Mock<ICurrentUserProvider>();

        var context = new OrganizationsDbContext(options, mockTenant.Object, mockCurrentUser.Object);
        context.Database.EnsureCreated(); // Auto seeds subscription plans
        return (context, mockTenant, mockCurrentUser);
    }

    private string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hashedBytes);
    }

    [Fact]
    public async Task CreateOrganization_ShouldSaveOrgAndDefaultSettings_WhenValid()
    {
        // Arrange
        var (dbContext, _, mockCurrentUser) = CreateDbContextAndMocks();
        var creatorUserId = Guid.NewGuid();
        mockCurrentUser.Setup(u => u.UserId).Returns(creatorUserId);

        var handler = new CreateOrganizationCommandHandler(dbContext, mockCurrentUser.Object);
        var command = new CreateOrganizationCommand("My Company", SubscriptionPlan.FreePlanId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var org = await dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == result.Value);
        Assert.NotNull(org);
        Assert.Equal("My Company", org.Name);

        var settings = await dbContext.OrganizationSettings.FirstOrDefaultAsync(s => s.OrganizationId == org.Id);
        Assert.NotNull(settings);
        Assert.Equal("UTC", settings.TimeZone);
    }

    [Fact]
    public async Task InviteMember_ShouldFail_WhenMemberLimitReached()
    {
        // Arrange
        var (dbContext, mockTenant, mockCurrentUser) = CreateDbContextAndMocks();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        mockTenant.Setup(t => t.TenantId).Returns(orgId);
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        var mockMembershipQuery = new Mock<IMembershipQueryService>();
        mockMembershipQuery.Setup(m => m.GetMemberCountAsync(orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var mockLimitChecker = new Mock<ISubscriptionLimitChecker>();
        mockLimitChecker.Setup(l => l.ValidateMemberLimitAsync(orgId, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(new Error("Subscription.LimitReached", "Limit reached")));

        var handler = new InviteMemberCommandHandler(
            dbContext,
            mockTenant.Object,
            mockCurrentUser.Object,
            mockMembershipQuery.Object,
            mockLimitChecker.Object,
            new Microsoft.Extensions.Logging.Abstractions.NullLogger<InviteMemberCommandHandler>());

        var command = new InviteMemberCommand("newuser@email.com");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Subscription.LimitReached", result.Error.Code);
    }

    [Fact]
    public async Task InviteMember_ShouldFail_WhenUserIsAlreadyMember()
    {
        // Arrange
        var (dbContext, mockTenant, mockCurrentUser) = CreateDbContextAndMocks();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        mockTenant.Setup(t => t.TenantId).Returns(orgId);
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        var mockMembershipQuery = new Mock<IMembershipQueryService>();
        mockMembershipQuery.Setup(m => m.GetMemberCountAsync(orgId, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        mockMembershipQuery.Setup(m => m.IsEmailMemberAsync("already@member.com", orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockLimitChecker = new Mock<ISubscriptionLimitChecker>();
        mockLimitChecker.Setup(l => l.ValidateMemberLimitAsync(orgId, 2, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var handler = new InviteMemberCommandHandler(
            dbContext,
            mockTenant.Object,
            mockCurrentUser.Object,
            mockMembershipQuery.Object,
            mockLimitChecker.Object,
            new Microsoft.Extensions.Logging.Abstractions.NullLogger<InviteMemberCommandHandler>());

        var command = new InviteMemberCommand("already@member.com");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Invite.UserAlreadyMember", result.Error.Code);
    }

    [Fact]
    public async Task AcceptInvite_ShouldSucceed_AndSaveAcceptedState()
    {
        // Arrange
        var (dbContext, _, mockCurrentUser) = CreateDbContextAndMocks();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        mockCurrentUser.Setup(u => u.UserId).Returns(userId);

        // Setup Invite
        var plainToken = "invite_token_xyz";
        var tokenHash = HashToken(plainToken);
        var expiresAt = DateTime.UtcNow.AddDays(1);
        var invite = Invite.Create(orgId, "recipient@email.com", tokenHash, Guid.NewGuid(), expiresAt);
        dbContext.Invites.Add(invite);
        await dbContext.SaveChangesAsync();

        // Setup HttpContextAccessor to return recipient email
        var mockHttpContext = new Mock<HttpContext>();
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Email, "recipient@email.com")
        }));
        mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal);

        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(a => a.HttpContext).Returns(mockHttpContext.Object);

        var handler = new AcceptInviteCommandHandler(dbContext, mockCurrentUser.Object, mockAccessor.Object);
        var command = new AcceptInviteCommand(plainToken);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var updatedInvite = await dbContext.Invites.FirstAsync(i => i.TokenHash == tokenHash);
        Assert.Equal(Invite.StatusAccepted, updatedInvite.Status);

        // Verify the integration event was moved to the outbox database table
        var outboxEvent = await dbContext.OutboxMessages.FirstOrDefaultAsync();
        Assert.NotNull(outboxEvent);
        Assert.Contains("InviteAcceptedIntegrationEvent", outboxEvent.Type);
    }
}
