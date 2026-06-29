using Microsoft.EntityFrameworkCore;

namespace DevSync.Shared.Infrastructure.Outbox;

public class OutboxDbContext : DbContext
{
    public OutboxDbContext(DbContextOptions<OutboxDbContext> options) : base(options)
    {
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
    }
}
