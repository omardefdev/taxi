using Microsoft.EntityFrameworkCore;

namespace Taxi.Persistence.Events;

/// <summary>The tables of a module that publishes or handles events.</summary>
public static class EventTables
{
    internal const string Outbox = "outbox_events";
    internal const string Inbox = "inbox_events";

    private const string Waiting = "handled_at IS NULL AND parked_at IS NULL";

    /// <summary>
    /// Adds the outbox and the inbox to the schema of the module. Call it in <c>ConfigureModel</c>.
    /// The dispatcher then serves the module, and nothing else has to be registered.
    /// </summary>
    public static ModelBuilder MapEvents(this ModelBuilder modelBuilder)
    {
        modelBuilder.MapOutbox();
        modelBuilder.Entity<InboxEvent>(inbox =>
        {
            inbox.ToTable(Inbox);
            inbox.HasKey(received => new { received.EventId, received.Handler });
        });
        return modelBuilder;
    }

    /// <summary>Adds the outbox alone, for a module whose handlers write nothing.</summary>
    public static ModelBuilder MapOutbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxEvent>(outbox =>
        {
            outbox.ToTable(Outbox);
            outbox.Property(stored => stored.Body).HasColumnType("jsonb");
            outbox.HasIndex(stored => new { stored.OrderingKey, stored.Sequence, stored.Ordinal, stored.Id }).HasFilter(Waiting);
            outbox.HasIndex(stored => stored.NextAttemptAt).HasFilter(Waiting);
        });
        return modelBuilder;
    }

    /// <summary>Whether the module of this context publishes events.</summary>
    internal static bool HasEvents(this DbContext context) => context.Model.FindEntityType(typeof(OutboxEvent)) is not null;

    /// <summary>Whether the module of this context has handlers that write.</summary>
    internal static bool HasInbox(this DbContext context) => context.Model.FindEntityType(typeof(InboxEvent)) is not null;
}
