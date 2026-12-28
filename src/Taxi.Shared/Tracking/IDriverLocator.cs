using Taxi.Shared.Primitives;

namespace Taxi.Shared.Tracking;

/// <summary>
/// Finds drivers by their places. The places are those of persons: write them into no log, no event and no audit entry.
/// </summary>
public interface IDriverLocator
{
    /// <summary>
    /// The present drivers around a point, the nearest first. The fast store answers. While it is away, and for the time of
    /// a presence after it came, the stored points give the same answer.
    /// </summary>
    /// <param name="point">The middle.</param>
    /// <param name="withinMetres">The longest distance, as the crow flies.</param>
    /// <param name="most">So many drivers at most.</param>
    /// <param name="cancellationToken">Ends the question.</param>
    Task<IReadOnlyList<NearDriver>> FindPresentAsync(GeoPoint point, int withinMetres, int most, CancellationToken cancellationToken);

    /// <summary>
    /// Every driver whose newest place is not older than the given time, present or not. Only the fast store can say it,
    /// so the answer is null while the store is away: an empty list would say that nobody is there. The store keeps a
    /// place for 12 hours.
    /// </summary>
    Task<IReadOnlyList<LocatedDriver>?> ListAsync(TimeSpan oldest, CancellationToken cancellationToken);
}

/// <summary>A present driver near a point. It is no record, because a record writes itself into every log line that names it.</summary>
public sealed class NearDriver
{
    public required Guid DriverId { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>The distance to the point as the crow flies.</summary>
    public required double Metres { get; init; }
}

/// <summary>A driver with his newest place. It is no record, because a record writes itself into every log line that names it.</summary>
public sealed class LocatedDriver
{
    public required Guid DriverId { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts for the place, by the clock of the server.</summary>
    public required DateTimeOffset At { get; init; }

    public required bool IsPresent { get; init; }
}
