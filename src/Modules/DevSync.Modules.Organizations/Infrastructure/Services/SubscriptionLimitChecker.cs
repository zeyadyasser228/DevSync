using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Abstractions;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Organizations.Domain;

namespace DevSync.Modules.Organizations.Infrastructure.Services;

public class SubscriptionLimitChecker : ISubscriptionLimitChecker
{
    private readonly OrganizationsDbContext _dbContext;

    public SubscriptionLimitChecker(OrganizationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private async Task<Result<SubscriptionPlan>> GetPlanAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var org = await _dbContext.Organizations
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

        if (org == null)
        {
            return Result.Failure<SubscriptionPlan>(new Error("Subscription.OrganizationNotFound", "Organization not found."));
        }

        var plan = await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == org.SubscriptionPlanId, cancellationToken);

        if (plan == null)
        {
            return Result.Failure<SubscriptionPlan>(new Error("Subscription.PlanNotFound", "Subscription plan not found."));
        }

        return Result.Success(plan);
    }

    public async Task<Result> ValidateMemberLimitAsync(
        Guid organizationId,
        int currentMemberCount,
        CancellationToken cancellationToken = default)
    {
        var planResult = await GetPlanAsync(organizationId, cancellationToken);
        if (planResult.IsFailure) return planResult;

        var plan = planResult.Value;
        if (currentMemberCount >= plan.MaxMembers)
        {
            return Result.Failure(new Error(
                "Subscription.LimitReached",
                $"The organization has reached the maximum member limit of {plan.MaxMembers} allowed by the {plan.Name} plan."));
        }

        return Result.Success();
    }

    public async Task<Result> ValidateProjectLimitAsync(
        Guid organizationId,
        int currentProjectCount,
        CancellationToken cancellationToken = default)
    {
        var planResult = await GetPlanAsync(organizationId, cancellationToken);
        if (planResult.IsFailure) return planResult;

        var plan = planResult.Value;
        if (currentProjectCount >= plan.MaxProjects)
        {
            return Result.Failure(new Error(
                "Subscription.LimitReached",
                $"The organization has reached the maximum project limit of {plan.MaxProjects} allowed by the {plan.Name} plan."));
        }

        return Result.Success();
    }

    public async Task<Result> ValidateGitHubRepoLimitAsync(
        Guid organizationId,
        int currentRepoCount,
        CancellationToken cancellationToken = default)
    {
        var planResult = await GetPlanAsync(organizationId, cancellationToken);
        if (planResult.IsFailure) return planResult;

        var plan = planResult.Value;
        if (currentRepoCount >= plan.MaxGitHubRepos)
        {
            return Result.Failure(new Error(
                "Subscription.LimitReached",
                $"The organization has reached the maximum GitHub repository limit of {plan.MaxGitHubRepos} allowed by the {plan.Name} plan."));
        }

        return Result.Success();
    }

    public async Task<Result> ValidateAiFeatureEnabledAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var planResult = await GetPlanAsync(organizationId, cancellationToken);
        if (planResult.IsFailure) return planResult;

        var plan = planResult.Value;
        if (!plan.AiFeaturesEnabled)
        {
            return Result.Failure(new Error(
                "Subscription.FeatureDisabled",
                $"AI features are disabled on the {plan.Name} plan. Please upgrade to Pro or Enterprise."));
        }

        return Result.Success();
    }
}
