using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>
/// Does the work of the compaction in the database. A partition that has left <c>location_pings</c> stands under
/// <c>location_pings_leaving</c>, a table without rows of its own, until it is removed. So the catalog of the database says
/// how far a month came, and the reader of a trace finds its points at every moment.
/// </summary>
internal sealed class CompactionStore(TrackingDbContext context) : ICompactionStore
{
    private const string Turn = "tracking.compaction";

    /// <summary>One statement reads the drivers of a whole month.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);

    private bool _isOpen;

    /// <summary>The lock belongs to the session, and the session is this one connection until the turn is given back.</summary>
    public async Task<bool> TakeTurnAsync(CancellationToken cancellationToken)
    {
        if (!_isOpen)
        {
            context.Database.SetCommandTimeout(Patience);
            await context.Database.OpenConnectionAsync(cancellationToken);
            _isOpen = true;
        }

        return await FirstAsync(context.Database.SqlQuery<bool>($"SELECT pg_try_advisory_lock(hashtextextended({Turn}, 0)) AS value"), cancellationToken);
    }

    public async Task GiveTurnBackAsync()
    {
        if (_isOpen)
        {
            // The pool would keep the lock with the connection.
            await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock_all()", CancellationToken.None);
            await context.Database.CloseConnectionAsync();
            _isOpen = false;
        }
    }

    public Task CloseUnfinishedAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        context.CompactionRuns.Where(run => run.EndedAt == null).ExecuteUpdateAsync(
            run => run.SetProperty(row => row.EndedAt, now).SetProperty(row => row.Result, CompactionResult.Failed), cancellationToken);

    public async Task<IReadOnlyList<DueMonth>> DueMonthsAsync(DateTimeOffset before, CancellationToken cancellationToken)
    {
        var partitions = await context.Database.SqlQuery<MonthPartition>(
            $"""
            SELECT partition.relname::text AS name, parent.relname = 'location_pings' AS is_in_table
            FROM pg_inherits
                JOIN pg_class AS partition ON partition.oid = inhrelid
                JOIN pg_class AS parent ON parent.oid = inhparent
            WHERE inhparent IN ('tracking.location_pings'::regclass, 'tracking.location_pings_leaving'::regclass)
                AND partition.relname ~ '^location_pings_[0-9]+_[0-9]+$'
                AND NOT EXISTS (
                    SELECT 1 FROM tracking.compaction_runs AS run WHERE run.partition = partition.relname AND run.result = 'Differs')
            """).ToListAsync(cancellationToken);
        return
        [
            .. partitions
                .Select(partition => new DueMonth(PointMonth.OfPartition(partition.Name), partition.IsInTable))
                .Where(month => month.Month.End < before)
                .OrderBy(month => month.Month.First),
        ];
    }

    public async Task<IReadOnlyList<Guid>> DriversAsync(DueMonth month, CancellationToken cancellationToken) =>
        await PointsOf(month).Select(ping => ping.DriverId).Distinct().OrderBy(driver => driver).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationPing>> PointsAsync(DueMonth month, Guid driverId, CancellationToken cancellationToken) =>
        await PointsOf(month).Where(ping => ping.DriverId == driverId).OrderBy(ping => ping.MeasuredAt).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> DriversElsewhereAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        await Elsewhere(before).Select(ping => ping.DriverId).Distinct().OrderBy(driver => driver).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationPing>> PointsElsewhereAsync(Guid driverId, DateTimeOffset before, CancellationToken cancellationToken) =>
        await Elsewhere(before).Where(ping => ping.DriverId == driverId).OrderBy(ping => ping.MeasuredAt).ToListAsync(cancellationToken);

    public async Task<int> NextPartAsync(Guid driverId, CancellationToken cancellationToken) =>
        1 + (await context.LocationTracks.Where(track => track.DriverId == driverId).MaxAsync(track => (int?)track.Part, cancellationToken) ?? 0);

    public async Task<IReadOnlyList<LocationTrack>> TracksAsync(Guid driverId, PointMonth? month, int part, CancellationToken cancellationToken)
    {
        var tracks = context.LocationTracks.AsNoTracking().Where(track => track.DriverId == driverId && track.Part == part);
        if (month is { } one)
        {
            tracks = tracks.Where(track => track.Month == one.First);
        }

        return await tracks.ToListAsync(cancellationToken);
    }

    public async Task WriteAsync(IReadOnlyList<LocationTrack> tracks, CancellationToken cancellationToken)
    {
        var drivers = tracks.Select(track => track.DriverId).ToArray();
        var hours = tracks.Select(track => track.Hour).ToArray();
        var months = tracks.Select(track => track.Month).ToArray();
        var parts = tracks.Select(track => track.Part).ToArray();
        var counts = tracks.Select(track => track.PointCount).ToArray();
        var points = tracks.Select(track => track.Points).ToArray();
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tracking.location_tracks (driver_id, hour, month, part, point_count, points)
            SELECT * FROM unnest({drivers}, {hours}, {months}, {parts}, {counts}, {points})
            ON CONFLICT (driver_id, hour, month, part) DO UPDATE SET point_count = EXCLUDED.point_count, points = EXCLUDED.points
            """,
            cancellationToken);
    }

    public Task LeaveAsync(PointMonth month, CancellationToken cancellationToken) => ChangeAsync(
        $"""
        ALTER TABLE tracking.location_pings DETACH PARTITION tracking.{month.Partition};
        ALTER TABLE tracking.{month.Partition} INHERIT tracking.location_pings_leaving;
        """,
        null,
        cancellationToken);

    public Task RemoveAsync(PointMonth month, CompactionRun run, CancellationToken cancellationToken) =>
        ChangeAsync($"DROP TABLE tracking.{month.Partition};", run, cancellationToken);

    public Task<int> RemoveElsewhereAsync(IReadOnlyList<LocationPing> pings, CancellationToken cancellationToken)
    {
        var (driver, measured) = (pings[0].DriverId, pings.Select(ping => ping.MeasuredAt).ToArray());
        return context.Database.ExecuteSqlAsync(
            $"DELETE FROM tracking.location_pings_elsewhere WHERE driver_id = {driver} AND measured_at = ANY({measured})", cancellationToken);
    }

    public async Task<bool> InOneStepAsync(Func<Task<bool>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await work())
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task BeginAsync(CompactionRun run, CancellationToken cancellationToken)
    {
        context.CompactionRuns.Add(run);
        await context.SaveChangesAsync(cancellationToken);
        // The end is written by its values, because a step that rolls back would leave the context with the wrong ones.
        context.ChangeTracker.Clear();
    }

    public Task EndAsync(CompactionRun run, CancellationToken cancellationToken) =>
        context.CompactionRuns.Where(row => row.Id == run.Id).ExecuteUpdateAsync(
            row => row
                .SetProperty(one => one.EndedAt, run.EndedAt)
                .SetProperty(one => one.Result, run.Result)
                .SetProperty(one => one.Points, run.Points)
                .SetProperty(one => one.Tracks, run.Tracks)
                .SetProperty(one => one.Bytes, run.Bytes),
            cancellationToken);

    private static async Task<T> FirstAsync<T>(IQueryable<T> query, CancellationToken cancellationToken) =>
        (await query.ToListAsync(cancellationToken))[0];

    /// <summary>
    /// While the partition of a month is a part of the table, every point of the month goes to it. Later one can stand
    /// elsewhere, and is no point of this partition.
    /// </summary>
    private IQueryable<LocationPing> PointsOf(DueMonth month)
    {
        var (begin, end) = (month.Month.Begin, month.Month.End);
        var points = month.IsInTable ? context.LocationPings : context.LocationPings.FromSql($"SELECT * FROM tracking.location_pings_leaving");
        return points.AsNoTracking().Where(ping => ping.MeasuredAt >= begin && ping.MeasuredAt < end);
    }

    private IQueryable<LocationPing> Elsewhere(DateTimeOffset before) =>
        context.LocationPings.FromSql($"SELECT * FROM tracking.location_pings_elsewhere").AsNoTracking().Where(ping => ping.ReceivedAt < before);

    /// <summary>Changes a table, and waits two seconds for it at most, because every write waits behind this one.</summary>
    /// <param name="sql">It holds the name of a partition, which a month makes from its digits.</param>
    private async Task ChangeAsync(string sql, CompactionRun? run, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
#pragma warning disable EF1003 // No value stands in it, and the name of a table cannot be a parameter.
        await context.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '2s'; " + sql, cancellationToken);
#pragma warning restore EF1003
        if (run is not null)
        {
            await EndAsync(run, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private sealed record MonthPartition(string Name, bool IsInTable);
}
