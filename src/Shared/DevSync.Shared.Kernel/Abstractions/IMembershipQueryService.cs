namespace DevSync.Shared.Kernel.Abstractions;

public interface IMembershipQueryService
{
    Task<int> GetMemberCountAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> IsMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> IsEmailMemberAsync(string email, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Guid?> GetUserIdForMembershipAsync(Guid membershipId, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetOrganizationIdsForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetUserIdsForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task RemoveMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}
