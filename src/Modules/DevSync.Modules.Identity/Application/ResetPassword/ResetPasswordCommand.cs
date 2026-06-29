using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Caching;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.ResetPassword;

public record ResetPasswordCommand(string Token, string NewPassword) : ICommand;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(6);
    }
}

public class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand>
{
    private readonly IdentityDbContext _dbContext;
    private readonly ICacheService _cacheService;
    private readonly IPasswordHasher _passwordHasher;

    public ResetPasswordCommandHandler(
        IdentityDbContext dbContext,
        ICacheService cacheService,
        IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _cacheService = cacheService;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result> Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"PasswordReset:{request.Token}";

        var email = await _cacheService.GetAsync<string>(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(email))
        {
            return Result.Failure(new Error("Identity.InvalidOrExpiredToken", "The reset token is invalid or has expired."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user == null)
        {
            return Result.Failure(new Error("Identity.UserNotFound", "User associated with this token was not found."));
        }

        var newPasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatePassword(newPasswordHash);
        user.ResetFailedLogin();

        await _cacheService.RemoveAsync(cacheKey, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
