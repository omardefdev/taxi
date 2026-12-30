using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Modules.Tracking.Infrastructure;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>AC-21-n: the points stand by the month of their measured time, and everything that asks for them sees one table.</summary>
public sealed class PointMonthTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private const string Elsewhere = "tracking.location_pings_elsewhere";

    private PointHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await PointHost.StartAsync(database);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_round_makes_this_month_and_the_two_after_it_and_moves_their_points()
    {
        var driver = Guid.NewGuid();
        // One round of another test can have made months of this year. This test needs years of its own.
        _host.Clock.Advance(new DateTimeOffset(2036, 11, 30, 23, 59, 59, TimeSpan.Zero) - _host.Now);
        DateTimeOffset[] measured =
        [
            new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero), new(2036, 10, 31, 23, 59, 59, TimeSpan.Zero), new(2036, 11, 1, 0, 0, 0, TimeSpan.Zero),
            new(2036, 11, 30, 23, 59, 59, TimeSpan.Zero), new(2036, 12, 1, 0, 0, 0, TimeSpan.Zero), new(2037, 1, 31, 23, 59, 59, TimeSpan.Zero),
            new(2037, 2, 1, 0, 0, 0, TimeSpan.Zero), new(2099, 12, 31, 23, 59, 59, TimeSpan.Zero),
        ];
        Assert.Equal(measured.Length, await _host.AddAsync([.. measured.Select(moment => PointHost.Ping(driver, moment))]));
        Assert.All(await _host.PointsAsync(driver), point => Assert.EndsWith(" elsewhere", point, StringComparison.Ordinal));
        var before = await RowsAsync(driver);

        Assert.Equal(3, await _host.MakeMonthsAsync());

        Assert.Equal(
            [
                "2000-01-01 00:00:00 elsewhere", "2036-10-31 23:59:59 elsewhere", "2036-11-01 00:00:00 2036_11",
                "2036-11-30 23:59:59 2036_11", "2036-12-01 00:00:00 2036_12", "2037-01-31 23:59:59 2037_01",
                "2037-02-01 00:00:00 elsewhere", "2099-12-31 23:59:59 elsewhere",
            ],
            await _host.PointsAsync(driver));
        Assert.Equal(before, await RowsAsync(driver));

        // Nothing is left to do, until the next month begins.
        Assert.Equal(0, await _host.MakeMonthsAsync());
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, await _host.MakeMonthsAsync());
        Assert.Contains("2037-02-01 00:00:00 2037_02", await _host.PointsAsync(driver));

        // Each partition has the key and the index of the table.
        Assert.Equal([2L], await database.QueryAsync<long>("SELECT count(*) FROM pg_indexes WHERE tablename = 'location_pings_2037_02'"));
        Assert.Equal(0, await _host.AddAsync([.. measured.Select(moment => PointHost.Ping(driver, moment))]));
    }

    [Fact]
    public async Task A_round_that_cannot_have_the_lock_gives_up_and_every_write_passes()
    {
        var driver = Guid.NewGuid();
        _host.Clock.Advance(new DateTimeOffset(2041, 3, 5, 0, 0, 0, TimeSpan.Zero) - _host.Now);
        await using var connection = await DatabasePools.Of(database.Connection).OpenConnectionAsync(Cancellation);
        await using (var reader = await connection.BeginTransactionAsync(Cancellation))
        {
            await using var command = new NpgsqlCommand($"SELECT count(*) FROM {Elsewhere}", connection, reader);
            await command.ExecuteScalarAsync(Cancellation);

            var watch = Stopwatch.StartNew();
            var round = _host.MakeMonthsAsync();
            // The round waits at the table by now, and this write waits behind it.
            await UntilSomebodyWaitsAsync();
            Assert.Equal(1, await _host.AddAsync(PointHost.Ping(driver, _host.Now)));
            var refusal = Assert.IsType<PostgresException>((await Assert.ThrowsAnyAsync<Exception>(() => round)).GetBaseException());

            Assert.Equal(PostgresErrorCodes.LockNotAvailable, refusal.SqlState);
            Assert.InRange(watch.Elapsed, TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(10));
            Assert.Equal(["2041-03-05 00:00:00 elsewhere"], await _host.PointsAsync(driver));
        }

        Assert.Equal(3, await _host.MakeMonthsAsync());
        Assert.Equal(["2041-03-05 00:00:00 2041_03"], await _host.PointsAsync(driver));
    }

    [Fact]
    public async Task Two_servers_that_make_the_same_months_make_each_one_once()
    {
        _host.Clock.Advance(new DateTimeOffset(2051, 1, 10, 0, 0, 0, TimeSpan.Zero) - _host.Now);
        Assert.Equal(3, (await Task.WhenAll(_host.MakeMonthsAsync(), _host.MakeMonthsAsync())).Sum());
        for (var month = 0; month < 12; month++)
        {
            _host.Clock.Advance(PointMonth.Of(_host.Now).End - _host.Now);
            Assert.Equal(1, (await Task.WhenAll(_host.MakeMonthsAsync(), _host.MakeMonthsAsync())).Sum());
        }
    }

    [Fact]
    public async Task A_server_looks_by_itself()
    {
        await using var other = await PointHost.StartAsync(database, builder => builder.ConfigureServices(services =>
            services.Configure<MonthWatchOptions>(watch => watch.Interval = TimeSpan.FromMilliseconds(20))));
        Assert.NotNull(other.Host.Services);

        for (var tries = 0; tries < 500 && (await other.PartitionsAsync()).Count < 4; tries++)
        {
            await Task.Delay(20, Cancellation);
        }

        Assert.Equal(["tracking.location_pings_2031_05", "tracking.location_pings_2031_06", "tracking.location_pings_2031_07", Elsewhere], await other.PartitionsAsync());
        // The servers of the tests do not look by themselves, and the real ones do every hour.
        Assert.Equal(TimeSpan.FromHours(1), new MonthWatchOptions().Interval);
    }

    /// <summary>A hundred times, with points of two months and of none. One batch goes in the opposite order.</summary>
    [Fact]
    public async Task Two_batches_with_the_same_points_at_one_moment_store_each_point_once()
    {
        await _host.MakeMonthsAsync();
        for (var turn = 0; turn < 100; turn++)
        {
            var driver = Guid.NewGuid();
            LocationPing[] pings =
            [
                .. Enumerable.Range(0, 10).Select(index => PointHost.Ping(driver, PointHost.Start.AddSeconds(index))),
                .. Enumerable.Range(0, 10).Select(index => PointHost.Ping(driver, PointHost.Start.AddMonths(1).AddSeconds(index))),
                .. Enumerable.Range(0, 10).Select(index => PointHost.Ping(driver, PointHost.Start.AddYears(-31).AddSeconds(index))),
            ];

            var added = await Task.WhenAll(_host.AddAsync(pings), _host.AddAsync([.. pings.Reverse()]));

            Assert.Equal((30, 30), (added.Sum(), (await _host.PointsAsync(driver)).Count));
            Assert.Equal(0, await _host.AddAsync(pings));
        }
    }

    /// <summary>A phone that lives in another century. Its points count from their arrival on, as before.</summary>
    [Theory]
    [InlineData(2000)]
    [InlineData(2099)]
    public async Task A_point_of_a_wrong_clock_is_stored_judged_and_used_as_every_other_one(int year)
    {
        await _host.MakeMonthsAsync();
        var driver = Guid.NewGuid();
        var phone = new DateTimeOffset(year, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var right = _host.Now;
        await _host.ReceiveAsync(driver, right, Point(right.AddSeconds(-60), 33.5), Point(right.AddSeconds(-55), 33.5001));

        var received = await _host.ReceiveAsync(
            driver, phone, Point(phone.AddSeconds(-10), 33.501), Point(phone.AddSeconds(-5), 33.5012), Point(phone.AddSeconds(-4), 33.5013, isMock: true));

        Assert.Equal((3, 0, 1), (received.NewPoints, received.KnownPoints, received.RefusedPoints));
        Assert.Equal(3, (await _host.PointsAsync(driver)).Count(point => point.EndsWith(" elsewhere", StringComparison.Ordinal)));
        Assert.Equal(["Accepted", "Accepted", "Mock"], await database.QueryAsync<string>(
            $"SELECT verdict FROM {Elsewhere} WHERE driver_id = '{driver}' ORDER BY measured_at"));
        // The newest one by its moment that counts, which is no matter of its partition.
        var newest = await _host.CallAsync<IDriverPlaces, DriverPlace?>(places => places.FindLastAsync(driver, Cancellation));
        Assert.Equal(new GeoPoint(33.5012, 36.3), newest!.Place);
        Assert.InRange(newest.At, right.AddSeconds(-5), right);
        // The drivers near a point, and the arrivals of the days of that phone.
        Assert.Contains(
            await _host.CallAsync<IDriverLocator, IReadOnlyList<NearDriver>>(locator => locator.FindPresentAsync(new(33.5012, 36.3), 50, 100, Cancellation)),
            near => near.DriverId == driver);
        Assert.Equal(3, (await _host.CallAsync<ILocationStore, IReadOnlyList<Arrival>>(
            store => store.ArrivalsAsync(driver, phone.AddDays(-1), phone, Cancellation))).Count);
    }

    /// <summary>The oldest point of all stands in the newest partition, and the newest one in the oldest.</summary>
    [Fact]
    public async Task The_newest_point_is_found_in_whichever_partition_it_stands()
    {
        await _host.MakeMonthsAsync();
        var (driver, other, now) = (Guid.NewGuid(), Guid.NewGuid(), _host.Now);
        await _host.AddAsync(
            PointHost.Ping(driver, now.AddMonths(2), new(33.6, 36.3), countsAt: now.AddMinutes(-3)),
            PointHost.Ping(driver, now, new(33.7, 36.3), countsAt: now.AddMinutes(-2)),
            PointHost.Ping(driver, now.AddYears(-20), new(33.8, 36.3), countsAt: now.AddMinutes(-1)),
            PointHost.Ping(driver, now.AddMonths(1), new(33.9, 36.3), PointVerdict.Speed, countsAt: now),
            PointHost.Ping(other, now.AddMonths(1), new(33.95, 36.3), countsAt: now.AddMinutes(-9)));

        var newest = await _host.CallAsync<ILocationStore, IReadOnlyList<LocationPing>>(store => store.FindNewestAsync([driver, other], Cancellation));

        Assert.Equal(
            [33.8, 33.95], newest.OrderBy(ping => ping.Place.Lat).Select(ping => ping.Place.Lat));
    }

    private static MeasuredPoint Point(DateTimeOffset measuredAt, double latitude, bool isMock = false) =>
        new() { MeasuredAt = measuredAt, Place = new(latitude, 36.3), AccuracyMetres = 6, IsMock = isMock };

    /// <summary>Every column of the points of a driver.</summary>
    private Task<List<string>> RowsAsync(Guid driver) =>
        database.QueryAsync<string>($"SELECT ping::text FROM tracking.location_pings AS ping WHERE driver_id = '{driver}' ORDER BY measured_at");

    private async Task UntilSomebodyWaitsAsync()
    {
        for (var tries = 0; tries < 500; tries++)
        {
            if (await database.QueryAsync<long>(
                $"SELECT count(*) FROM pg_locks WHERE relation = '{Elsewhere}'::regclass AND NOT granted") is [> 0])
            {
                return;
            }

            await Task.Delay(10, Cancellation);
        }

        Assert.Fail("Nobody waits for the table.");
    }
}
