using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Trips.Application;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-17-u: a point is where a person is. After everything that this server does with one, its coordinates are in no
/// line of a log, in no event, in no entry of the audit log and in no answer of an error.
/// </summary>
public sealed partial class PlaceLeakTests(DispatchServer fixture) : IClassFixture<DispatchServer>
{
    /// <summary>Some hundred metres from the pickup point, with digits that nothing else has.</summary>
    private static readonly GeoPoint Hidden = new(EstimateHost.Pickup.Lat + 0.000637, EstimateHost.Pickup.Lng + 0.000419);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_places_of_a_driver_are_nowhere_but_in_their_table()
    {
        var (log, errors) = (new CapturedLog(), new List<string>());
        await using var store = await StoreContainer.StartAsync();
        await using var host = await TripHost.StartAsync(fixture.Apps, builder =>
        {
            store.AddTo(builder, "leaks", TimeSpan.FromSeconds(2));
            builder.UseSetting(ChannelOverStore.Setting, "true");
            log.AddTo(builder);
        });
        await StoreSettings.UntilItIsThereAsync(host.Host);
        var (rider, driver) = (await host.RiderAsync(), await host.DriverAsync());
        var account = await host.AccountOfAsync(driver);
        await driver.PostAsync("/driver/online", new { });
        var trip = await host.SearchAsync(rider);
        await host.AcceptAsync(trip, account, await host.AddVehicleAsync());

        await using (var channel = await ChannelClient.OfAsync(rider))
        {
            // Accepted, refused by each check, and refused as a whole.
            await host.SendPlaceAsync(driver, Hidden);
            await EventHost.WaitUntilAsync(() => channel.Events.Any(message => IsHidden(message.GetRawText())));
            host.Clock.Advance(TimeSpan.FromSeconds(10));
            await host.SendPlaceAsync(driver, Hidden, isMock: true);
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await SendAsync(driver, host.Clock, HttpStatusCode.OK, point => point["accuracyMetres"] = 90);
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await SendAsync(driver, host.Clock, HttpStatusCode.OK, point => point["place"]!["lat"] = Hidden.Lat + 20);
            await SendAsync(driver, host.Clock, HttpStatusCode.BadRequest, point => point["place"]!["lat"] = Hidden.Lat + 100);
            await SendAsync(driver, host.Clock, HttpStatusCode.BadRequest, point => point["place"]!["lat"] = Text(Hidden.Lat));
            await SendAsync(driver, host.Clock, HttpStatusCode.BadRequest, point => point["accuracyMetres"] = -1);
            await SendAsync(rider, host.Clock, HttpStatusCode.NotFound, _ => { });

            // The rider reads it, and the driver arrives by it.
            Assert.True(IsHidden((await rider.AskAsync($"{TripHost.Address}/{trip}")).Text));
            Assert.Equal(HttpStatusCode.OK, (await TripHost.StepAsync(driver, trip, "arrive")).Status);

            // A write that fails.
            await host.QueryAsync<int>("ALTER TABLE tracking.location_pings RENAME TO gone; SELECT 1");
            try
            {
                host.Clock.Advance(TimeSpan.FromSeconds(1));
                await SendAsync(driver, host.Clock, HttpStatusCode.ServiceUnavailable, _ => { });
            }
            finally
            {
                await host.QueryAsync<int>("ALTER TABLE tracking.gone RENAME TO location_pings; SELECT 1");
            }

            await RoundsAsync(host);
            await store.StopAsync();
            await channel.WaitForCloseAsync();
        }

        // Without the store the same places come from the table.
        await host.SendPlaceAsync(driver, Hidden);
        Assert.True(IsHidden((await rider.AskAsync($"{TripHost.Address}/{trip}")).Text));
        await host.AdvanceAsync(TimeSpan.FromMinutes(10), rider, driver);
        await RoundsAsync(host);
        Assert.Single(await host.EventsAsync(trip, "attention_needed"));
        await host.MoveAsync(trip, TripState.Completed, account);
        // Every event was handled. The messages for the channel wait for the store.
        foreach (var module in (string[])["trips", "dispatch"])
        {
            await EventHost.WaitUntilAsync(async () => await host.QueryAsync<long>(
                $"SELECT count(*) FROM {module}.outbox_events WHERE handled_at IS NULL AND type NOT LIKE '%realtime%'") is [0L]);
        }

        // The search sees what is there.
        Assert.NotEmpty(await RowsAsync(host, "tracking.location_pings"));
        Assert.Contains(log.Lines, line => line.Contains("points could not be written", StringComparison.Ordinal));
        Assert.Contains(log.Lines, line => line.Contains("INSERT INTO tracking.location_pings", StringComparison.Ordinal));
        Assert.Equal(5, errors.Count);

        AssertClean("the log of the server", log.Lines);
        AssertClean("the answer of an error", errors);
        AssertClean("the log of the store", [await store.LogAsync()]);
        var tables = await host.QueryAsync<string>(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema', 'public') AND table_type = 'BASE TABLE'");
        Assert.All(["support.audit_entries", "trips.outbox_events", "dispatch.outbox_events", "trips.trips"], table => Assert.Contains(table, tables));
        foreach (var table in tables.Where(table => !table.StartsWith("tracking.location_pings", StringComparison.Ordinal)))
        {
            AssertClean(table, await RowsAsync(host, table));
        }

        async Task SendAsync(Identity.AppUser user, TestClock clock, HttpStatusCode expected, Action<JsonNode> change)
        {
            var point = Points.Point(clock.GetUtcNow());
            point["place"] = new JsonObject { ["lat"] = Hidden.Lat, ["lng"] = Hidden.Lng };
            change(point);
            var answer = await user.SendAsync(Points.BatchOf(clock.GetUtcNow(), [point]));
            Assert.Equal(expected, answer.Status);
            if (expected != HttpStatusCode.OK)
            {
                errors.Add(answer.Text);
            }
        }
    }

    /// <summary>A random hash held the digits of the longitude once, and the test failed for it.</summary>
    [Fact]
    public void The_search_finds_each_form_of_a_place_and_takes_no_random_bytes_for_one()
    {
        var (lat, lng) = (Text(Hidden.Lat), Text(Hidden.Lng));
        Assert.All(
            [
                $"{{\"lat\":{lat}}}", $"POINT({lng} {lat})", $"{lat}0000001", lat.Replace('.', ','), lng.Replace(".", "", StringComparison.Ordinal),
                $"\\\\x0101000020E6100000{AsBytes[1]}{AsBytes[0]}", AsBytes[0].ToLowerInvariant(),
            ],
            text => Assert.True(IsHidden(text), text));
        var digits = lng.Replace(".", "", StringComparison.Ordinal);
        Assert.All(
            [
                $"{{\"code_hash\":\"\\\\x9f{digits}c0a7e21b6d5f43988a10fe77b2c4d6e8f90a1b2c3d4e5f60718293a4b5\"}}",
                $"0f1a2b3c-4b1c-4d2e-8f1a-9{digits}c0a", "4bf92f35" + digits + "a6a3ce929d0e0e47",
            ],
            text => Assert.False(IsHidden(text), text));
    }

    private static async Task RoundsAsync(TripHost host)
    {
        await host.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        await host.CallAsync<LostSignals>(round => round.RunAsync(Cancellation));
    }

    private static async Task<List<string>> RowsAsync(TripHost host, string table) =>
        (await host.QueryAsync<string>($"SELECT row_to_json(row)::text FROM {table} row")).Where(row => table != "tracking.location_pings" || IsHidden(row)).ToList();

    /// <summary>As the database shows a point that nobody asked it to translate.</summary>
    private static readonly string[] AsBytes =
        [Convert.ToHexString(BitConverter.GetBytes(Hidden.Lat)), Convert.ToHexString(BitConverter.GetBytes(Hidden.Lng))];

    private static string Text(double degrees) => degrees.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// With a point, with the comma of another culture, or without either. Six decimals, however the number was rounded.
    /// The digits of a hash and of an identifier are no number, and a place among bytes is found by its own.
    /// </summary>
    private static bool IsHidden(string text) => HiddenDigits().IsMatch(RandomBytes().Replace(text, "#"))
        || Array.Exists(AsBytes, bytes => text.Contains(bytes, StringComparison.OrdinalIgnoreCase));

    private static void AssertClean(string place, IReadOnlyList<string> texts) =>
        Assert.False(texts.Any(IsHidden), $"A coordinate is in {place}");

    [GeneratedRegex(@"[0-9]{2,3}[.,]?(050637|050419)", RegexOptions.CultureInvariant)]
    private static partial Regex HiddenDigits();

    [GeneratedRegex("[0-9a-f]{32,}|[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex RandomBytes();
}
