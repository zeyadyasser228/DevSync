using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using DevSync.Modules.Members.Infrastructure;

namespace DevSync.Modules.Members;

public static class DependencyInjection
{
    public static IServiceCollection AddMembersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. SQL Server Database Context Configuration
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";

        services.AddDbContext<MembersDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 2. Member Profile Services
        services.AddScoped<DevSync.Shared.Kernel.Abstractions.IMemberProfileQueryService, DevSync.Modules.Members.Infrastructure.Services.MemberProfileQueryService>();

        // 3. CQRS Handlers & Validation Registration
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
