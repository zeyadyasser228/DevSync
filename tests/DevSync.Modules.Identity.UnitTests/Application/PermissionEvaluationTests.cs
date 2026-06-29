using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Infrastructure.Authorization;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.UnitTests.Application;

public class PermissionEvaluationTests
{
    private (IdentityDbContext, Mock<ITenantProvider>, Mock<ICurrentUserProvider>) CreateDbContextAndMocks()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var mockTenant = new Mock<ITenantProvider>();
        var mockCurrentUser = new Mock<ICurrentUserProvider>();

        var context = new IdentityDbContext(options, mockTenant.Object, mockCurrentUser.Object);
        return (context, mockTenant, mockCurrentUser);
    }

    [Fact]
    public async Task HandleRequirementAsync_ShouldSucceed_WhenUserHasPermissionInActiveOrganization()
    {
        // Arrange
        var (dbContext, mockTenant, mockCurrentUser) = CreateDbContextAndMocks();

        var userId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();

        mockCurrentUser.Setup(u => u.IsAuthenticated).Returns(true);
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);
        mockTenant.Setup(t => t.TenantId).Returns(organizationId);

        // Seed Role, Permission, and RolePermission
        var role = new Role(Role.DeveloperId, Role.DeveloperName);
        var permission = new Permission(Permission.Catalog[Permission.Constants.AnalyticsView], Permission.Constants.AnalyticsView);
        var rolePermission = new RolePermission(role.Id, permission.Id);

        // Seed User, Membership, and MembershipRole
        var user = User.Create("test@email.com", "password", "John Doe");
        var membership = Membership.Create(userId, organizationId);
        var membershipRole = new MembershipRole(membership.Id, role.Id);

        dbContext.Roles.Add(role);
        dbContext.Permissions.Add(permission);
        dbContext.RolePermissions.Add(rolePermission);
        dbContext.Users.Add(user);
        dbContext.Memberships.Add(membership);
        dbContext.MembershipRoles.Add(membershipRole);
        await dbContext.SaveChangesAsync();

        // Setup service provider mocks for dynamically resolved handler context
        var mockServiceProvider = new Mock<IServiceProvider>();
        mockServiceProvider.Setup(sp => sp.GetService(typeof(IdentityDbContext))).Returns(dbContext);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(ICurrentUserProvider))).Returns(mockCurrentUser.Object);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(ITenantProvider))).Returns(mockTenant.Object);

        var serviceScope = new Mock<IServiceScope>();
        serviceScope.Setup(s => s.ServiceProvider).Returns(mockServiceProvider.Object);

        var serviceScopeFactory = new Mock<IServiceScopeFactory>();
        serviceScopeFactory.Setup(f => f.CreateScope()).Returns(serviceScope.Object);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(IServiceScopeFactory))).Returns(serviceScopeFactory.Object);

        var handler = new PermissionAuthorizationHandler(mockServiceProvider.Object);
        var requirement = new PermissionRequirement(Permission.Constants.AnalyticsView);

        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        }, "TestAuth"));

        var authContext = new AuthorizationHandlerContext(new[] { requirement }, claimsPrincipal, null);

        // Act
        await handler.HandleAsync(authContext);

        // Assert
        Assert.True(authContext.HasSucceeded);
    }

    [Fact]
    public async Task HandleRequirementAsync_ShouldNotSucceed_WhenUserDoesNotBelongToTenant()
    {
        // Arrange
        var (dbContext, mockTenant, mockCurrentUser) = CreateDbContextAndMocks();

        var userId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();

        mockCurrentUser.Setup(u => u.IsAuthenticated).Returns(true);
        mockCurrentUser.Setup(u => u.UserId).Returns(userId);
        mockTenant.Setup(t => t.TenantId).Returns(organizationId); // Current active tenant

        var mockServiceProvider = new Mock<IServiceProvider>();
        mockServiceProvider.Setup(sp => sp.GetService(typeof(IdentityDbContext))).Returns(dbContext);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(ICurrentUserProvider))).Returns(mockCurrentUser.Object);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(ITenantProvider))).Returns(mockTenant.Object);

        var serviceScope = new Mock<IServiceScope>();
        serviceScope.Setup(s => s.ServiceProvider).Returns(mockServiceProvider.Object);

        var serviceScopeFactory = new Mock<IServiceScopeFactory>();
        serviceScopeFactory.Setup(f => f.CreateScope()).Returns(serviceScope.Object);
        mockServiceProvider.Setup(sp => sp.GetService(typeof(IServiceScopeFactory))).Returns(serviceScopeFactory.Object);

        var handler = new PermissionAuthorizationHandler(mockServiceProvider.Object);
        var requirement = new PermissionRequirement(Permission.Constants.AnalyticsView);

        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        }, "TestAuth"));

        var authContext = new AuthorizationHandlerContext(new[] { requirement }, claimsPrincipal, null);

        // Act
        await handler.HandleAsync(authContext);

        // Assert
        Assert.False(authContext.HasSucceeded);
    }
}
