using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using DevSync.Shared.Kernel.Primitives;
using DevSync.Shared.Infrastructure.MultiTenancy;
using DevSync.Shared.Infrastructure.Security;
using DevSync.Shared.Infrastructure.Outbox;

namespace DevSync.Shared.Infrastructure.Database;

public abstract class BaseDbContext : DbContext
{
    private readonly ITenantProvider _tenantProvider;
    private readonly ICurrentUserProvider _currentUserProvider;

    protected BaseDbContext(
        DbContextOptions options,
        ITenantProvider tenantProvider,
        ICurrentUserProvider currentUserProvider)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _currentUserProvider = currentUserProvider;
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure OutboxMessage
        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("OutboxMessages", "shared");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Type).HasMaxLength(255).IsRequired();
            builder.Property(x => x.Content).IsRequired();
            builder.Property(x => x.OccurredOnUtc).IsRequired();
            builder.Property(x => x.ProcessedOnUtc).IsRequired(false);
            builder.Property(x => x.Error).IsRequired(false);
        });

        // Apply Multi-Tenancy and Soft Delete global query filters
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType);
            var isTenantScoped = typeof(IMustHaveTenant).IsAssignableFrom(entityType.ClrType);

            if (isSoftDeletable && isTenantScoped)
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(GetCombinedFilterExpression(entityType.ClrType));
            }
            else if (isSoftDeletable)
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(GetSoftDeleteFilterExpression(entityType.ClrType));
            }
            else if (isTenantScoped)
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(GetTenantFilterExpression(entityType.ClrType));
            }
        }
    }

    public Guid TenantId => _tenantProvider.TenantId;

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        OnBeforeSaving();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void OnBeforeSaving()
    {
        var entries = ChangeTracker.Entries();
        var utcNow = DateTime.UtcNow;
        var currentUserId = _currentUserProvider.UserId;

        foreach (var entry in entries)
        {
            // Handle Auditing
            if (entry.Entity is IAuditable auditable)
            {
                if (entry.State == EntityState.Added)
                {
                    auditable.CreatedAt = utcNow;
                    auditable.CreatedBy = currentUserId;
                }
                else if (entry.State == EntityState.Modified)
                {
                    auditable.UpdatedAt = utcNow;
                    auditable.UpdatedBy = currentUserId;
                }
            }

            // Handle Soft Delete
            if (entry.Entity is ISoftDeletable softDeletable && 
                entry.State == EntityState.Deleted && 
                entry.Entity.GetType().Name != "MemberSkill")
            {
                entry.State = EntityState.Modified;
                softDeletable.IsDeleted = true;
                softDeletable.DeletedAt = utcNow;
                softDeletable.DeletedBy = currentUserId;
            }

            // Handle Tenant mapping
            if (entry.Entity is IMustHaveTenant mustHaveTenant && entry.State == EntityState.Added)
            {
                if (mustHaveTenant.OrganizationId == Guid.Empty)
                {
                    mustHaveTenant.OrganizationId = _tenantProvider.TenantId;
                }
            }
        }

        // Convert Domain Events into Outbox Messages
        var aggregateRoots = ChangeTracker.Entries<AggregateRoot>()
            .Select(x => x.Entity)
            .Where(x => x.GetDomainEvents().Any())
            .ToList();

        foreach (var aggregateRoot in aggregateRoots)
        {
            var domainEvents = aggregateRoot.GetDomainEvents().ToList();
            aggregateRoot.ClearDomainEvents();

            foreach (var domainEvent in domainEvents)
            {
                var outboxMessage = new OutboxMessage
                {
                    Id = domainEvent.Id,
                    Type = domainEvent.GetType().FullName ?? domainEvent.GetType().Name,
                    Content = System.Text.Json.JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                    OccurredOnUtc = domainEvent.OccurredOnUtc
                };

                OutboxMessages.Add(outboxMessage);
            }
        }
    }

    private LambdaExpression GetSoftDeleteFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
        var notExpression = Expression.Not(property);
        return Expression.Lambda(notExpression, parameter);
    }

    private LambdaExpression GetTenantFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(IMustHaveTenant.OrganizationId));
        var tenantIdProperty = Expression.Property(Expression.Constant(this), nameof(TenantId));
        var equalExpression = Expression.Equal(property, tenantIdProperty);
        return Expression.Lambda(equalExpression, parameter);
    }

    private LambdaExpression GetCombinedFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");

        // !e.IsDeleted
        var isDeletedProperty = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
        var notDeletedExpression = Expression.Not(isDeletedProperty);

        // e.OrganizationId == TenantId
        var tenantIdProperty = Expression.Property(parameter, nameof(IMustHaveTenant.OrganizationId));
        var currentTenantIdProperty = Expression.Property(Expression.Constant(this), nameof(TenantId));
        var tenantEqualExpression = Expression.Equal(tenantIdProperty, currentTenantIdProperty);

        // !e.IsDeleted && e.OrganizationId == TenantId
        var combinedExpression = Expression.AndAlso(notDeletedExpression, tenantEqualExpression);

        return Expression.Lambda(combinedExpression, parameter);
    }
}
