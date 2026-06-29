namespace DevSync.Shared.Infrastructure.Security;

public interface ICurrentUserProvider
{
    Guid? UserId { get; }
    bool IsAuthenticated { get; }
}
