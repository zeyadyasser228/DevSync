using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.Logout;

public record LogoutCommand(string RefreshToken) : ICommand;

public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class LogoutCommandHandler : ICommandHandler<LogoutCommand>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IJwtService _jwtService;

    public LogoutCommandHandler(IdentityDbContext dbContext, IJwtService jwtService)
    {
        _dbContext = dbContext;
        _jwtService = jwtService;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var hashedToken = _jwtService.HashToken(request.RefreshToken);

        var refreshToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hashedToken, cancellationToken);

        if (refreshToken == null)
        {
            return Result.Failure(new Error("Identity.InvalidRefreshToken", "Invalid refresh token."));
        }

        refreshToken.Revoke();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
