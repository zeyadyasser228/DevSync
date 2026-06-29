using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Application.Login;

namespace DevSync.Modules.Identity.Application.RefreshTokens;

public record RefreshTokenCommand(string RefreshToken) : ICommand<LoginResultDto>;

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, LoginResultDto>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IJwtService _jwtService;

    public RefreshTokenCommandHandler(IdentityDbContext dbContext, IJwtService jwtService)
    {
        _dbContext = dbContext;
        _jwtService = jwtService;
    }

    public async Task<Result<LoginResultDto>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var hashedToken = _jwtService.HashToken(request.RefreshToken);

        var existingRefreshToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hashedToken, cancellationToken);

        if (existingRefreshToken == null || !existingRefreshToken.IsActive)
        {
            return Result.Failure<LoginResultDto>(new Error("Identity.InvalidRefreshToken", "Invalid or expired refresh token."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == existingRefreshToken.UserId, cancellationToken);

        if (user == null || user.IsLockedOut())
        {
            return Result.Failure<LoginResultDto>(new Error("Identity.UserNotFound", "User associated with this refresh token was not found or is locked."));
        }

        // Revoke current refresh token
        existingRefreshToken.Revoke();

        // Generate new Access and Refresh tokens
        var newAccessToken = _jwtService.GenerateAccessToken(user);
        var newPlainRefreshToken = _jwtService.GenerateRefreshToken();
        var newHashedRefreshToken = _jwtService.HashToken(newPlainRefreshToken);

        var expiresAt = DateTime.UtcNow.AddDays(7);
        var newRefreshTokenEntity = RefreshToken.Create(user.Id, newHashedRefreshToken, expiresAt);

        _dbContext.RefreshTokens.Add(newRefreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new LoginResultDto(newAccessToken, newPlainRefreshToken));
    }
}
