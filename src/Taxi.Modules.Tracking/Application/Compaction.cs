using Microsoft.Extensions.Logging;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Tracking.Application;

/// <summary>A month whose points are due, and whether its partition is still a part of the table of the points.</summary>
internal readonly record struct DueMonth(PointMonth Month, bool IsInTable);

/// <summary>The points, the tracks and the record of the runs, for the compaction alone.</summary>
internal interface ICompactionStore
{
    /// <summary>
    /// Takes the turn of the compaction, or keeps it. The turn belongs to the connection on which everything here works, so
    /// whoever loses the connection loses the turn with it.
    /// </summary>
    /// <returns>False when another server has it.</returns>
    Task<bool> TakeTurnAsync(CancellationToken cancellationToken);

    Task GiveTurnBackAsync();

    /// <summary>A run without an end is one whose server died, because only the holder of the turn has a run.</summary>
    Task CloseUnfinishedAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// The months with a partition that ended before a moment, the oldest one first. One whose points differed from their
    /// tracks is never due again.
    /// </summary>
    Task<IReadOnlyList<DueMonth>> DueMonthsAsync(DateTimeOffset before, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> DriversAsync(DueMonth month, CancellationToken cancellationToken);

    /// <summary>The points of a driver in the partition of a month, in the order of their measured times.</summary>
    Task<IReadOnlyList<LocationPing>> PointsAsync(DueMonth month, Guid driverId, CancellationToken cancellationToken);

    /// <summary>The drivers with a point in <c>location_pings_elsewhere</c> that arrived before a moment.</summary>
    Task<IReadOnlyList<Guid>> DriversElsewhereAsync(DateTimeOffset before, CancellationToken cancellationToken);

    /// <summary>These points of a driver, in the order of their measured times.</summary>
    Task<IReadOnlyList<LocationPing>> PointsElsewhereAsync(Guid driverId, DateTimeOffset before, CancellationToken cancellationToken);

    /// <summary>The number that no track of a driver has yet.</summary>
    Task<int> NextPartAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>The tracks of a driver with a part, of one month or of every one.</summary>
    Task<IReadOnlyList<LocationTrack>> TracksAsync(Guid driverId, PointMonth? month, int part, CancellationToken cancellationToken);

    /// <summary>Writes tracks, also over those that stand there already.</summary>
    Task WriteAsync(IReadOnlyList<LocationTrack> tracks, CancellationToken cancellationToken);

    /// <summary>
    /// Takes a partition out of the table of the points, so nothing can be added to it. A reader of a trace still finds it. It
    /// waits two seconds for the table at most and fails then, and everything stays as it was.
    /// </summary>
    Task LeaveAsync(PointMonth month, CancellationToken cancellationToken);

    /// <summary>Removes the partition of a month and records the end of its run, both or nothing.</summary>
    Task RemoveAsync(PointMonth month, CompactionRun run, CancellationToken cancellationToken);

    /// <returns>How many of the points it removed.</returns>
    Task<int> RemoveElsewhereAsync(IReadOnlyList<LocationPing> pings, CancellationToken cancellationToken);

    /// <summary>Does some work that stays when it answers true, and leaves no trace when it answers false or fails.</summary>
    Task<bool> InOneStepAsync(Func<Task<bool>> work, CancellationToken cancellationToken);

    Task BeginAsync(CompactionRun run, CancellationToken cancellationToken);

    Task EndAsync(CompactionRun run, CancellationToken cancellationToken);
}

/// <summary>
/// One round of the compaction (PLAN-21 section 3.13): the points of each month that is over for long enough become tracks,
/// and then the due points of <c>location_pings_elsewhere</c>. A month has four steps: its tracks are written, its partition
/// leaves the table, every point is compared with the tracks, and the partition is removed. A round that stops anywhere is
/// followed by one that finds out from the database how far it came. No line of its log names a driver or a place.
/// </summary>
internal sealed partial class Compaction(ICompactionStore store, ISettings settings, TimeProvider clock, ILogger<Compaction> logger)
{
    /// <summary>A run begins only between these times of Damascus, when few drivers send points.</summary>
    private static readonly TimeOnly From = new(1, 0), Until = new(5, 0);

    private DateTimeOffset Now => clock.GetUtcNow();

    private bool IsNight => DamascusTime.Of(Now).Time.IsBetween(From, Until);

    /// <returns>The runs of this round. There is none by day, and none while another server works.</returns>
    public async Task<IReadOnlyList<CompactionRun>> RunAsync(CancellationToken cancellationToken)
    {
        if (!IsNight)
        {
            return [];
        }

        var runs = new List<CompactionRun>();
        try
        {
            if (!await store.TakeTurnAsync(cancellationToken))
            {
                return [];
            }

            await store.CloseUnfinishedAsync(Now, cancellationToken);
            var before = Now.AddDays(-await settings.GetAsync(TrackingSettings.CompactionDays, cancellationToken));
            foreach (var month in await store.DueMonthsAsync(before, cancellationToken))
            {
                if (!await MayGoOnAsync(cancellationToken))
                {
                    return runs;
                }

                runs.Add(await RunAsync(month.Month.Partition, run => CompactAsync(month, run, cancellationToken), cancellationToken));
            }

            if (await MayGoOnAsync(cancellationToken) && await store.DriversElsewhereAsync(before, cancellationToken) is { Count: > 0 } drivers)
            {
                runs.Add(await RunAsync(PointMonth.Elsewhere, run => CompactElsewhereAsync(drivers, before, run, cancellationToken), cancellationToken));
            }

            return runs;
        }
        finally
        {
            await store.GiveTurnBackAsync();
        }
    }

    /// <summary>A run can take long, and a run that failed may have lost the connection and the turn with it.</summary>
    private async Task<bool> MayGoOnAsync(CancellationToken cancellationToken) => IsNight && await store.TakeTurnAsync(cancellationToken);

    /// <param name="work">Answers whether every point was found. What it removes is gone together with the end of the run, or later.</param>
    private async Task<CompactionRun> RunAsync(string partition, Func<CompactionRun, Task<bool>> work, CancellationToken cancellationToken)
    {
        var run = new CompactionRun { Id = Guid.CreateVersion7(Now), Partition = partition, BeganAt = Now };
        await store.BeginAsync(run, cancellationToken);
        try
        {
            if (await work(run))
            {
                LogCompacted(logger, partition, run.Points, run.Tracks, run.Bytes);
                return run;
            }

            await EndAsync(CompactionResult.Differs);
            LogDiffers(logger, partition, run.Points, run.Tracks);
        }
#pragma warning disable CA1031 // The raw points are still there, and the next round finds out how far this one came.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailed(logger, failure, partition);
            await EndAsync(CompactionResult.Failed);
        }

        return run;

        Task EndAsync(CompactionResult result)
        {
            (run.Result, run.EndedAt) = (result, Now);
            return store.EndAsync(run, cancellationToken);
        }
    }

    private async Task<bool> CompactAsync(DueMonth month, CompactionRun run, CancellationToken cancellationToken)
    {
        if (month.IsInTable)
        {
            LogStep(logger, run.Partition, "write");
            foreach (var driver in await store.DriversAsync(month, cancellationToken))
            {
                await store.WriteAsync(LocationTrack.Of(0, await store.PointsAsync(month, driver, cancellationToken)), cancellationToken);
            }

            LogStep(logger, run.Partition, "leave");
            await store.LeaveAsync(month.Month, cancellationToken);
            month = month with { IsInTable = false };
        }

        // Only now the points are all there. Some may have come after their tracks were written.
        LogStep(logger, run.Partition, "compare");
        var isSame = true;
        foreach (var driver in await store.DriversAsync(month, cancellationToken))
        {
            isSame &= await CompareAsync(await store.PointsAsync(month, driver, cancellationToken), month.Month, 0, run, cancellationToken);
        }

        if (!isSame)
        {
            return false;
        }

        LogStep(logger, run.Partition, "remove");
        (run.Result, run.EndedAt) = (CompactionResult.Compacted, Now);
        await store.RemoveAsync(month.Month, run, cancellationToken);
        return true;
    }

    /// <summary>
    /// The points of one driver become tracks, are compared and leave in one step. So a round that stops leaves nothing half
    /// done, and one that finds a difference leaves his points where they were.
    /// </summary>
    private async Task<bool> CompactElsewhereAsync(IReadOnlyList<Guid> drivers, DateTimeOffset before, CompactionRun run, CancellationToken cancellationToken)
    {
        var isSame = true;
        foreach (var driver in drivers)
        {
            isSame &= await store.InOneStepAsync(
                async () =>
                {
                    var pings = await store.PointsElsewhereAsync(driver, before, cancellationToken);
                    if (pings.Count == 0)
                    {
                        // Their month got its partition in the meantime.
                        return true;
                    }

                    var part = await store.NextPartAsync(driver, cancellationToken);
                    return await CompareAsync(pings, null, part, run, cancellationToken)
                        && await store.RemoveElsewhereAsync(pings, cancellationToken) == pings.Count;
                },
                cancellationToken);
        }

        if (isSame)
        {
            (run.Result, run.EndedAt) = (CompactionResult.Compacted, Now);
            await store.EndAsync(run, cancellationToken);
        }

        return isSame;
    }

    /// <summary>Compares the points of a driver with their tracks. What differs is written once, and compared again.</summary>
    private async Task<bool> CompareAsync(
        IReadOnlyList<LocationPing> pings, PointMonth? month, int part, CompactionRun run, CancellationToken cancellationToken)
    {
        var tracks = await store.TracksAsync(pings[0].DriverId, month, part, cancellationToken);
        var isSame = LocationTrack.AreSame(pings, tracks);
        if (!isSame)
        {
            await store.WriteAsync(LocationTrack.Of(part, pings), cancellationToken);
            tracks = await store.TracksAsync(pings[0].DriverId, month, part, cancellationToken);
            isSame = LocationTrack.AreSame(pings, tracks);
        }

        run.Count(pings, tracks);
        return isSame;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The compaction of {Partition} begins its step {Step}")]
    private static partial void LogStep(ILogger logger, string partition, string step);

    [LoggerMessage(Level = LogLevel.Information, Message = "The points of {Partition} became tracks: {Points} points, {Tracks} tracks, {Bytes} bytes")]
    private static partial void LogCompacted(ILogger logger, string partition, long points, long tracks, long bytes);

    [LoggerMessage(Level = LogLevel.Error, Message = "The points of {Partition} differ from their tracks, so they stay: {Points} points, {Tracks} tracks")]
    private static partial void LogDiffers(ILogger logger, string partition, long points, long tracks);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The compaction of {Partition} failed, and the next round goes on with it")]
    private static partial void LogFailed(ILogger logger, Exception failure, string partition);
}
