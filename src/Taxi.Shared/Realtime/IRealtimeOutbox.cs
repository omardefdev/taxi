namespace Taxi.Shared.Realtime;

/// <summary>
/// Keeps a message for the channel until the change is saved. Only the sender of the module Messaging
/// calls it: a module that has something to say uses <see cref="IRealtimeSender"/>.
/// </summary>
public interface IRealtimeOutbox
{
    /// <summary>Stores the message with the next save of a module.</summary>
    /// <param name="module">One of <see cref="ModuleNames"/>.</param>
    /// <param name="message">The message.</param>
    /// <param name="orderingKey">Messages with the same key are delivered one after the other.</param>
    void Add(string module, RealtimeMessage message, string orderingKey);
}
