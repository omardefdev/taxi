using System.Diagnostics;
using System.Text.Json;
using Taxi.Shared.Events;
using Taxi.Shared.Json;

namespace Taxi.Persistence.Events;

/// <summary>A row of the outbox: an event, and how far its delivery is.</summary>
internal sealed class OutboxEvent
{
    public Guid Id { get; private set; }

    public string Type { get; private set; } = "";

    public DateTimeOffset OccurredAt { get; private set; }

    public string OrderingKey { get; private set; } = "";

    public long Sequence { get; private set; }

    /// <summary>The place among the events that one save stored with the same sequence.</summary>
    public int Ordinal { get; private set; }

    /// <summary>The body as JSON.</summary>
    public string Body { get; private set; } = "";

    /// <summary>The trace of the request that caused the event. The handlers continue it.</summary>
    public string? TraceParent { get; private set; }

    /// <summary>The handlers that are done. After a failure of another one they are not called again.</summary>
    public List<string> CompletedHandlers { get; private set; } = [];

    /// <summary>How often the delivery failed.</summary>
    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>The handler that failed last, and the type of its exception. The message could hold personal data.</summary>
    public string? LastError { get; private set; }

    public DateTimeOffset? HandledAt { get; private set; }

    /// <summary>When the last attempt failed. A person decides what happens with a parked event.</summary>
    public DateTimeOffset? ParkedAt { get; private set; }

    /// <summary>Nothing has tried to deliver it. Not a column.</summary>
    public bool IsNew => HandledAt is null && Attempts == 0;

    public static OutboxEvent Create(
        string type, string body, string orderingKey, long sequence, int ordinal, DateTimeOffset now) => new()
        {
            Id = Guid.CreateVersion7(now),
            Type = type,
            OccurredAt = now,
            OrderingKey = orderingKey,
            Sequence = sequence,
            Ordinal = ordinal,
            Body = body,
            TraceParent = Activity.Current?.Id,
            NextAttemptAt = now,
        };

    public T Read<T>() =>
        JsonSerializer.Deserialize<T>(Body, JsonRules.Options) ?? throw new JsonException($"The event {Id} has no body.");

    public EventEnvelope<T> ToEnvelope<T>()
        where T : IDomainEvent => new(
            Id,
            Type,
            EventName.Parse(Type).Version,
            OccurredAt,
            OrderingKey,
            Sequence,
            Read<T>());

    public void MarkHandled(DateTimeOffset now) => HandledAt = now;

    /// <summary>It comes again at that time, and the later events of its key wait for it.</summary>
    public void Postpone(DateTimeOffset until) => NextAttemptAt = until;

    /// <summary>Notes a failure. Returns true when it was the last attempt.</summary>
    public bool MarkFailed(string error, DateTimeOffset now, EventOptions options)
    {
        Attempts++;
        LastError = error;
        if (Attempts >= options.MaxAttempts)
        {
            ParkedAt = now;
            return true;
        }

        NextAttemptAt = now + options.PauseAfter(Attempts);
        return false;
    }
}

/// <summary>A row of the inbox: this handler of the module has handled this event.</summary>
internal sealed class InboxEvent
{
    public Guid EventId { get; init; }

    public required string Handler { get; init; }

    public DateTimeOffset HandledAt { get; init; }
}
