using Taxi.Shared.Primitives;
using Taxi.Shared.Realtime;

namespace Taxi.Shared.Tracking;

/// <summary>
/// The driver of a trip is at a new place. It goes to the rider of that trip alone, while he may see the driver, and it
/// is stored nowhere. The <c>sequence</c> of its envelope is <see cref="At"/> in microseconds since 1970, and not a
/// version of the trip. It is no record, because a record writes itself into every log line that names it.
/// </summary>
public sealed class DriverLocationUpdated : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } =
        new(ModuleNames.Tracking, "DriverLocationUpdated", Version: 1, RealtimeHubs.Rider);

    public required GeoPoint Place { get; init; }

    /// <summary>Clockwise from north, or null when the phone did not say it.</summary>
    public double? DirectionDegrees { get; init; }

    /// <summary>The moment that counts for the place, by the clock of the server.</summary>
    public required DateTimeOffset At { get; init; }
}
