using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// What a track keeps of a point: the moment that counts to the millisecond, the place to six decimals, the verdict and
/// whether the phone called it a mock location. It is no record, because a record writes itself into every log line that
/// names it.
/// </summary>
internal sealed class TrackPoint
{
    private const double Millionths = 1e6;

    /// <summary>Its number among the points of its driver in its month, in the order of the measured times. A track keeps the order by it.</summary>
    public required int Ordinal { get; init; }

    public required DateTimeOffset CountsAt { get; init; }

    /// <summary>The latitude in millionths of a degree.</summary>
    public required int Lat { get; init; }

    /// <summary>The longitude in millionths of a degree.</summary>
    public required int Lng { get; init; }

    public required PointVerdict Verdict { get; init; }

    public required bool IsMock { get; init; }

    public GeoPoint Place => new(Lat / Millionths, Lng / Millionths);

    /// <summary>The hour of the moment that counts, by UTC.</summary>
    public DateTimeOffset Hour => HourOf(CountsAt);

    public static TrackPoint Of(LocationPing ping, int ordinal) => new()
    {
        Ordinal = ordinal,
        CountsAt = Moment.InMilliseconds(ping.CountsAt),
        Lat = InMillionths(ping.Place.Lat),
        Lng = InMillionths(ping.Place.Lng),
        Verdict = ping.Verdict,
        IsMock = ping.IsMock,
    };

    public static DateTimeOffset HourOf(DateTimeOffset moment) => new(moment.UtcTicks - (moment.UtcTicks % TimeSpan.TicksPerHour), TimeSpan.Zero);

    public bool IsSameAs(TrackPoint other) =>
        (Ordinal, CountsAt, Lat, Lng, Verdict, IsMock) == (other.Ordinal, other.CountsAt, other.Lat, other.Lng, other.Verdict, other.IsMock);

    private static int InMillionths(double degrees) => (int)Math.Round(degrees * Millionths);
}
