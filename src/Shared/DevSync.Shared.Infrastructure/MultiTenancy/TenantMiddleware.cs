using Microsoft.AspNetCore.Http;

namespace DevSync.Shared.Infrastructure.MultiTenancy;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantSetter tenantSetter)
    {
        // 1. Try to resolve from HTTP Header
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader) &&
            Guid.TryParse(tenantHeader, out var tenantIdFromHeader))
        {
            tenantSetter.SetTenantId(tenantIdFromHeader);
        }
        // 2. Try to resolve from User Claims (JWT)
        else if (context.User.Identity?.IsAuthenticated == true)
        {
            var orgClaim = context.User.FindFirst("org_id")?.Value;
            if (Guid.TryParse(orgClaim, out var tenantIdFromClaim))
            {
                tenantSetter.SetTenantId(tenantIdFromClaim);
            }
        }

        await _next(context);
    }
}
