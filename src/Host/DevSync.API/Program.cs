using Serilog;
using Microsoft.OpenApi.Models;
using DevSync.Shared.Infrastructure;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Outbox;
using DevSync.Modules.Identity;
using DevSync.Modules.Organizations;
using DevSync.Modules.Members;
using DevSync.Modules.Teams;
using DevSync.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1. Setup Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting DevSync Web API host...");

    // 2. Add Shared Infrastructure & Modules
    builder.Services.AddSharedInfrastructure(builder.Configuration);
    builder.Services.AddIdentityModule(builder.Configuration);
    builder.Services.AddOrganizationsModule(builder.Configuration);
    builder.Services.AddMembersModule(builder.Configuration);
    builder.Services.AddTeamsModule(builder.Configuration);

    // 3. Configure Controllers and JSON Formatting
    builder.Services.AddControllers();

    // 4. Configure Swagger
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "DevSync API", Version = "v1" });

        // Swagger JWT Authorization Configuration
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    },
                    Scheme = "oauth2",
                    Name = "Bearer",
                    In = ParameterLocation.Header
                },
                new List<string>()
            }
        });
    });

    // 5. Configure Health Checks
    var sqlConnectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                              "Server=localhost;Database=DevSync;User Id=sa;Password=DevSyncPassword123!;TrustServerCertificate=True;";
    var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection");

    var healthCheckBuilder = builder.Services.AddHealthChecks()
        .AddDbContextCheck<OutboxDbContext>(name: "SQL Server Database");

    if (!string.IsNullOrEmpty(redisConnectionString))
    {
        healthCheckBuilder.AddRedis(redisConnectionString, name: "Redis Cache");
    }

    var app = builder.Build();

    // 6. Configure Pipeline Middleware
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "DevSync API v1"));
    }

    app.UseHttpsRedirection();

    // Authentication & Authorization (Placeholder - active in next phase)
    app.UseAuthentication();
    app.UseAuthorization();

    // Multi-Tenancy Resolution
    app.UseMiddleware<TenantMiddleware>();

    // 7. Map Endpoints
    app.MapControllers();
    app.MapHealthChecks("/health");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
