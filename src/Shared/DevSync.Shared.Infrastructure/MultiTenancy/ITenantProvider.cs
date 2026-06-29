namespace DevSync.Shared.Infrastructure.MultiTenancy;

public interface ITenantProvider
{
    Guid TenantId { get; }
}

public interface ITenantSetter
{
    void SetTenantId(Guid tenantId);
}
