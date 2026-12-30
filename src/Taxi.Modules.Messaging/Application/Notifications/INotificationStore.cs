using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>The notifications of every person.</summary>
internal interface INotificationStore
{
    /// <summary>Whether an event has made a notification of a kind for a person.</summary>
    Task<bool> HasAsync(Guid eventId, Person person, string kind, CancellationToken cancellationToken);

    /// <summary>Stores it with the next save, which the inbox of the event makes.</summary>
    void Add(Notification notification);

    /// <summary>
    /// Takes the notification that is due since the longest time. No other server gets it before a moment, and nothing
    /// of the database stays open. When this server stops, it is due again at that moment.
    /// </summary>
    Task<Notification?> TakeNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken);

    /// <summary>Changes one notification as it is now, in one short transaction. One that is gone is left alone.</summary>
    Task ChangeAsync(Guid id, Action<Notification> change, CancellationToken cancellationToken);

    /// <summary>One part of the list of a person, the newest first, with one item more when there are more.</summary>
    Task<IReadOnlyList<Notification>> ListAsync(Person person, CursorRequest request, CancellationToken cancellationToken);

    /// <summary>An app of the person has these. Who had one already keeps his moment.</summary>
    Task ReceiveAsync(IReadOnlyCollection<Guid> ids, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Whether this notification stands in the list of the person.</summary>
    Task<bool> IsInListAsync(Person person, Guid id, CancellationToken cancellationToken);

    /// <summary>The person has read everything up to this notification. What he has read, an app has received.</summary>
    Task ReadUpToAsync(Person person, Guid upTo, DateTimeOffset now, CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(Person person, CancellationToken cancellationToken);

    /// <summary>Deletes every notification of a person at once, also one whose push is on its way.</summary>
    Task DeleteAllAsync(Person person, CancellationToken cancellationToken);

    /// <summary>Deletes what is older than a moment: the ones of the lists, or the rows of the offers.</summary>
    Task<int> DeleteBeforeAsync(bool isListed, DateTimeOffset moment, CancellationToken cancellationToken);
}

/// <summary>Whose list it is. A rider and a driver with one phone number are two persons here.</summary>
internal readonly record struct Person(AccountKind Kind, Guid AccountId)
{
    public static Person Of(Caller caller) => new(caller.Kind, caller.AccountId);
}
