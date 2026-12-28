namespace Taxi.Shared.Tracking;

/// <summary>Says what arrived of the locations of a driver. It never tells a place.</summary>
public interface ILocationReports
{
    /// <summary>Looks at the points that were measured from one time to before another.</summary>
    /// <param name="driverId">The account of the driver.</param>
    /// <param name="from">The first moment of the span.</param>
    /// <param name="to">The end of the span, which is no part of it.</param>
    /// <param name="interval">One point is expected in each interval. Null means the interval of a trip in the settings.</param>
    /// <param name="cancellationToken">Ends the reading.</param>
    Task<LocationReport> CreateAsync(
        Guid driverId, DateTimeOffset from, DateTimeOffset to, TimeSpan? interval, CancellationToken cancellationToken);
}

/// <summary>What arrived of one driver in a span of time.</summary>
/// <param name="Interval">The interval that the report expects.</param>
/// <param name="Points">The points that arrived.</param>
/// <param name="Expected">The whole intervals of the span.</param>
/// <param name="Mocks">The points that the phone calls mock locations.</param>
/// <param name="Verdicts">How many points have each verdict of the server, also the ones that no point has.</param>
/// <param name="Gaps">The times without a point that are longer than one and a half intervals, in their order.</param>
/// <param name="Delay">From the measurement to the arrival, or null without a point.</param>
public sealed record LocationReport(
    TimeSpan Interval,
    int Points,
    int Expected,
    int Mocks,
    IReadOnlyList<LocationVerdict> Verdicts,
    IReadOnlyList<LocationGap> Gaps,
    LocationDelay? Delay);

/// <summary>How many points the server said this of: <c>Accepted</c>, or the check that a point failed.</summary>
public sealed record LocationVerdict(string Name, int Points);

/// <summary>A time without a point: between two points, or between a point and an end of the span.</summary>
public sealed record LocationGap(DateTimeOffset From, DateTimeOffset To)
{
    public TimeSpan Length => To - From;
}

/// <summary>
/// The time from the measurement to the arrival. The first is read from the clock of the phone and the
/// second from the clock of the server, so a wrong clock shows here too.
/// </summary>
/// <param name="Shortest">The shortest one.</param>
/// <param name="Middle">Half of the points took no longer.</param>
/// <param name="Most">95 of 100 points took no longer.</param>
/// <param name="Longest">The longest one.</param>
public sealed record LocationDelay(TimeSpan Shortest, TimeSpan Middle, TimeSpan Most, TimeSpan Longest);
