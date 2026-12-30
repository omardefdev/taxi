using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Domain;
using Taxi.Modules.Tracking.Infrastructure;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-21-o and AC-21-p: a month of points becomes tracks, and its partition goes when every point was found in them. Each
/// test has a year of its own, because all of them share a database.
/// </summary>
public sealed class CompactionTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private readonly CapturedLog _log = new();
    private PointHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await PointHost.StartAsync(database, _log.AddTo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_month_becomes_tracks_that_keep_every_point_and_its_partition_goes()
    {
        var april = await MonthAsync(2032, 4);
        var drivers = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray();
        var pings = drivers.ToDictionary(driver => driver, driver => EveryKind(driver, april));
        var next = PointHost.Ping(drivers[0], april.End);
        Assert.Equal(3 * pings[drivers[0]].Count, await _host.AddAsync([.. pings.Values.SelectMany(points => points)]));
        await _host.AddAsync(next);

        var run = Of(await _host.CompactAsync(april.End.AddDays(31)), april);

        Assert.Equal(CompactionResult.Compacted, run.Result);
        Assert.Equal(pings.Values.Sum(points => points.Count), run.Points);
        Assert.False(await StandsAsync(april));
        Assert.Equal(0L, await CountAsync("location_pings_leaving"));
        foreach (var driver in drivers)
        {
            Assert.Equal(PointHost.Kept(pings[driver]), await _host.TracksAsync(driver));
        }

        // The month after it is not due, and its point stands where it was.
        Assert.Equal([$"{april.End:yyyy-MM-dd HH:mm:ss} 2032_05"], await _host.PointsAsync(drivers[0]));

        // What the record says is what the table holds.
        var stored = Assert.Single(await database.QueryAsync<string>(
            $"SELECT concat_ws(' ', points, tracks, bytes, result, to_char(began_at, 'MM-DD'), ended_at IS NOT NULL) FROM tracking.compaction_runs WHERE partition = '{april.Partition}'"));
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{run.Points} {run.Tracks} {run.Bytes} Compacted {_host.Now:MM-dd} t"), stored);
        var names = string.Join(',', drivers.Select(driver => $"'{driver}'"));
        Assert.Equal([$"{run.Tracks} {run.Bytes} {run.Points}"], await database.QueryAsync<string>(
            $"SELECT concat_ws(' ', count(*), sum(octet_length(points)), sum(point_count)) FROM tracking.location_tracks WHERE driver_id IN ({names})"));

        // One line for the run, and no driver and no place in any line.
        Assert.Single(_log.Lines, line => line.Contains("became tracks", StringComparison.Ordinal) && line.Contains(april.Partition, StringComparison.Ordinal));
        Assert.DoesNotContain(_log.Lines, line => drivers.Any(driver => line.Contains(driver.ToString(), StringComparison.Ordinal)));
        Assert.DoesNotContain(_log.Lines, line => line.Contains("33.51", StringComparison.Ordinal) || line.Contains("36.29", StringComparison.Ordinal));
    }

    /// <summary>The default says 30 days after the last day of the month.</summary>
    [Theory]
    [InlineData(null, 2033, 30)]
    [InlineData("7", 2034, 7)]
    [InlineData("90", 2035, 90)]
    public async Task A_month_stays_until_the_days_of_the_setting_are_over(string? setting, int year, int days)
    {
        if (setting is not null)
        {
            await _host.Host.SetAsync("cfg.retention.ping_compaction_days", setting);
        }

        try
        {
            var april = await MonthAsync(year, 4);
            var driver = Guid.NewGuid();
            await _host.AddAsync(PointHost.Ping(driver, april.Begin));

            // Midnight by UTC is three o'clock in Damascus. One day before, and at the very moment.
            _host.Clock.Advance(april.End.AddDays(days - 1) - _host.Now);
            await AssertStaysAsync();
            _host.Clock.Advance(TimeSpan.FromDays(1));
            await AssertStaysAsync();

            _host.Clock.Advance(TimeSpan.FromMilliseconds(1));
            Assert.Equal(CompactionResult.Compacted, Of(await _host.CompactAsync(), april).Result);
            Assert.False(await StandsAsync(april));

            async Task AssertStaysAsync()
            {
                Assert.DoesNotContain(await _host.CompactAsync(), run => run.Partition == april.Partition);
                Assert.Single(await _host.PointsAsync(driver));
                Assert.Empty(await _host.TracksAsync(driver));
            }
        }
        finally
        {
            await _host.Host.SetAsync("cfg.retention.ping_compaction_days", "30");
        }
    }

    /// <summary>From one o'clock to five, by the clocks of Damascus.</summary>
    [Fact]
    public async Task By_day_no_compaction_begins()
    {
        var april = await MonthAsync(2036, 4);
        var driver = Guid.NewGuid();
        await _host.AddAsync(PointHost.Ping(driver, april.Begin));
        var midnight = DamascusTime.MomentOf(new(2036, 6, 10), TimeOnly.MinValue);

        foreach (var time in (TimeSpan[])[TimeSpan.Zero, new(0, 59, 59), new(5, 0, 0), new(12, 0, 0), new(23, 59, 59)])
        {
            _host.Clock.Advance(midnight + time - _host.Now);
            Assert.Empty(await _host.CompactAsync());
        }

        Assert.True(await StandsAsync(april));
        _host.Clock.Advance(midnight.AddDays(1).AddHours(5).AddSeconds(-1) - _host.Now);
        Assert.Equal(CompactionResult.Compacted, Of(await _host.CompactAsync(), april).Result);
    }

    /// <summary>The points whose month has no partition go by their arrival, driver by driver, and as rows.</summary>
    [Fact]
    public async Task The_due_points_of_no_month_become_tracks_and_leave_as_rows()
    {
        await MonthAsync(2037, 4);
        var (first, second, now) = (Guid.NewGuid(), Guid.NewGuid(), _host.Now);
        // The phone of the first one lives in 2099, and crosses a month there. The one of the second one lives in 2000.
        var phone = new DateTimeOffset(2099, 12, 31, 23, 59, 58, TimeSpan.Zero);
        var due = Enumerable.Range(0, 5).Select(number => PointHost.Ping(
            first, phone.AddSeconds(number), new(33.5 + (number * 0.001), 36.3), (PointVerdict)number, number == 2, now.AddSeconds(number), now.AddSeconds(5))).ToArray();
        var later = Enumerable.Range(5, 5).Select(number => PointHost.Ping(
            first, phone.AddSeconds(number), countsAt: now.AddDays(3).AddSeconds(number), receivedAt: now.AddDays(3).AddSeconds(10))).ToArray();
        var other = PointHost.Ping(second, new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero), countsAt: now, receivedAt: now);
        await _host.AddAsync([.. due, .. later, other]);
        Assert.All(await _host.PointsAsync(first), point => Assert.EndsWith(" elsewhere", point, StringComparison.Ordinal));

        Assert.DoesNotContain(await _host.CompactAsync(now.AddDays(30)), run => run.Partition == PointMonth.Elsewhere);
        var run = Assert.Single(await _host.CompactAsync(now.AddDays(31)), run => run.Partition == PointMonth.Elsewhere);

        Assert.Equal((CompactionResult.Compacted, 6L, 3L), (run.Result, run.Points, run.Tracks));
        Assert.Equal(PointHost.Kept(due), await _host.TracksAsync(first));
        Assert.Equal(PointHost.Kept([other]), await _host.TracksAsync(second));
        Assert.Equal(5, (await _host.PointsAsync(first)).Count);
        Assert.Empty(await _host.PointsAsync(second));

        // The next ones get tracks of their own, although their hour of 2099 has one, and nothing is left to do after them.
        Assert.Equal(5L, Assert.Single(await _host.CompactAsync(now.AddDays(34)), run => run.Partition == PointMonth.Elsewhere).Points);
        Assert.Equal(PointHost.Kept([.. due, .. later]).Order(StringComparer.Ordinal), (await _host.TracksAsync(first)).Order(StringComparer.Ordinal));
        Assert.Equal(["1 2", "1 3", "2 5"], await database.QueryAsync<string>($"SELECT part || ' ' || point_count FROM tracking.location_tracks WHERE driver_id = '{first}' ORDER BY part, month"));
        Assert.DoesNotContain(await _host.CompactAsync(), one => one.Partition == PointMonth.Elsewhere);
    }

    /// <summary>C-10/AC-2 without its alert: the database spoils each track of a month, so no writing helps.</summary>
    [Fact]
    public async Task A_month_that_differs_from_its_tracks_stays_and_the_month_after_it_goes()
    {
        var april = await MonthAsync(2038, 4);
        var may = april.Next(1);
        var (driver, healthy) = (Guid.NewGuid(), Guid.NewGuid());
        LocationPing[] pings = [PointHost.Ping(driver, april.Begin), PointHost.Ping(driver, april.Begin.AddSeconds(5)), PointHost.Ping(healthy, april.Begin)];
        await _host.AddAsync([.. pings, PointHost.Ping(driver, may.Begin)]);
        await database.ExecuteAsync(
            $"""
            CREATE FUNCTION tracking.spoil() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                NEW.points := set_byte(NEW.points, octet_length(NEW.points) - 1, get_byte(NEW.points, octet_length(NEW.points) - 1) + 2);
                RETURN NEW;
            END
            $$;
            CREATE TRIGGER spoiled BEFORE INSERT OR UPDATE ON tracking.location_tracks
                FOR EACH ROW WHEN (NEW.month = '2038-04-01' AND NEW.driver_id = '{driver}') EXECUTE FUNCTION tracking.spoil();
            """);
        try
        {
            var runs = await _host.CompactAsync(may.End.AddDays(31));

            var differs = Of(runs, april);
            Assert.Equal((CompactionResult.Differs, 3L), (differs.Result, differs.Points));
            Assert.Equal(CompactionResult.Compacted, Of(runs, may).Result);
            Assert.False(await StandsAsync(may));
        }
        finally
        {
            await database.ExecuteAsync("DROP TRIGGER spoiled ON tracking.location_tracks; DROP FUNCTION tracking.spoil()");
        }

        // The partition stands outside the table with each of its points, and one error says so without any data.
        Assert.Equal(3L, await CountAsync(april.Partition));
        Assert.Equal(["tracking.location_pings_leaving"], await ParentsAsync(april));
        var error = Assert.Single(_log.Entries, entry => entry.GetProperty("level").GetString() == "Error");
        Assert.Contains($"The points of {april.Partition} differ from their tracks, so they stay: 3 points, 2 tracks", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain(driver.ToString(), error.GetRawText(), StringComparison.Ordinal);

        // No later run takes it, also when nothing is wrong any more.
        Assert.DoesNotContain(await _host.CompactAsync(_host.Now.AddDays(1)), run => run.Partition == april.Partition);
        Assert.Equal(3L, await CountAsync(april.Partition));
        Assert.Equal(["Differs"], await ResultsAsync(april));
        // A person looked, and took the partition away. The other tests of this class have their log without it.
        await database.ExecuteAsync($"DROP TABLE tracking.{april.Partition}");
    }

    /// <summary>The points of one driver that differ stay where they were, those of the others go, and a later run tries again.</summary>
    [Fact]
    public async Task Points_of_no_month_that_differ_from_their_tracks_stay_and_leave_no_track()
    {
        await MonthAsync(2039, 4);
        var (driver, healthy, now) = (Guid.NewGuid(), Guid.NewGuid(), _host.Now);
        LocationPing Old(Guid id) => PointHost.Ping(id, new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero), countsAt: now, receivedAt: now);
        await _host.AddAsync(Old(driver), Old(healthy));
        await database.ExecuteAsync(
            $"""
            CREATE FUNCTION tracking.lose() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RETURN NULL; END $$;
            CREATE TRIGGER lost BEFORE INSERT ON tracking.location_tracks
                FOR EACH ROW WHEN (NEW.driver_id = '{driver}') EXECUTE FUNCTION tracking.lose();
            """);
        try
        {
            var run = Assert.Single(await _host.CompactAsync(now.AddDays(31)), one => one.Partition == PointMonth.Elsewhere);
            Assert.Equal((CompactionResult.Differs, 2L, 1L), (run.Result, run.Points, run.Tracks));
        }
        finally
        {
            await database.ExecuteAsync("DROP TRIGGER lost ON tracking.location_tracks; DROP FUNCTION tracking.lose()");
        }

        Assert.Equal((1, 0), ((await _host.PointsAsync(driver)).Count, (await _host.TracksAsync(driver)).Count));
        Assert.Equal((0, 1), ((await _host.PointsAsync(healthy)).Count, (await _host.TracksAsync(healthy)).Count));

        Assert.Equal(CompactionResult.Compacted, Assert.Single(await _host.CompactAsync(), one => one.Partition == PointMonth.Elsewhere).Result);
        Assert.Equal((0, 1), ((await _host.PointsAsync(driver)).Count, (await _host.TracksAsync(driver)).Count));
    }

    /// <summary>A server that died left a run without an end. The next holder of the turn says what became of it.</summary>
    [Fact]
    public async Task A_run_without_an_end_becomes_a_failed_one()
    {
        await MonthAsync(2040, 4);
        await database.ExecuteAsync(
            "INSERT INTO tracking.compaction_runs (id, partition, began_at, points, tracks, bytes) VALUES (gen_random_uuid(), 'location_pings_2040_01', '2040-03-02 23:00:00+00', 0, 0, 0)");

        await _host.CompactAsync(new(2040, 5, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(["Failed 2040-04-30 22:30"], await database.QueryAsync<string>(
            "SELECT result || to_char(ended_at AT TIME ZONE 'UTC', ' YYYY-MM-DD HH24:MI') FROM tracking.compaction_runs WHERE partition = 'location_pings_2040_01'"));
    }

    [Fact]
    public async Task A_server_looks_by_itself()
    {
        var april = await MonthAsync(2041, 4);
        await using var other = await PointHost.StartAsync(database, builder => builder.ConfigureServices(services =>
            services.Configure<CompactionWatchOptions>(watch => watch.Interval = TimeSpan.FromMilliseconds(20))));
        // It is night, more than thirty days after the month.
        other.Clock.Advance(april.End.AddDays(31) - other.Now);
        Assert.NotNull(other.Host.Services);

        for (var tries = 0; tries < 500 && await StandsAsync(april); tries++)
        {
            await Task.Delay(20, Cancellation);
        }

        Assert.False(await StandsAsync(april));
        // The servers of the tests do not look by themselves, and the real ones do every hour.
        Assert.Equal(TimeSpan.FromHours(1), new CompactionWatchOptions().Interval);
    }

    /// <summary>
    /// AC-21-s: no track goes before it is 365 days old, by the clock of the database and whoever asks. A track can be
    /// written again, because a run does that with one that differs.
    /// </summary>
    [Fact]
    public async Task The_database_refuses_the_deletion_of_a_young_track_and_the_emptying_of_the_table()
    {
        var driver = Guid.NewGuid();
        await database.ExecuteAsync(
            $"""
            INSERT INTO tracking.location_tracks (driver_id, hour, month, part, point_count, points)
            SELECT '{driver}', now() - age, '2020-01-01', 0, 1, ''
            FROM unnest(ARRAY[interval '1 hour', '100 days', '365 days', '365 days 2 hours', '400 days']) AS age
            """);
        Assert.Equal([PostgresServer.ApplicationRole], await database.QueryAsync<string>("SELECT current_user::text"));

        await AssertRefusedAsync();
        // The application owns the table, so it could take the right back. The triggers still refuse.
        await database.ExecuteAsync("GRANT DELETE, TRUNCATE ON tracking.location_tracks TO CURRENT_USER");
        await AssertRefusedAsync();

        await database.ExecuteAsync($"UPDATE tracking.location_tracks SET points = '\x0100' WHERE driver_id = '{driver}'");
        await database.ExecuteAsync($"DELETE FROM tracking.location_tracks WHERE driver_id = '{driver}' AND hour < now() - interval '365 days 1 hour'");
        Assert.Equal([3L], await database.QueryAsync<long>($"SELECT count(*) FROM tracking.location_tracks WHERE driver_id = '{driver}'"));

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])
                [
                    "DELETE FROM tracking.location_tracks", $"DELETE FROM tracking.location_tracks WHERE driver_id = '{driver}' AND hour < now() - interval '364 days'",
                    "TRUNCATE tracking.location_tracks", "TRUNCATE tracking.location_tracks CASCADE",
                ])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync(sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    /// <summary>Every verdict and mark, the edges of the month and of an hour, two points of one millisecond, and moments out of their order.</summary>
    private static List<LocationPing> EveryKind(Guid driver, PointMonth month)
    {
        var middle = month.Begin.AddDays(14).AddMinutes(58);
        var pings = new List<LocationPing>
        {
            PointHost.Ping(driver, month.Begin, new(90, 180)),
            PointHost.Ping(driver, month.End.AddTicks(-10), new(-90, -180)),
            // One counts in the month after it, because it came late from a clock that was behind.
            PointHost.Ping(driver, month.End.AddMinutes(-1), countsAt: month.End.AddMinutes(9)),
            PointHost.Ping(driver, middle.AddDays(1), new(33.512345, 36.298765)),
            PointHost.Ping(driver, middle.AddDays(1).AddTicks(10), new(33.512346, 36.298765)),
            // The first one of these was measured before the second one, and counts an hour later.
            PointHost.Ping(driver, middle.AddDays(2), countsAt: middle.AddDays(2).AddHours(1)),
            PointHost.Ping(driver, middle.AddDays(2).AddSeconds(1)),
        };
        pings.AddRange(Enumerable.Range(0, 60).Select(number => PointHost.Ping(
            driver, middle.AddSeconds(number * 5), new(33.51 + (number * 0.0003), 36.29 + (number * 0.0002)), (PointVerdict)(number / 3 % 5), number % 4 == 1)));
        return pings;
    }

    /// <summary>Moves the clock into a month and makes its partition and the two after it.</summary>
    private async Task<PointMonth> MonthAsync(int year, int month)
    {
        var first = new PointMonth(new(year, month, 1));
        _host.Clock.Advance(first.Begin.AddDays(4) - _host.Now);
        await _host.MakeMonthsAsync();
        Assert.True(await StandsAsync(first));
        return first;
    }

    private static CompactionRun Of(IEnumerable<CompactionRun> runs, PointMonth month) => Assert.Single(runs, run => run.Partition == month.Partition);

    private async Task<bool> StandsAsync(PointMonth month) =>
        (await database.QueryAsync<bool>($"SELECT to_regclass('tracking.{month.Partition}') IS NOT NULL"))[0];

    private async Task<long> CountAsync(string table) => (await database.QueryAsync<long>($"SELECT count(*) FROM tracking.{table}"))[0];

    private Task<List<string>> ParentsAsync(PointMonth month) => database.QueryAsync<string>(
        $"SELECT inhparent::regclass::text FROM pg_inherits WHERE inhrelid = 'tracking.{month.Partition}'::regclass");

    private Task<List<string>> ResultsAsync(PointMonth month) => database.QueryAsync<string>(
        $"SELECT coalesce(result, 'none') FROM tracking.compaction_runs WHERE partition = '{month.Partition}' ORDER BY began_at");
}
