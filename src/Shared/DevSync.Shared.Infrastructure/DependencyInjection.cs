using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.Outbox;
using DevSync.Shared.Infrastructure.Caching;

namespace DevSync.Shared.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. HTTP Context & Security Accessors
        services.AddHttpContextAccessor();
        services.AddScoped<TenantProvider>();
        services.AddScoped<ITenantProvider>(sp => sp.GetRequiredService<TenantProvider>());
        services.AddScoped<ITenantSetter>(sp => sp.GetRequiredService<TenantProvider>());
        services.AddScoped<ICurrentUserProvider, CurrentUserProvider>();

        // 2. Outbox Database Context (SQL Server)
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";

        services.AddDbContext<OutboxDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 3. Outbox Publisher Background Service
        services.AddHostedService<OutboxProcessor>();

        // 4. Cache Registration (Redis with In-Memory fallback)
        var redisConnectionString = configuration.GetConnectionString("RedisConnection");
        if (!string.IsNullOrEmpty(redisConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
            });
            services.AddSingleton<ICacheService, RedisCacheService>();
        }
        else
        {
            services.AddMemoryCache();
            services.AddSingleton<ICacheService, InMemoryCacheService>();
        }

        // 5. SignalR Services
        services.AddSignalR();

        return services;
    }
}
