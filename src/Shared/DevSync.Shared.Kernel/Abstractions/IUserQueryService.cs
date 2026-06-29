namespace DevSync.Shared.Kernel.Abstractions;

public record UserDto(Guid Id, string Email, string FullName);

public interface IUserQueryService
{
    Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<UserDto>> GetUsersByIdsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
}
