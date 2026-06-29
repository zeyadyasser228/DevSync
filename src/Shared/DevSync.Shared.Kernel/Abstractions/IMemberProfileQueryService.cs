namespace DevSync.Shared.Kernel.Abstractions;

public interface IMemberProfileQueryService
{
    Task<bool> IsMemberActiveAsync(Guid memberId, Guid organizationId, CancellationToken cancellationToken = default);
}
