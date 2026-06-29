using FluentValidation;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.CQRS;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Modules.Organizations.Domain;
using DevSync.Modules.Organizations.Infrastructure;

namespace DevSync.Modules.Organizations.Application.CreateOrganization;

public record CreateOrganizationCommand(string Name, Guid? SubscriptionPlanId) : ICommand<Guid>;

public class CreateOrganizationCommandValidator : AbstractValidator<CreateOrganizationCommand>
{
    public CreateOrganizationCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
    }
}

public class CreateOrganizationCommandHandler : ICommandHandler<CreateOrganizationCommand, Guid>
{
    private readonly OrganizationsDbContext _dbContext;
    private readonly ICurrentUserProvider _currentUserProvider;

    public CreateOrganizationCommandHandler(
        OrganizationsDbContext dbContext,
        ICurrentUserProvider currentUserProvider)
    {
        _dbContext = dbContext;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<Result<Guid>> Handle(
        CreateOrganizationCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserProvider.UserId;
        if (userId == null)
        {
            return Result.Failure<Guid>(new Error("Organization.Unauthorized", "User is not authenticated."));
        }

        var planId = request.SubscriptionPlanId ?? SubscriptionPlan.FreePlanId;

        // Check if plan exists
        var planExists = await _dbContext.SubscriptionPlans.AnyAsync(p => p.Id == planId, cancellationToken);
        if (!planExists)
        {
            return Result.Failure<Guid>(new Error("Subscription.PlanNotFound", "The specified subscription plan does not exist."));
        }

        var organization = Organization.Create(request.Name, planId);
        var settings = OrganizationSettings.CreateDefault(organization.Id);

        _dbContext.Organizations.Add(organization);
        _dbContext.OrganizationSettings.Add(settings);

        // Raise domain event to automatically link owner membership in Identity module
        organization.RaiseCreatedEvent(userId.Value);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(organization.Id);
    }
}
