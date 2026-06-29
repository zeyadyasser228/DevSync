using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Caching;
using DevSync.Modules.Identity.Infrastructure;

namespace DevSync.Modules.Identity.Application.ForgotPassword;

public record ForgotPasswordCommand(string Email) : ICommand;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

public class ForgotPasswordCommandHandler : ICommandHandler<ForgotPasswordCommand>
{
    private readonly IdentityDbContext _dbContext;
    private readonly ICacheService _cacheService;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        IdentityDbContext dbContext,
        ICacheService cacheService,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _dbContext = dbContext;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user == null)
        {
            // Security Best Practice: Return success so we don't leak user registration status
            return Result.Success();
        }

        var resetToken = Guid.NewGuid().ToString("N");
        var cacheKey = $"PasswordReset:{resetToken}";

        // Cache the reset token mapped to the user email for 15 minutes
        await _cacheService.SetAsync(cacheKey, normalizedEmail, TimeSpan.FromMinutes(15), cancellationToken);

        _logger.LogInformation("================================================");
        _logger.LogInformation("PASSWORD RESET REQUESTED FOR: {Email}", normalizedEmail);
        _logger.LogInformation("RESET TOKEN: {Token}", resetToken);
        _logger.LogInformation("RESET ENDPOINT: POST /api/v1/identity/reset-password with token and new password");
        _logger.LogInformation("================================================");

        return Result.Success();
    }
}
