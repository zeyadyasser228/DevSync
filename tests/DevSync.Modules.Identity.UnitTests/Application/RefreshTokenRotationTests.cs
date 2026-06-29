using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Application.RefreshTokens;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.UnitTests.Application;

public class RefreshTokenRotationTests
{
    private readonly Mock<IJwtService> _mockJwtService;

    public RefreshTokenRotationTests()
    {
        _mockJwtService = new Mock<IJwtService>();
        _mockJwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>()))
            .Returns("new_access_token");
        _mockJwtService.Setup(j => j.GenerateRefreshToken())
            .Returns("new_refresh_token");
        _mockJwtService.Setup(j => j.HashToken(It.IsAny<string>()))
            .Returns((string t) => "hashed_" + t);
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
    public async Task Handle_ShouldRotateTokens_WhenTokenIsValid()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("user@email.com", "password", "John Doe");
        dbContext.Users.Add(user);

        var existingTokenHash = "hashed_old_refresh_token";
        var existingToken = RefreshToken.Create(user.Id, existingTokenHash, DateTime.UtcNow.AddDays(1));
        dbContext.RefreshTokens.Add(existingToken);
        await dbContext.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(dbContext, _mockJwtService.Object);
        var command = new RefreshTokenCommand("old_refresh_token");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("new_access_token", result.Value.AccessToken);
        Assert.Equal("new_refresh_token", result.Value.RefreshToken);

        // Verify old token is revoked
        var updatedOldToken = await dbContext.RefreshTokens.FirstAsync(t => t.TokenHash == existingTokenHash);
        Assert.NotNull(updatedOldToken.RevokedAt);

        // Verify new token is stored in DB
        var newHashedToken = "hashed_new_refresh_token";
        var isNewTokenStored = await dbContext.RefreshTokens.AnyAsync(t => t.TokenHash == newHashedToken && t.UserId == user.Id);
        Assert.True(isNewTokenStored);
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenTokenIsExpired()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("user@email.com", "password", "John Doe");
        dbContext.Users.Add(user);

        var existingTokenHash = "hashed_expired_refresh_token";
        var expiredToken = RefreshToken.Create(user.Id, existingTokenHash, DateTime.UtcNow.AddDays(-1)); // Expired yesterday
        dbContext.RefreshTokens.Add(expiredToken);
        await dbContext.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(dbContext, _mockJwtService.Object);
        var command = new RefreshTokenCommand("expired_refresh_token");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Identity.InvalidRefreshToken", result.Error.Code);
    }
}
