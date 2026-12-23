namespace Taxi.Shared.Realtime;

/// <summary>
/// The one way to send something over the realtime channel. The channel only makes a change arrive
/// sooner: whoever has no open connection gets nothing, and reads the state through REST. The module
/// Messaging implements it.
/// </summary>
public interface IRealtimeSender
{
    /// <summary>
    /// Sends a message that belongs to a change. It is stored with the next save of the module, so call it
    /// before the save, in the same scope. It arrives at least once, and the messages about one subject
    /// arrive in their order. An event that holds a secret is refused, because this way stores it.
    /// </summary>
    void SendWithChange<T>(RealtimeReceiver receiver, RealtimeSubject subject, T data)
        where T : IRealtimeEvent;

    /// <summary>
    /// Sends to the connections that are open now, and stores nothing. The message may be lost. It is the
    /// way for a value of which only the newest counts, such as a position, and for a secret.
    /// </summary>
    Task SendNowAsync<T>(RealtimeReceiver receiver, RealtimeSubject subject, T data, CancellationToken cancellationToken)
        where T : IRealtimeEvent;
}
