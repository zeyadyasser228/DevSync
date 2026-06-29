using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Application.Login;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.UnitTests.Application;

public class LoginTests
{
    private readonly Mock<IPasswordHasher> _mockHasher;
    private readonly Mock<IJwtService> _mockJwtService;

    public LoginTests()
    {
        _mockHasher = new Mock<IPasswordHasher>();
        _mockJwtService = new Mock<IJwtService>();

        _mockJwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>()))
            .Returns("access_token");
        _mockJwtService.Setup(j => j.GenerateRefreshToken())
            .Returns("refresh_token");
        _mockJwtService.Setup(j => j.HashToken(It.IsAny<string>()))
            .Returns("hashed_refresh_token");
    }

    private IdentityDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var mockTenant = new Mock<ITenantProvider>();
        var mockCurrentUser = new Mock<ICurrentUserProvider>();

        return new IdentityDbContext(options, mockTenant.Object, mockCurrentUser.Object);
    }

    [Fact]
    public async Task Handle_ShouldLogin_WhenCredentialsAreValid()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("user@email.com", "hashed_password", "Test User");
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        _mockHasher.Setup(h => h.VerifyPassword(user, "hashed_password", "Password123!"))
            .Returns(true);

        var handler = new LoginCommandHandler(dbContext, _mockHasher.Object, _mockJwtService.Object);
        var command = new LoginCommand("user@email.com", "Password123!");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("access_token", result.Value.AccessToken);
        Assert.Equal("refresh_token", result.Value.RefreshToken);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public async Task Handle_ShouldLockoutUser_After5FailedAttempts()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("user@email.com", "hashed_password", "Test User");
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        _mockHasher.Setup(h => h.VerifyPassword(user, "hashed_password", "wrong_password"))
            .Returns(false);

        var handler = new LoginCommandHandler(dbContext, _mockHasher.Object, _mockJwtService.Object);
        var command = new LoginCommand("user@email.com", "wrong_password");

        // Act & Assert failed logins
        for (int i = 0; i < 5; i++)
        {
            var result = await handler.Handle(command, CancellationToken.None);
            Assert.True(result.IsFailure);
        }

        // 6th attempt should be blocked by Lockout
        var finalResult = await handler.Handle(command, CancellationToken.None);
        Assert.True(finalResult.IsFailure);
        Assert.Equal("Identity.AccountLocked", finalResult.Error.Code);
    }
}
