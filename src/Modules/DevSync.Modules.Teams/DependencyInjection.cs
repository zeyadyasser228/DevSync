using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using DevSync.Modules.Teams.Infrastructure;

namespace DevSync.Modules.Teams;

public static class DependencyInjection
{
    public static IServiceCollection AddTeamsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. SQL Server Database Context Configuration
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";

        services.AddDbContext<TeamsDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 2. CQRS Handlers & Validation Registration
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
