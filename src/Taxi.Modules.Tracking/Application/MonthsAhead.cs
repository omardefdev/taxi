using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Application;

/// <summary>Makes the partitions of the points.</summary>
internal interface IPointMonths
{
    /// <summary>
    /// Makes the partition of a month, and moves the points into it that came before it. It waits two seconds for a lock
    /// at most and fails then, and everything stays as it was.
    /// </summary>
    /// <returns>False when the month has its partition already.</returns>
    Task<bool> AddAsync(PointMonth month, CancellationToken cancellationToken);
}

/// <summary>
/// One round that keeps the months of the points ahead (PLAN-21 section 3.11): this month and the two after it have their
/// partition. A point of any other month is stored too, in <c>location_pings_elsewhere</c>. So nothing fails when this
/// round does not run for a long time.
/// </summary>
internal sealed class MonthsAhead(IPointMonths months, TimeProvider clock)
{
    private const int Ahead = 2;

    /// <returns>How many partitions this round made.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var (now, made) = (PointMonth.Of(clock.GetUtcNow()), 0);
        for (var number = 0; number <= Ahead; number++)
        {
            made += await months.AddAsync(now.Next(number), cancellationToken) ? 1 : 0;
        }

        return made;
    }
}
