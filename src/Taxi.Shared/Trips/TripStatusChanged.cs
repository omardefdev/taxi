using Taxi.Shared.Realtime;

namespace Taxi.Shared.Trips;

/// <summary>
/// A trip has another state. It goes to the rider, and to the driver who holds the trip after the step. An app
/// reads the trip then: the envelope names it, with the sequence that the answer has too.
/// </summary>
/// <param name="State">The new state.</param>
public sealed record TripStatusChanged(TripState State) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Trips, "TripStatusChanged", Version: 1, RealtimeHubs.BothApps);
}
