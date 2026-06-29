using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Identity.Domain;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.Register;

public record RegisterCommand(string Email, string Password, string FullName) : ICommand;

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(256);
    }
}

public class RegisterCommandHandler : ICommandHandler<RegisterCommand>
{
    private readonly IdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterCommandHandler(IdentityDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var emailExists = await _dbContext.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            return Result.Failure(new Error("Identity.EmailAlreadyExists", "A user with this email address already exists."));
        }

        var dummyUser = User.Create(normalizedEmail, string.Empty, request.FullName);
        var passwordHash = _passwordHasher.HashPassword(dummyUser, request.Password);
        
        var user = User.Create(normalizedEmail, passwordHash, request.FullName);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
