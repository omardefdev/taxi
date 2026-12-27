namespace Taxi.Shared.Realtime;

/// <summary>
/// The connection receives everything from now on. The server sends it to each connection that opens, and to no
/// other one. A client counts its connection as open when it has this event, and reads the state through REST
/// after it: whatever changed before is in that state.
/// </summary>
public sealed record ChannelOpened : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Messaging, "ChannelOpened", Version: 1, RealtimeHubs.All);
}
