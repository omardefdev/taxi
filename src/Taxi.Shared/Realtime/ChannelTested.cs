namespace Taxi.Shared.Realtime;

/// <summary>Somebody tried the channel. It proves the way, and a client does nothing with it.</summary>
/// <param name="Note">Tells one test from another.</param>
public sealed record ChannelTested(string Note) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Messaging, "ChannelTested", Version: 1, RealtimeHubs.All);
}

/// <summary>Sends <see cref="ChannelTested"/> as a module would. The command <c>send-test-event</c> uses it.</summary>
public interface IChannelTest
{
    /// <summary>Stores the message. The server that runs delivers it.</summary>
    Task SendAsync(RealtimeReceiver receiver, string note, CancellationToken cancellationToken);
}
