using Microsoft.EntityFrameworkCore;
using Moq;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Application.Register;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.UnitTests.Application;

public class RegistrationTests
{
    private readonly Mock<IPasswordHasher> _mockHasher;

    public RegistrationTests()
    {
        _mockHasher = new Mock<IPasswordHasher>();
        _mockHasher.Setup(h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>()))
            .Returns("hashed_password");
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
    public async Task Handle_ShouldRegisterUser_WhenEmailIsUnique()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var handler = new RegisterCommandHandler(dbContext, _mockHasher.Object);
        var command = new RegisterCommand("unique@email.com", "Password123!", "John Doe");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "unique@email.com");
        Assert.NotNull(user);
        Assert.Equal("John Doe", user.FullName);
        Assert.Equal("hashed_password", user.PasswordHash);
    }

    [Fact]
    public async Task Handle_ShouldNormalizeEmailToLowercase()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var handler = new RegisterCommandHandler(dbContext, _mockHasher.Object);
        var command = new RegisterCommand("capitalIZED@Email.Com", "Password123!", "John Doe");

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "capitalized@email.com");
        Assert.NotNull(user);
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenEmailAlreadyExists()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        var existingUser = User.Create("existing@email.com", "password", "Existing User");
        dbContext.Users.Add(existingUser);
        await dbContext.SaveChangesAsync();

        var handler = new RegisterCommandHandler(dbContext, _mockHasher.Object);
        var command = new RegisterCommand("Existing@email.com", "Password123!", "John Doe");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Identity.EmailAlreadyExists", result.Error.Code);
    }
}
