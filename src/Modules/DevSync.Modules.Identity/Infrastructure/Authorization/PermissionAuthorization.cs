using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;

namespace DevSync.Modules.Identity.Infrastructure.Authorization;

public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public PermissionRequirement(string permission)
    {
        Permission = permission;
    }
}

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IServiceProvider _serviceProvider;

    public PermissionAuthorizationHandler(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var currentUserProvider = scope.ServiceProvider.GetRequiredService<ICurrentUserProvider>();
        var tenantProvider = scope.ServiceProvider.GetRequiredService<ITenantProvider>();

        if (!currentUserProvider.IsAuthenticated || currentUserProvider.UserId == null)
        {
            return;
        }

        var userId = currentUserProvider.UserId.Value;
        var tenantId = tenantProvider.TenantId;

        if (tenantId == Guid.Empty)
        {
            return;
        }

        // Query: User Membership in active Organization -> Membership Roles -> Role Permissions
        var hasPermission = await dbContext.Memberships
            .Where(m => m.UserId == userId && m.OrganizationId == tenantId)
            .Join(dbContext.MembershipRoles,
                m => m.Id,
                mr => mr.MembershipId,
                (m, mr) => mr.RoleId)
            .Join(dbContext.RolePermissions,
                roleId => roleId,
                rp => rp.RoleId,
                (roleId, rp) => rp.PermissionId)
            .Join(dbContext.Permissions,
                permissionId => permissionId,
                p => p.Id,
                (permissionId, p) => p.Name)
            .AnyAsync(name => name == requirement.Permission);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}

public class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var policy = await base.GetPolicyAsync(policyName);
        if (policy != null)
        {
            return policy;
        }

        return new AuthorizationPolicyBuilder()
            .AddRequirements(new PermissionRequirement(policyName))
            .Build();
    }
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = false)]
public class HasPermissionAttribute : AuthorizeAttribute
{
    public HasPermissionAttribute(string permission) : base(permission)
    {
    }
}
