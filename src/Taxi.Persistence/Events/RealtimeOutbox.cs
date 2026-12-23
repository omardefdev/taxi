using System.Text.Json;
using Taxi.Shared.Json;
using Taxi.Shared.Realtime;

namespace Taxi.Persistence.Events;

/// <summary>
/// Stores a message for the realtime channel as the event <c>&lt;module&gt;.realtime_message.sent.v1</c>
/// in the outbox of the module that changes something. The module Messaging gives it to the hub.
/// </summary>
internal sealed class RealtimeOutbox(Outboxes outboxes) : IRealtimeOutbox
{
    /// <param name="module">One of <see cref="Taxi.Shared.ModuleNames"/>.</param>
    public static string EventOf(string module) => $"{ModuleSchema.Of(module)}.realtime_message.sent.v1";

    /// <inheritdoc />
    public void Add(string module, RealtimeMessage message, string orderingKey) => outboxes.Add(
        EventOf(module), JsonSerializer.Serialize(message, JsonRules.Options), orderingKey, message.Sequence);
}
