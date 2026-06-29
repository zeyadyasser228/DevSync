using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using DevSync.Modules.Identity.Infrastructure;
using DevSync.Modules.Identity.Infrastructure.Authorization;
using DevSync.Modules.Identity.Infrastructure.Services;

namespace DevSync.Modules.Identity;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. SQL Server DbContext
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(connectionString));

        // 2. Cryptographic and OAuth Services
        services.AddScoped<IPasswordHasher, PasswordHasherImpl>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<DevSync.Shared.Kernel.Abstractions.IMembershipQueryService, MembershipQueryService>();
        services.AddScoped<DevSync.Shared.Kernel.Abstractions.IUserQueryService, UserQueryService>();
        services.AddHttpClient<IGitHubOAuthService, GitHubOAuthService>();

        // 3. Dynamic Authorization & RBAC
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // 4. CQRS / MediatR and Validation
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        // 5. Configure JWT Authentication
        var secret = configuration["JwtSettings:Secret"] ?? "DevSyncSuperSecretKey1234567890SignatureTokenKey!!!";
        var issuer = configuration["JwtSettings:Issuer"] ?? "DevSync.API";
        var audience = configuration["JwtSettings:Audience"] ?? "DevSync.App";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
              };
          });

        return services;
    }
}
