using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Application.Login;

namespace DevSync.Modules.Identity.Application.GitHubLogin;

public record GitHubLoginCommand(string Code) : ICommand<LoginResultDto>;

public class GitHubLoginCommandValidator : AbstractValidator<GitHubLoginCommand>
{
    public GitHubLoginCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
    }
}

public class GitHubLoginCommandHandler : ICommandHandler<GitHubLoginCommand, LoginResultDto>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IGitHubOAuthService _githubOAuthService;
    private readonly IJwtService _jwtService;

    public GitHubLoginCommandHandler(
        IdentityDbContext dbContext,
        IGitHubOAuthService githubOAuthService,
        IJwtService jwtService)
    {
        _dbContext = dbContext;
        _githubOAuthService = githubOAuthService;
        _jwtService = jwtService;
    }

    public async Task<Result<LoginResultDto>> Handle(
        GitHubLoginCommand request,
        CancellationToken cancellationToken)
    {
        var githubUser = await _githubOAuthService.GetUserFromOAuthCodeAsync(request.Code, cancellationToken);
        if (githubUser == null)
        {
            return Result.Failure<LoginResultDto>(new Error("Identity.GitHubAuthFailed", "Failed to retrieve user profile from GitHub."));
        }

        // Case 1: GitHub account is already linked
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.GitHubId == githubUser.Id, cancellationToken);

        if (user != null)
        {
            if (user.IsLockedOut())
            {
                return Result.Failure<LoginResultDto>(new Error(
                    "Identity.AccountLocked",
                    "Your account is temporarily locked. Please try again later."));
            }

            return await GenerateLoginResultAsync(user, cancellationToken);
        }

        // Case 2: Email matches an existing account
        var normalizedEmail = githubUser.Email.Trim().ToLowerInvariant();
        user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user != null)
        {
            if (user.IsLockedOut())
            {
                return Result.Failure<LoginResultDto>(new Error(
                    "Identity.AccountLocked",
                    "Your account is temporarily locked. Please try again later."));
            }

            user.LinkGitHub(githubUser.Id, githubUser.Username);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return await GenerateLoginResultAsync(user, cancellationToken);
        }

        // Case 3: Create new user and link GitHub account
        user = User.Create(normalizedEmail, null, githubUser.FullName, githubUser.Id, githubUser.Username);
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GenerateLoginResultAsync(user, cancellationToken);
    }

    private async Task<Result<LoginResultDto>> GenerateLoginResultAsync(User user, CancellationToken cancellationToken)
    {
        user.ResetFailedLogin();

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
