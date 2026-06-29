using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Application.GitHubLogin;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.UnitTests.Application;

public class GitHubLoginFlowTests
{
    private readonly Mock<IGitHubOAuthService> _mockGithubOAuth;
    private readonly Mock<IJwtService> _mockJwtService;

    public GitHubLoginFlowTests()
    {
        _mockGithubOAuth = new Mock<IGitHubOAuthService>();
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
    public async Task Handle_ShouldLoginUser_WhenGitHubIdIsAlreadyLinked()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("existing@email.com", "password_hash", "John Doe", "git-12345", "john_git");
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        _mockGithubOAuth.Setup(g => g.GetUserFromOAuthCodeAsync("valid_code", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GitHubUserDto
            {
                Id = "git-12345",
                Username = "john_git",
                Email = "existing@email.com",
                FullName = "John Doe"
            });

        var handler = new GitHubLoginCommandHandler(dbContext, _mockGithubOAuth.Object, _mockJwtService.Object);
        var command = new GitHubLoginCommand("valid_code");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("access_token", result.Value.AccessToken);
    }

    [Fact]
    public async Task Handle_ShouldLinkGitHubAndLogin_WhenEmailMatchesExistingUser()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var user = User.Create("existing@email.com", "password_hash", "John Doe");
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        _mockGithubOAuth.Setup(g => g.GetUserFromOAuthCodeAsync("valid_code", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GitHubUserDto
            {
                Id = "git-12345",
                Username = "john_git",
                Email = "existing@email.com",
                FullName = "John Doe"
            });

        var handler = new GitHubLoginCommandHandler(dbContext, _mockGithubOAuth.Object, _mockJwtService.Object);
        var command = new GitHubLoginCommand("valid_code");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        
        var updatedUser = await dbContext.Users.FirstAsync(u => u.Email == "existing@email.com");
        Assert.Equal("git-12345", updatedUser.GitHubId);
        Assert.Equal("john_git", updatedUser.GitHubUsername);
    }

    [Fact]
    public async Task Handle_ShouldCreateNewUserAndLogin_WhenUserDoesNotExist()
    {
        // Arrange
        using var dbContext = CreateDbContext();

        _mockGithubOAuth.Setup(g => g.GetUserFromOAuthCodeAsync("valid_code", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GitHubUserDto
            {
                Id = "git-9999",
                Username = "new_git_user",
                Email = "brandnew@email.com",
                FullName = "Brand New User"
            });

        var handler = new GitHubLoginCommandHandler(dbContext, _mockGithubOAuth.Object, _mockJwtService.Object);
        var command = new GitHubLoginCommand("valid_code");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var newUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "brandnew@email.com");
        Assert.NotNull(newUser);
        Assert.Equal("git-9999", newUser.GitHubId);
        Assert.Equal("new_git_user", newUser.GitHubUsername);
        Assert.Equal("Brand New User", newUser.FullName);
        Assert.Null(newUser.PasswordHash); // PasswordHash is null since they registered via GitHub OAuth only
    }
}
