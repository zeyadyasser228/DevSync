using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.ChangePassword;

public record ChangePasswordCommand(string OldPassword, string NewPassword) : ICommand;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.OldPassword).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(6);
    }
}

public class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserProvider _currentUserProvider;

    public ChangePasswordCommandHandler(
        IdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result> Handle(
        ChangePasswordCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        if (userId == null)
        {
            return Result.Failure(new Error("Identity.Unauthorized", "User is not authenticated."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            return Result.Failure(new Error("Identity.UserNotFound", "User not found."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) ||
            !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.OldPassword))
        {
            return Result.Failure(new Error("Identity.InvalidPassword", "The old password provided is incorrect."));
        }

        var newPasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatePassword(newPasswordHash);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
