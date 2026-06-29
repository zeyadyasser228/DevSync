using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Modules.Organizations.Domain;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.Application.InviteMember;

public record InviteMemberCommand(string Email) : ICommand<string>;

public class InviteMemberCommandValidator : AbstractValidator<InviteMemberCommand>
{
    public InviteMemberCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

public class InviteMemberCommandHandler : ICommandHandler<InviteMemberCommand, string>
{
    private readonly OrganizationsDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;
    private readonly ICurrentUserProvider _currentUserProvider;
    private readonly IMembershipQueryService _membershipQueryService;
    private readonly ISubscriptionLimitChecker _limitChecker;
    private readonly ILogger<InviteMemberCommandHandler> _logger;

    public InviteMemberCommandHandler(
        OrganizationsDbContext dbContext,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider,
        IMembershipQueryService membershipQueryService,
        ISubscriptionLimitChecker limitChecker,
        ILogger<InviteMemberCommandHandler> logger)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
        _currentUserProvider = currentUserProvider;
        _membershipQueryService = membershipQueryService;
        _limitChecker = limitChecker;
        _logger = logger;
    }

    public async Task<Result<string>> Handle(
        InviteMemberCommand request,
        CancellationToken cancellationToken)
    {
        var organizationId = _tenantProvider.TenantId;
        var invitedBy = _currentUserProvider.UserId;

        if (organizationId == Guid.Empty)
        {
            return Result.Failure<string>(new Error("Organization.TenantRequired", "Organization context is required."));
        }

        if (invitedBy == null)
        {
            return Result.Failure<string>(new Error("Organization.Unauthorized", "User is not authenticated."));
        }

        // 1. Validate subscription limits
        var currentMemberCount = await _membershipQueryService.GetMemberCountAsync(organizationId, cancellationToken);
        var limitResult = await _limitChecker.ValidateMemberLimitAsync(organizationId, currentMemberCount, cancellationToken);
        if (limitResult.IsFailure)
        {
            return Result.Failure<string>(limitResult.Error);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // 2. Prevent duplicate memberships
        var isAlreadyMember = await _membershipQueryService.IsEmailMemberAsync(normalizedEmail, organizationId, cancellationToken);
        if (isAlreadyMember)
        {
            return Result.Failure<string>(new Error("Invite.UserAlreadyMember", "The user is already a member of this organization."));
        }

        // 3. Revoke any existing active invitations for this email in this organization
        var existingInvites = await _dbContext.Invites
            .Where(i => i.OrganizationId == organizationId && i.Email == normalizedEmail && i.Status == Invite.StatusPending)
            .ToListAsync(cancellationToken);

        foreach (var invite in existingInvites)
        {
            invite.Revoke();
        }

        // 4. Generate plain token and secure token hash
        var plainToken = Guid.NewGuid().ToString("N");
        var tokenHash = HashToken(plainToken);

        var expiresAt = DateTime.UtcNow.AddDays(7);
        var newInvite = Invite.Create(organizationId, normalizedEmail, tokenHash, invitedBy.Value, expiresAt);

        _dbContext.Invites.Add(newInvite);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 5. Simulate email delivery
        _logger.LogInformation("================================================");
        _logger.LogInformation("INVITATION SENT TO: {Email}", normalizedEmail);
        _logger.LogInformation("INVITE TOKEN: {Token}", plainToken);
        _logger.LogInformation("ACCEPT ENDPOINT: POST /api/v1/organizations/invites/{Token}/accept", plainToken);
        _logger.LogInformation("================================================");

        return Result.Success(plainToken);
    }

    private string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hashedBytes);
    }
}
