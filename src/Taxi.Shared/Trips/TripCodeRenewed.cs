using Taxi.Shared.Realtime;

namespace Taxi.Shared.Trips;

/// <summary>
/// Staff issued a new trip code, and the state is as it was. It goes to the rider and to the driver, and it holds nothing:
/// the envelope names the trip, and both apps read it again.
/// </summary>
public sealed record TripCodeRenewed : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Trips, "TripCodeRenewed", Version: 1, RealtimeHubs.BothApps);
}
