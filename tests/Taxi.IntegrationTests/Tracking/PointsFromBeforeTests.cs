using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Domain;
using Taxi.Modules.Tracking.Infrastructure;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>What the migration says of the points that nobody judged, and that its way back works (PLAN-17 section 3.8).</summary>
public class PointsFromBeforeTests(PostgresServer postgres)
{
    [Fact]
    public async Task A_point_from_before_gets_its_moment_and_the_verdict_that_it_has_alone()
    {
        var connection = await postgres.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection);
        await host.MigrateAsync();
        await MigrateAsync(host, "PointsByTheirArrival");
        Assert.Equal(["ix_location_pings_driver_id_received_at", "pk_location_pings"], await IndexesAsync(connection));

        // The seconds of the measurement and of the sending, from the arrival on.
        var arrival = new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);
        (int Measured, int Sent, string Accuracy, bool IsMock, string Verdict)[] points =
        [
            (-90, 0, "50", false, "Accepted"),
            (-60, -120, "5", false, "Accepted"),
            (-200, -120, "5", false, "Accepted"),
            (60, 120, "51", false, "Accuracy"),
            (-10, 0, "null", false, "Accuracy"),
            (-5, 0, "90", true, "Mock"),
            (31, 0, "90", true, "Clock"),
            (30, 0, "5", false, "Accepted"),
        ];
        await TestDatabase.QueryAsync<int>(connection, string.Concat(points.Select(point =>
            $"""
            INSERT INTO tracking.location_pings (driver_id, measured_at, place, accuracy_metres, is_mock, sent_at, received_at)
            VALUES ('{Guid.Empty}', '{Text(point.Measured)}', 'POINT(36.3 33.5)', {point.Accuracy}, {point.IsMock}, '{Text(point.Sent)}', '{Text(0)}');
            """)) + "SELECT 1");

        await MigrateAsync(host, null);

        Assert.Equal(["ix_location_pings_driver_id_counts_at", "pk_location_pings"], await IndexesAsync(connection));
        await using var scope = host.Services.CreateAsyncScope();
        var kept = await scope.ServiceProvider.GetRequiredService<TrackingDbContext>().LocationPings.AsNoTracking()
            .ToDictionaryAsync(ping => ping.MeasuredAt, TestContext.Current.CancellationToken);
        Assert.Equal(points.Length, kept.Count);
        Assert.All(points, point =>
        {
            var ping = kept[arrival.AddSeconds(point.Measured)];
            // The same rule as that of a point that arrives today.
            Assert.Equal(
                (point.Verdict, PhoneClock.MomentOf(ping.MeasuredAt, ping.SentAt, ping.ReceivedAt)),
                (ping.Verdict.ToString(), ping.CountsAt));
        });

        string Text(int seconds) => Points.Text(arrival.AddSeconds(seconds));
    }

    /// <summary>AC-21-n: the table is made anew and split, and no point changes. The way back brings one table again.</summary>
    [Fact]
    public async Task Every_point_from_before_stands_in_the_partition_of_its_month()
    {
        var connection = await postgres.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection);
        await host.MigrateAsync();
        await MigrateAsync(host, "PointsWithTheirVerdict");
        Assert.Empty(await PartitionsAsync(connection));

        // By the clock of the database, which the migration asks too: the months from 14 before this one to 4 after it, and two
        // centuries that no phone should name. Two of the months before have no point.
        await TestDatabase.QueryAsync<int>(connection,
            """
            INSERT INTO tracking.location_pings (driver_id, measured_at, place, accuracy_metres, is_mock, sent_at, received_at, counts_at, verdict)
            SELECT gen_random_uuid(), moment, ST_SetSRID(ST_MakePoint(36.3 + random() / 10, 33.5), 4326)::geography, 5, number = 2, moment, now(), now(),
                CASE WHEN number = 2 THEN 'Mock' ELSE 'Accepted' END
            FROM (
                SELECT date_trunc('month', now(), 'UTC') + shift * interval '1 month' + number * interval '9 days' FROM generate_series(-14, 4) AS shift
                    CROSS JOIN generate_series(0, 2) AS number WHERE shift NOT IN (-5, -8)
                UNION ALL SELECT '2000-01-01 00:00+00' UNION ALL SELECT '2099-12-31 23:59+00') AS made (moment)
            CROSS JOIN generate_series(1, 2) AS number;
            SELECT 1
            """);
        var before = await RowsAsync(connection);
        Assert.Equal((17 * 3 * 2) + 4, before.Count);

        await MigrateAsync(host, "PointsByMonth");

        Assert.Equal(before, await RowsAsync(connection));
        // The youngest partition is the second month after the migration, whatever day it is by now.
        var partitions = await PartitionsAsync(connection);
        var month = new PointMonth(DateOnly.ParseExact(partitions[^2]["location_pings_".Length..], "yyyy_MM", CultureInfo.InvariantCulture)).Next(-2);
        string[] expected =
        [
            .. Enumerable.Range(-12, 15).Where(shift => shift is not (-5 or -8)).Select(shift => month.Next(shift).Partition),
            "location_pings_elsewhere",
        ];
        Assert.Equal(expected, partitions);
        Assert.All(
            await TestDatabase.QueryAsync<string>(connection,
                "SELECT DISTINCT to_char(measured_at AT TIME ZONE 'UTC', '\"location_pings_\"YYYY_MM') || ' ' || tableoid::regclass FROM tracking.location_pings"),
            point =>
            {
                var (own, found) = point.Split(' ') is [var one, var two] ? (one, two["tracking.".Length..]) : default;
                Assert.Equal(expected.Contains(own) ? own : "location_pings_elsewhere", found);
            });

        await MigrateAsync(host, "PointsWithTheirVerdict");
        Assert.Equal((0, before.Count), ((await PartitionsAsync(connection)).Count, (await RowsAsync(connection)).Count));
        Assert.Equal(before, await RowsAsync(connection));
        Assert.Equal(["ix_location_pings_driver_id_counts_at", "pk_location_pings"], await IndexesAsync(connection));
    }

    private static Task<List<string>> RowsAsync(string connection) => TestDatabase.QueryAsync<string>(
        connection, "SELECT ping::text FROM tracking.location_pings AS ping ORDER BY driver_id, measured_at");

    private static Task<List<string>> PartitionsAsync(string connection) => TestDatabase.QueryAsync<string>(
        connection,
        "SELECT relname::text FROM pg_inherits JOIN pg_class ON oid = inhrelid WHERE inhparent = 'tracking.location_pings'::regclass ORDER BY relname COLLATE \"C\"");

    private static async Task MigrateAsync(TaxiHost host, string? target)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TrackingDbContext>().GetService<IMigrator>()
            .MigrateAsync(target, TestContext.Current.CancellationToken);
    }

    private static Task<List<string>> IndexesAsync(string connection) => TestDatabase.QueryAsync<string>(
        connection, "SELECT indexname::text FROM pg_indexes WHERE tablename = 'location_pings' ORDER BY 1");
}
