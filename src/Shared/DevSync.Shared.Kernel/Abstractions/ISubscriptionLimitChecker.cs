using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Shared.Kernel.Abstractions;

public interface ISubscriptionLimitChecker
{
    Task<Result> ValidateMemberLimitAsync(
        Guid organizationId,
        int currentMemberCount,
        CancellationToken cancellationToken = default);

    Task<Result> ValidateProjectLimitAsync(
        Guid organizationId,
        int currentProjectCount,
        CancellationToken cancellationToken = default);

    Task<Result> ValidateGitHubRepoLimitAsync(
        Guid organizationId,
        int currentRepoCount,
        CancellationToken cancellationToken = default);

    Task<Result> ValidateAiFeatureEnabledAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
