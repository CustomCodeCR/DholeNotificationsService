using CustomCodeFramework.Messaging.Inbox;
using CustomCodeFramework.Messaging.Outbox;
using CustomCodeFramework.Postgres.EntityFramework.Configurations;
using CustomCodeFramework.Postgres.EntityFramework.DbContexts;
using Dhole.Notifications.Domain.Notifications.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Dhole.Notifications.Persistence.Messaging;

namespace Dhole.Notifications.Persistence.DbContexts;

public sealed class ServiceDbContext(DbContextOptions<ServiceDbContext> options,
    IConfiguration? realtimeConfiguration = null) : AppDbContextBase(options)
{
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<NotificationMessage> NotificationMessages => Set<NotificationMessage>();
    public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();
    public DbSet<NotificationDeliveryAttempt> NotificationDeliveryAttempts => Set<NotificationDeliveryAttempt>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AppendAnalyticsChanges();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        AppendAnalyticsChanges();
        return base.SaveChanges();
    }

    private void AppendAnalyticsChanges()
    {
        if (!AnalyticsChange.IsEnabled(realtimeConfiguration)) return;
        ChangeTracker.DetectChanges();
        var changes = new Dictionary<Guid,string>();
        var entries = ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        foreach (var entry in entries)
            if (entry.Entity is NotificationMessage message && message.Id != Guid.Empty)
                changes[message.Id] = entry.State == EntityState.Deleted || message.IsDeleted
                    ? "deleted" : entry.State == EntityState.Added ? "created" : "updated";
        foreach (var entry in entries)
            if (entry.Entity is NotificationDeliveryAttempt attempt && attempt.NotificationMessageId != Guid.Empty)
                changes.TryAdd(attempt.NotificationMessageId,"updated");
        foreach (var (id,action) in changes)
            OutboxMessages.Add(AnalyticsChange.Create(id,action,DateTimeOffset.UtcNow));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("notifications");
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServiceDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.Entity<OutboxMessage>().ToTable("outbox_messages");
        modelBuilder.Entity<InboxMessage>().ToTable("inbox_messages");
    }
}
