using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Messaging.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>The tables of the schema <c>messaging</c>: the notifications, the texts of staff, the outbox and the inbox.</summary>
internal sealed class MessagingDbContext(DbContextOptions<MessagingDbContext> options)
    : ModuleDbContext(options, ModuleNames.Messaging)
{
    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<NotificationText> NotificationTexts => Set<NotificationText>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notification>(notifications =>
        {
            // An event makes one notification of a kind for a person, also when the inbox forgot it.
            notifications.HasIndex(row => new { row.EventId, row.AccountKind, row.AccountId, row.Kind }).IsUnique();
            // For the list of a person, the newest first. The identifier grows with the time.
            notifications.HasIndex(row => new { row.AccountId, row.AccountKind, row.Id }).HasFilter("is_listed");
            // For the number of the unread ones.
            notifications.HasIndex(row => new { row.AccountId, row.AccountKind }).HasFilter("is_listed AND read_at IS NULL");
            // For the round.
            notifications.HasIndex(row => row.DueAt).HasFilter("due_at IS NOT NULL");
            // For the removal.
            notifications.HasIndex(row => row.CreatedAt);
            notifications.Ignore(row => row.Text);
            notifications.Ignore(row => row.PushText);
        });
        modelBuilder.Entity<NotificationText>().HasKey(text => text.Kind);
        modelBuilder.MapEvents();
    }
}
