using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Application.RefreshTokens;

namespace DevSync.Modules.Identity.Application.Login;

public record LoginCommand(string Email, string Password) : ICommand<LoginResultDto>;

public record LoginResultDto(string AccessToken, string RefreshToken);

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler : ICommandHandler<LoginCommand, LoginResultDto>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;

    public LoginCommandHandler(
        IdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        IJwtService jwtService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    public async Task<Result<LoginResultDto>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user == null)
        {
            return Result.Failure<LoginResultDto>(new Error("Identity.InvalidCredentials", "Invalid email or password."));
        }

        if (user.IsLockedOut())
        {
            return Result.Failure<LoginResultDto>(new Error(
                "Identity.AccountLocked",
                $"Your account is temporarily locked due to multiple failed login attempts. Please try again after {user.LockoutEndUtc?.ToLocalTime()}."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) ||
            !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            user.IncrementFailedLogin();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Failure<LoginResultDto>(new Error("Identity.InvalidCredentials", "Invalid email or password."));
        }

        user.ResetFailedLogin();

        // Generate Access Token and Plain Refresh Token
        var accessToken = _jwtService.GenerateAccessToken(user);
        var plainRefreshToken = _jwtService.GenerateRefreshToken();
        var hashedRefreshToken = _jwtService.HashToken(plainRefreshToken);

        var expiresAt = DateTime.UtcNow.AddDays(7);
        var refreshTokenEntity = RefreshToken.Create(user.Id, hashedRefreshToken, expiresAt);

        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new LoginResultDto(accessToken, plainRefreshToken));
    }
}
