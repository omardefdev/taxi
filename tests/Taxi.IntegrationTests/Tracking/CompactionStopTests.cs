using System.Diagnostics;
using System.Globalization;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>AC-21-q, and AC-21-r at the reader: a compaction that stops, meets another one, meets new points, and meets readers.</summary>
public sealed class CompactionStopTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private readonly StepWatch _steps = new();
    private PointHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await PointHost.StartAsync(database, _steps.AddTo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData(1, 2032)]
    [InlineData(2, 2033)]
    [InlineData(3, 2034)]
    [InlineData(4, 2035)]
    public async Task A_run_that_stops_after_a_step_and_runs_again_leaves_the_same_tracks(int step, int year)
    {
        var april = await MonthAsync(year);
        var driver = Guid.NewGuid();
        var pings = Drive(driver, april.Begin.AddDays(3), 900);
        await _host.AddAsync([.. pings]);
        var trace = await TraceAsync(driver, april);
        Assert.Equal(900, trace.Count);

        _steps.DiesAfter = step;
        await Assert.ThrowsAsync<ServerDiedException>(() => _host.CompactAsync(april.End.AddDays(31)));
        _steps.DiesAfter = 0;
        Assert.Equal(step == 4 ? ["Compacted"] : ["none"], await ResultsAsync(april));
        // Whoever reads in the meantime misses nothing.
        Assert.Equal(trace, await TraceAsync(driver, april));

        _host.Clock.Advance(TimeSpan.FromHours(1));
        var runs = await _host.CompactAsync();

        Assert.Equal(step == 4 ? [] : [CompactionResult.Compacted], runs.Where(run => run.Partition == april.Partition).Select(run => run.Result!.Value));
        Assert.Equal(step == 4 ? ["Compacted"] : ["Failed", "Compacted"], await ResultsAsync(april));
        Assert.Equal(PointHost.Kept(pings), await _host.TracksAsync(driver));
        Assert.Empty(await PartitionAsync(april));
        Assert.Equal(trace, await TraceAsync(driver, april));
    }

    /// <summary>
    /// Points of the month that arrive after each step. The first ones still go into its partition, and the comparison finds
    /// them. The others go elsewhere, and become tracks when they are due themselves.
    /// </summary>
    [Fact]
    public async Task Points_that_arrive_during_a_compaction_are_stored_and_read_once_and_later_stand_in_a_track()
    {
        var april = await MonthAsync(2036);
        var driver = Guid.NewGuid();
        var pings = Drive(driver, april.Begin.AddDays(3), 100);
        await _host.AddAsync([.. pings]);
        var seen = new List<string>();
        _steps.After = async step =>
        {
            // Two seconds after a known point, so its place in the order is in the middle.
            var late = PointHost.Ping(driver, pings[step * 10].MeasuredAt.AddSeconds(2), new(33.7, 36.3 + (step * 0.01)), receivedAt: _host.Now);
            pings.Add(late);
            Assert.Equal((1, 0), (await _host.AddAsync(late), await _host.AddAsync(late)));
            seen.Add((await _host.PointsAsync(driver)).Single(point => point.StartsWith(PointHost.Text(late.MeasuredAt), StringComparison.Ordinal)).Split(' ')[2]);
            Assert.Equal(Written(pings), await TraceAsync(driver, april));
        };

        var run = Assert.Single(await _host.CompactAsync(april.End.AddDays(31)), run => run.Partition == april.Partition);

        _steps.After = null;
        Assert.Equal(["2036_04", "elsewhere", "elsewhere", "elsewhere"], seen);
        Assert.Equal((CompactionResult.Compacted, 101L), (run.Result, run.Points));
        Assert.Equal(Written(pings), await TraceAsync(driver, april));

        var rest = Assert.Single(await _host.CompactAsync(_host.Now.AddDays(32)), run => run.Partition == PointMonth.Elsewhere);
        Assert.Equal((CompactionResult.Compacted, 3L), (rest.Result, rest.Points));
        Assert.Empty(await _host.PointsAsync(driver));
        Assert.Equal(104, (await _host.TracksAsync(driver)).Count);
        Assert.Equal(Written(pings), await TraceAsync(driver, april));
    }

    /// <summary>A phone that sends a point again, long after its month has left. It is stored a second time, and read once.</summary>
    [Fact]
    public async Task A_point_that_comes_again_after_its_month_has_left_is_read_once()
    {
        var april = await MonthAsync(2037);
        var driver = Guid.NewGuid();
        var pings = Drive(driver, april.Begin.AddDays(3), 100);
        await _host.AddAsync([.. pings]);
        await _host.CompactAsync(april.End.AddDays(31));
        Assert.Equal(2, await _host.AddAsync(pings[40], pings[41]));

        Assert.Equal(Written(pings), await TraceAsync(driver, april));
        // Also when both stand in tracks. This run looks at its arrival, which was in April.
        await _host.CompactAsync(_host.Now.AddDays(1));
        Assert.Empty(await _host.PointsAsync(driver));
        Assert.Equal(Written(pings), await TraceAsync(driver, april));
    }

    /// <summary>The first one waits in the middle of its work until the second one has given up, so the two meet every time.</summary>
    [Fact]
    public async Task Of_two_servers_that_begin_at_one_moment_one_works()
    {
        var steps = new StepWatch();
        await using var other = await PointHost.StartAsync(database, steps.AddTo);
        for (var turn = 0; turn < 100; turn++)
        {
            var month = await MonthAsync(2050 + (turn / 12), 1 + (turn % 12));
            var driver = Guid.NewGuid();
            var pings = Drive(driver, month.Begin.AddDays(3), 5);
            await _host.AddAsync([.. pings]);
            _host.Clock.Advance(month.End.AddDays(31).AddHours(-1.5) - _host.Now);
            other.Clock.Advance(_host.Now - other.Now);
            var isOver = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
            var works = 0;
            foreach (var (watch, second) in (ReadOnlySpan<(StepWatch, TaskCompletionSource)>)[(_steps, isOver[1]), (steps, isOver[0])])
            {
                watch.Month = month;
                watch.After = async step =>
                {
                    if (step == 1)
                    {
                        Interlocked.Increment(ref works);
                        await second.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
                    }
                };
            }

            var runs = await Task.WhenAll(CompactAsync(_host, isOver[0]), CompactAsync(other, isOver[1]));

            Assert.Equal((turn, 1), (turn, works));
            Assert.Contains(runs, one => one.Count == 0);
            Assert.Equal(["Compacted"], await ResultsAsync(month));
            Assert.Equal(PointHost.Kept(pings), await _host.TracksAsync(driver));
        }

        static async Task<IReadOnlyList<CompactionRun>> CompactAsync(PointHost host, TaskCompletionSource isOver)
        {
            var runs = await host.CompactAsync();
            isOver.SetResult();
            return runs;
        }
    }

    /// <summary>Somebody reads the table for a long time. The step waits two seconds, a write in that time passes, and the next round goes on.</summary>
    [Fact]
    public async Task A_partition_that_cannot_leave_stays_and_the_next_round_goes_on()
    {
        var april = await MonthAsync(2038);
        var driver = Guid.NewGuid();
        var pings = Drive(driver, april.Begin.AddDays(3), 10);
        await _host.AddAsync([.. pings]);
        await using var connection = await DatabasePools.Of(database.Connection).OpenConnectionAsync(Cancellation);
        await using (var reader = await connection.BeginTransactionAsync(Cancellation))
        {
            await RunAsync("SELECT count(*) FROM tracking.location_pings", reader);

            var round = _host.CompactAsync(april.End.AddDays(31));
            await RunAsync(Races.Until(1), reader);
            var watch = Stopwatch.StartNew();
            var late = PointHost.Ping(driver, _host.Now);
            Assert.Equal(1, await _host.AddAsync(late));
            Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(4));

            Assert.Equal(CompactionResult.Failed, Assert.Single(await round, run => run.Partition == april.Partition).Result);
            Assert.Equal(["tracking.location_pings"], await PartitionAsync(april));
            Assert.Equal(Written(pings), await TraceAsync(driver, april));
        }

        // The clock stands still by itself, and two runs that begin at one moment have no order.
        _host.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(CompactionResult.Compacted, Assert.Single(await _host.CompactAsync(), run => run.Partition == april.Partition).Result);
        Assert.Equal(["Failed", "Compacted"], await ResultsAsync(april));
        Assert.Equal(PointHost.Kept(pings), await _host.TracksAsync(driver));
        Assert.Equal(Written(pings), await TraceAsync(driver, april));

        async Task RunAsync(string sql, NpgsqlTransaction transaction)
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync(Cancellation);
        }
    }

    /// <summary>Four readers who never stop, while month after month is compacted, and their points of no month with them.</summary>
    [Fact]
    public async Task Whoever_reads_during_compactions_finds_every_point_once()
    {
        const int Months = 8;
        var driver = Guid.NewGuid();
        var traces = new List<(PointMonth Month, List<string> Points)>();
        for (var number = 0; number < Months; number++)
        {
            var month = await MonthAsync(2040, number + 1);
            // The clock of the phone lives in 2001 for the last twenty points, which count between the others.
            var pings = Drive(driver, month.Begin.AddDays(3), 60);
            pings.AddRange(Enumerable.Range(0, 20).Select(second => PointHost.Ping(
                driver, new DateTimeOffset(2001, number + 1, 1, 0, 0, second, TimeSpan.Zero), new(33.9, 36.9), countsAt: month.Begin.AddDays(4).AddSeconds(second), receivedAt: month.Begin.AddDays(5))));
            await _host.AddAsync([.. pings]);
            traces.Add((month, await TraceAsync(driver, month)));
            Assert.Equal(80, traces[^1].Points.Count);
        }

        using var ending = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        var readers = Enumerable.Range(0, 4).Select(async reader =>
        {
            var reads = 0;
            while (!ending.IsCancellationRequested)
            {
                var (month, points) = traces[(reads++ + reader) % traces.Count];
                Assert.Equal(points, await TraceAsync(driver, month));
            }

            return reads;
        }).ToList();
        for (var number = 0; number < Months; number++)
        {
            await _host.CompactAsync(traces[number].Month.End.AddDays(31));
        }

        await ending.CancelAsync();
        Assert.All(await Task.WhenAll(readers), reads => Assert.InRange(reads, 5, int.MaxValue));
        // Nothing is left but tracks.
        Assert.Empty(await _host.PointsAsync(driver));
        foreach (var (month, points) in traces)
        {
            Assert.Equal(["Compacted"], await ResultsAsync(month));
            Assert.Equal(points, await TraceAsync(driver, month));
        }
    }

    /// <summary>Points five seconds apart, over the edge of an hour, each one at another place.</summary>
    private static List<LocationPing> Drive(Guid driver, DateTimeOffset start, int points) =>
        [.. Enumerable.Range(0, points).Select(number => PointHost.Ping(driver, start.AddMinutes(58).AddSeconds(number * 5), new(33.5 + (number * 0.0004), 36.3)))];

    /// <summary>What a reader has to find: each point once, in the order of its measured time.</summary>
    private static List<string> Written(IEnumerable<LocationPing> pings) =>
        [.. pings.OrderBy(ping => ping.MeasuredAt).Select(ping => Write(ping.CountsAt, ping.Place))];

    private async Task<List<string>> TraceAsync(Guid driver, PointMonth month) =>
        [.. (await _host.CallAsync<IDriverTraces, IReadOnlyList<TracedPoint>>(traces => traces.ReadAsync(driver, month.Begin.AddTicks(-1), month.End, Cancellation)))
            .Select(point => Write(point.At, point.Place))];

    private static string Write(DateTimeOffset moment, GeoPoint place) =>
        string.Create(CultureInfo.InvariantCulture, $"{moment:yyyy-MM-dd HH:mm:ss.fff} {place.Lat} {place.Lng}");

    /// <summary>Moves the clock into a month, makes its partition and the two after it, and watches the month.</summary>
    private async Task<PointMonth> MonthAsync(int year, int month = 4)
    {
        var first = new PointMonth(new(year, month, 1));
        if (first.Begin.AddDays(4) > _host.Now)
        {
            _host.Clock.Advance(first.Begin.AddDays(4) - _host.Now);
        }

        await _host.MakeMonthsAsync();
        await _host.CallAsync<Modules.Tracking.Application.IPointMonths, bool>(months => months.AddAsync(first, Cancellation));
        _steps.Month = first;
        return first;
    }

    /// <summary>The table under which the partition of a month stands, and nothing when it is gone.</summary>
    private Task<List<string>> PartitionAsync(PointMonth month) => database.QueryAsync<string>(
        $"SELECT inhparent::regclass::text FROM pg_inherits WHERE inhrelid = to_regclass('tracking.{month.Partition}')");

    private Task<List<string>> ResultsAsync(PointMonth month) => database.QueryAsync<string>(
        $"SELECT coalesce(result, 'none') FROM tracking.compaction_runs WHERE partition = '{month.Partition}' ORDER BY began_at");
}
