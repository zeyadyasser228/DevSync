using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using DevSync.Modules.Organizations.Infrastructure;
using DevSync.Modules.Organizations.Infrastructure.Services;
using DevSync.Shared.Kernel.Abstractions;

namespace DevSync.Modules.Organizations;

public static class DependencyInjection
{
    public static IServiceCollection AddOrganizationsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. SQL Server Database context mapping
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";

        services.AddDbContext<OrganizationsDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 2. Subscription limit checker
        services.AddScoped<ISubscriptionLimitChecker, SubscriptionLimitChecker>();

        // 3. CQRS assembly handlers and validation rules
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
