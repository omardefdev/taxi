using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Messaging;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>What begins a notification. It is no record, because its values can name a person.</summary>
internal sealed class Beginning
{
    public required Guid AccountId { get; init; }

    public required Guid EventId { get; init; }

    /// <summary>The moment of the event.</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    public Guid? TripId { get; init; }

    /// <summary>An offer has its card in place of a notification in the list.</summary>
    public (Guid Id, DateTimeOffset Deadline)? Offer { get; init; }

    /// <summary>What the server knows of the values of the kind. A part of the text without its value is left out.</summary>
    public IReadOnlyDictionary<string, LocalizedText> Values { get; init; } = new Dictionary<string, LocalizedText>();

    /// <summary>The beginning that an event gives.</summary>
    public static Beginning Of<T>(
        EventEnvelope<T> envelope, Guid accountId, Guid? tripId, params (string Name, LocalizedText? Value)[] values)
        where T : IDomainEvent => new()
        {
            AccountId = accountId,
            EventId = envelope.EventId,
            OccurredAt = envelope.OccurredAt,
            TripId = tripId,
            Values = Known(values),
        };

    /// <summary>The values that are known.</summary>
    public static IReadOnlyDictionary<string, LocalizedText> Known(params (string Name, LocalizedText? Value)[] values) =>
        values.Where(value => value.Value is not null).ToDictionary(value => value.Name, value => value.Value!, StringComparer.Ordinal);
}

/// <summary>
/// Begins a notification: its row with both texts, the moment of its push, and the message for the open apps. All of it
/// is stored with one save, and the event counts as handled with the same one (PLAN-19 section 3.2).
/// </summary>
internal sealed class NotificationStart(
    INotificationStore store, NotificationTexts texts, ISettings settings, IRealtimeSender channel, TimeProvider clock)
{
    /// <summary>So long after its event a push can still be of use. The push of an offer ends with the offer.</summary>
    public static readonly TimeSpan PushLife = TimeSpan.FromHours(1);

    public async Task BeginAsync(NotificationKind kind, Beginning beginning, CancellationToken cancellationToken)
    {
        var person = new Person(kind.Reader == NotificationReader.Driver ? AccountKind.Driver : AccountKind.Rider, beginning.AccountId);
        if (await store.HasAsync(beginning.EventId, person, kind.Key, cancellationToken))
        {
            // The inbox keeps an event for some weeks. After that the table still knows it, and a handler never fails.
            return;
        }

        var now = clock.GetUtcNow();
        var read = await texts.ReadAsync(kind, cancellationToken);
        var text = read.Fill(beginning.Values);
        var push = PushTextOf(kind, read, beginning.Values);
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(now),
            AccountKind = person.Kind,
            AccountId = person.AccountId,
            Kind = kind.Key,
            EventId = beginning.EventId,
            TripId = beginning.TripId,
            OfferId = beginning.Offer?.Id,
            IsListed = kind.IsListed,
            TextArabic = text.Arabic,
            TextEnglish = text.English,
            PushArabic = push?.Arabic,
            PushEnglish = push?.English,
            OccurredAt = beginning.OccurredAt,
            CreatedAt = now,
            PushEndsAt = kind.GoesByPush ? beginning.Offer?.Deadline ?? beginning.OccurredAt + PushLife : null,
        };
        if (kind.GoesByPush)
        {
            notification.WaitForPush(await DueAsync(kind, beginning, now, cancellationToken));
        }

        store.Add(notification);
        if (kind.IsListed && kind.Ways.HasFlag(NotificationWays.Channel))
        {
            channel.SendWithChange(
                person.Kind == AccountKind.Driver ? RealtimeReceiver.Driver(person.AccountId) : RealtimeReceiver.Rider(person.AccountId),
                RealtimeSubject.Record("notification", notification.Id, 1),
                new NotificationCreated(notification.Id, notification.Kind, notification.TripId));
        }
    }

    /// <summary>
    /// An app that is silent hears nothing, so there is nothing to wait for then. The time of an offer runs since it was
    /// sent, and any other notification reaches the apps only now.
    /// </summary>
    private async Task<DateTimeOffset> DueAsync(
        NotificationKind kind, Beginning beginning, DateTimeOffset now, CancellationToken cancellationToken) =>
        kind.Ways.HasFlag(NotificationWays.Channel)
            ? (beginning.Offer is null ? now : beginning.OccurredAt)
                .AddSeconds(await settings.GetAsync(MessagingSettings.PushDelaySeconds, cancellationToken))
            : now;

    /// <summary>The text without the parts that name a person, or null when it is the one of the list.</summary>
    private static LocalizedText? PushTextOf(NotificationKind kind, KindTexts read, IReadOnlyDictionary<string, LocalizedText> values)
    {
        var shown = kind.WithoutPerson(values);
        return kind.GoesByPush && shown.Count < values.Count ? read.Fill(shown) : null;
    }
}
