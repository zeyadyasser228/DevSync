namespace DevSync.Shared.Infrastructure.MultiTenancy;

public class TenantProvider : ITenantProvider, ITenantSetter
{
    public Guid TenantId { get; private set; } = Guid.Empty;

    public void SetTenantId(Guid tenantId)
    {
        TenantId = tenantId;
    }
}
