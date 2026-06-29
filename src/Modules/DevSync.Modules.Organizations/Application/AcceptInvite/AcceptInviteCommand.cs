using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Events;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Organizations.Domain;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.Application.AcceptInvite;

public record AcceptInviteCommand(string Token) : ICommand;

public class AcceptInviteCommandValidator : AbstractValidator<AcceptInviteCommand>
{
    public AcceptInviteCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
    }
}

public class AcceptInviteCommandHandler : ICommandHandler<AcceptInviteCommand>
{
    private readonly OrganizationsDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _httpContextAccessor;

    public AcceptInviteCommandHandler(
        OrganizationsDbContext dbContext,
        ICurrentUserProvider currentUserProvider,
        Microsoft.AspNetCore.Http.IHttpContextAccessor httpContextAccessor)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<Result> Handle(AcceptInviteCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        var email = userId != null ? (await GetCurrentUserEmailAsync(userId.Value, cancellationToken)) : null;

        if (userId == null || string.IsNullOrEmpty(email))
        {
            return Result.Failure(new Error("Invite.Unauthorized", "User must be authenticated with a valid email."));
        }

        var tokenHash = HashToken(request.Token);

        var invite = await _dbContext.Invites
            .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);

        if (invite == null)
        {
            return Result.Failure(new Error("Invite.NotFound", "The invitation was not found."));
        }

        // Apply accept logic on the domain
        var acceptResult = invite.Accept(email, userId.Value);
        if (acceptResult.IsFailure)
        {
            return acceptResult;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hashedBytes);
    }

    private Task<string?> GetCurrentUserEmailAsync(Guid userId, CancellationToken cancellationToken)
    {
        var emailClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ??
                         _httpContextAccessor.HttpContext?.User?.FindFirst("email")?.Value;
        return Task.FromResult(emailClaim);
    }
}
