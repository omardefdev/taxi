using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-21-u: the trace of a ride is where a person was. After the end of rides by each method, both alerts, the act of staff
/// and a compaction, no place of a trace is anywhere but in the points, in the tracks and in the message that shows a car.
/// </summary>
public sealed partial class TraceLeakTests(DispatchServer fixture) : IClassFixture<DispatchServer>
{
    private const int Steps = 120;

    /// <summary>Digits of a longitude that nothing else has.</summary>
    private static readonly double Lng = Math.Round(EstimateHost.Pickup.Lng + 0.000419, 6);

    /// <summary>The degrees of every place of every trace in millionths, which each writing of a number begins with.</summary>
    private static readonly HashSet<string> Digits = [Text(Lng), .. Enumerable.Range(0, Steps + 1).Select(step => Text(LatAt(step)))];

    /// <summary>As the database shows a point that nobody asked it to translate.</summary>
    private static readonly string LngAsBytes = Convert.ToHexString(BitConverter.GetBytes(Lng));

    private readonly CapturedLog _log = new();
    private readonly PlayedRoads _roads = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_places_of_a_trace_are_nowhere_but_in_the_points_and_in_the_tracks()
    {
        await using var host = await TripHost.StartAsync(fixture.Apps, _log.AddTo);
        var maps = host.Catalog.Maps.Routes;
        var answers = new List<string>();
        var heard = new List<string>();
        // The points of the rides have the partition of their month, as on a server that looks ahead.
        Assert.True(await host.Catalog.CallAsync<MonthsAhead, int>(round => round.RunAsync(Cancellation)) > 0);
        var month = PointMonth.Of(host.Clock.GetUtcNow()).Partition;

        // One end with each method, one while the route service fails, and one whose answer nobody can read.
        (_roads.Confidence, _roads.MatchedMetres) = (0.9, 25_000);
        var matched = await RideAsync();
        (_roads.Confidence, _roads.MatchedMetres) = (0.1, null);
        await RideAsync(hasGap: true);
        await RideAsync(isDriven: false);
        await RideAsync(reply: PlayedMapService.Body(HttpStatusCode.InternalServerError, "no"));
        await RideAsync(reply: PlayedMapService.Body(HttpStatusCode.OK, "{\"code\":\"Ok\",\"matchings\":7}"));
        Assert.Equal(
            ["CleanedPoints", "CleanedPoints", "CleanedPoints", "Matched", "Planned"],
            await host.QueryAsync<string>("SELECT measured_method FROM trips.trips WHERE measured_method IS NOT NULL ORDER BY 1"));

        // Both alerts reached the module of the messages.
        await EventHost.WaitUntilAsync(async () => await host.QueryAsync<long>(
            """
            SELECT (SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL)
            """) is [0L]);
        foreach (var reason in (string[])["FareDifference", "NoUsablePoints"])
        {
            Assert.NotEmpty(await host.QueryAsync<string>($"SELECT body::text FROM trips.outbox_events WHERE body::text LIKE '%{reason}%'"));
        }

        // Staff read the trace before the compaction and after it. One month is compacted, and a second one differs from its tracks.
        var staff = CatalogCalls.StaffWith([.. RoleTable.Of("OperationsSupervisor")]);
        Assert.Equal(Steps + 1, await TraceAsync());
        await host.QueryAsync<int>(
            """
            CREATE FUNCTION tracking.spoil() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                NEW.points := set_byte(NEW.points, octet_length(NEW.points) - 1, get_byte(NEW.points, octet_length(NEW.points) - 1) + 2);
                RETURN NEW;
            END
            $$;
            CREATE TRIGGER spoiled BEFORE INSERT OR UPDATE ON tracking.location_tracks FOR EACH ROW EXECUTE FUNCTION tracking.spoil();
            SELECT 1
            """);
        Assert.Contains(await CompactAsync(), run => run.Partition == month && run.Result == CompactionResult.Differs);
        Assert.Contains(_log.Lines, line => line.Contains("differ from their tracks", StringComparison.Ordinal));
        // The points stand beside their spoiled track, and what counts is the points.
        Assert.Equal(Steps + 1, await TraceAsync());
        // A person looks, takes the cause away and gives the month back to the compaction.
        await host.QueryAsync<int>(
            """
            DROP TRIGGER spoiled ON tracking.location_tracks; DROP FUNCTION tracking.spoil();
            DELETE FROM tracking.compaction_runs WHERE result = 'Differs'; SELECT 1
            """);
        Assert.Contains(await CompactAsync(), run => run.Partition == month && run is { Result: CompactionResult.Compacted, Tracks: > 0 });
        Assert.Equal(Steps + 1, await TraceAsync());

        // The search sees what is there: the message that shows the car, the tables of the points, and what was written of them.
        Assert.Contains(heard, IsPlace);
        Assert.Contains(_log.Lines, line => line.Contains("INSERT INTO tracking.location_tracks", StringComparison.Ordinal));
        Assert.Contains(_log.Lines, line => line.Contains("UNION ALL", StringComparison.Ordinal));
        Assert.True(IsPlace(Text(Lng)) && IsPlace($"POINT({Lng.ToString(CultureInfo.InvariantCulture)} 33.5)") && IsPlace(LngAsBytes + "00"));

        AssertClean("the log of the server", _log.Lines);
        AssertClean("an answer of an end", answers);
        var tables = await host.QueryAsync<string>(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema', 'public') AND table_type = 'BASE TABLE'");
        Assert.All(
            (string[])["trips.outbox_events", "messaging.outbox_events", "support.audit_entries", "trips.kept_answers", "tracking.compaction_runs", "trips.trips"],
            table => Assert.Contains(table, tables));
        foreach (var table in tables.Where(table => !table.StartsWith("tracking.location_", StringComparison.Ordinal)))
        {
            var rows = await host.QueryAsync<string>($"SELECT row_to_json(row)::text FROM {table} row");
            // The one place in a message is the one of the car.
            AssertClean(table, [.. rows.Where(row => !row.Contains("DriverLocationUpdated", StringComparison.Ordinal))]);
        }

        AssertClean("the messages of the channel", [.. heard.Where(message => !message.Contains("DriverLocationUpdated", StringComparison.Ordinal))]);

        async Task<int> TraceAsync() =>
            (await host.Catalog.CallAsync<IStaffTrips, StaffTripTrace>(trips => trips.OpenTraceAsync(staff, matched, Cancellation))).Points.Count;

        async Task<IReadOnlyList<CompactionRun>> CompactAsync()
        {
            var now = host.Clock.GetUtcNow();
            host.Clock.Advance(new DateTimeOffset(now.AddMonths(2).AddDays(3).UtcDateTime.Date, TimeSpan.Zero).AddHours(-1.5) - now);
            return await host.Catalog.CallAsync<Compaction, IReadOnlyList<CompactionRun>>(round => round.RunAsync(Cancellation));
        }

        async Task<Guid> RideAsync(bool isDriven = true, bool hasGap = false, RequestDelegate? reply = null)
        {
            host.Catalog.Answer(10_000, 960);
            var (rider, driver) = (await host.RiderAsync(), await host.DriverAsync());
            var trip = await host.SearchAsync(rider);
            await host.MoveAsync(trip, TripState.InProgress, await host.AccountOfAsync(driver));
            maps.Reply = reply ?? _roads.ReplyAsync;
            await host.AdvanceAsync(TimeSpan.FromMinutes(20), rider, driver);
            await using var channel = await ChannelClient.OfAsync(rider);
            if (isDriven)
            {
                var now = host.Clock.GetUtcNow();
                var points = Enumerable.Range(0, Steps + 1).Where(step => !hasGap || step is < 40 or > 60).Select(step =>
                {
                    var point = Points.Point(now.AddSeconds((step - Steps) * 5));
                    point["place"] = new JsonObject { ["lat"] = LatAt(step), ["lng"] = Lng };
                    return point;
                });
                Assert.Equal(HttpStatusCode.OK, (await driver.SendAsync(Points.BatchOf(now, points))).Status);
                await EventHost.WaitUntilAsync(() => channel.Events.Any(message => IsPlace(message.GetRawText())));
            }

            var ended = await TripHost.StepAsync(driver, trip, "end");
            Assert.True(ended.Status == HttpStatusCode.OK, ended.Text);
            answers.Add(ended.Text);
            var paid = await driver.PostOnceAsync($"{TripHost.Address}/{trip}/cash-payment", Guid.NewGuid(), new { received = ended.Json.GetProperty("finalFare").GetProperty("total") });
            Assert.True(paid.Status == HttpStatusCode.OK, paid.Text);
            await EventHost.WaitUntilAsync(() => channel.Events.Any(message => message.GetRawText().Contains("Completed", StringComparison.Ordinal)));
            heard.AddRange(channel.Events.Select(message => message.GetRawText()));
            return trip;
        }
    }

    /// <summary>50 metres a step to the north, with six decimals.</summary>
    private static double LatAt(int step) => Math.Round(EstimateHost.Pickup.Lat + 0.000637 + (step * 0.000451), 6);

    private static string Text(double degrees) => Math.Round(degrees * 1_000_000).ToString(CultureInfo.InvariantCulture);

    private static bool IsPlace(string text) => text.Contains(LngAsBytes, StringComparison.OrdinalIgnoreCase)
        || Degrees().Matches(text).Any(match => Digits.Contains(match.Groups[1].Value + match.Groups[2].Value));

    private static void AssertClean(string place, IReadOnlyList<string> texts) =>
        Assert.False(texts.Any(IsPlace), $"A place of a trace is in {place}");

    /// <summary>Degrees with six decimals, with a point, with the comma of another culture, or without either.</summary>
    [GeneratedRegex("(?<![0-9])(3[0-9])[.,]?([0-9]{6})", RegexOptions.CultureInvariant)]
    private static partial Regex Degrees();
}
