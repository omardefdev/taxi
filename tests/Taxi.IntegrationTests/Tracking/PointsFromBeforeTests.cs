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

    private static async Task MigrateAsync(TaxiHost host, string? target)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TrackingDbContext>().GetService<IMigrator>()
            .MigrateAsync(target, TestContext.Current.CancellationToken);
    }

    private static Task<List<string>> IndexesAsync(string connection) => TestDatabase.QueryAsync<string>(
        connection, "SELECT indexname::text FROM pg_indexes WHERE tablename = 'location_pings' ORDER BY 1");
}
