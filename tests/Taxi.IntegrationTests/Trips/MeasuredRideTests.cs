using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-21-d, AC-21-e, AC-21-g, AC-21-h, AC-21-i and AC-21-m: a ride ends at its press, and its final fare counts the way that
/// was driven. The estimate is 380 for 10 km, a kilometre costs 20, and a minute 5.
/// </summary>
public sealed class MeasuredRideTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private readonly PlayedRoads _roads = new();
    private TripHost _host = null!;

    private DateTimeOffset Now => _host.Clock.GetUtcNow();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>C-15/AC-1, and C-15/AC-4: the version that came during the ride changes nothing.</summary>
    [Fact]
    public async Task The_fare_counts_the_matched_way_with_the_version_of_the_estimate()
    {
        var ride = await RideAsync();
        await _host.Catalog.AddRuleAsync(_host.Type, flagFall: 900);
        await UntilAsync(ride, minutes: 20);
        await _host.DriveAsync(ride.Driver, metres: 11_499.5);
        _roads.MatchedMetres = 12_000;

        var fare = FareOf(await StepAsync(ride.Driver, ride.Trip, "end"));

        Assert.Equal(("440.00", "Matched", 12_000, 1200), fare);
        var trip = await TripRows.ReadAsync(_host.Host, ride.Trip);
        Assert.Equal((12_000, 11_500, 90, 181, 181, 0), (trip.MatchedMetres, trip.CleanedMetres, trip.MatchConfidence, trip.TracePoints, trip.CleanedPoints, trip.BridgedGaps));
        Assert.Equal(["Planned Matched"], await _host.QueryAsync<string>($"SELECT distance_method || ' ' || measured_method FROM trips.trips WHERE id = '{ride.Trip}'"));
    }

    /// <summary>C-15/AC-2, and the changed limit of the confidence.</summary>
    [Fact]
    public async Task A_weak_match_leaves_the_cleaned_points_until_the_limit_changes()
    {
        (_roads.Confidence, _roads.MatchedMetres) = (0.4, 9_000);
        var first = await RideAsync();
        await UntilAsync(first, minutes: 20);
        await _host.DriveAsync(first.Driver, metres: 7_999.5);
        Assert.Equal(("360.00", "CleanedPoints", 8_000, 1200), FareOf(await StepAsync(first.Driver, first.Trip, "end")));

        await _host.SetAsync("cfg.fare.match_confidence_min_pct", "40");
        var second = await RideAsync();
        await UntilAsync(second, minutes: 20);
        await _host.DriveAsync(second.Driver, metres: 7_999.5);
        Assert.Equal(("380.00", "Matched", 9_000, 1200), FareOf(await StepAsync(second.Driver, second.Trip, "end")));
    }

    /// <summary>AC-21-m: the parts of the fare, the invoice, and what an app reads, for each of the three methods.</summary>
    [Theory]
    [InlineData("Planned", 10_000)]
    [InlineData("Matched", 8_123)]
    [InlineData("CleanedPoints", 9_000)]
    public async Task The_parts_add_up_and_the_invoice_has_the_metres_that_counted(string method, int metres)
    {
        var ride = await RideAsync();
        (_roads.Confidence, _roads.MatchedMetres) = (method == "Matched" ? 0.9 : 0.1, 8_123);
        await UntilAsync(ride, minutes: 20);
        if (method != "Planned")
        {
            await _host.DriveAsync(ride.Driver, metres: 8_999.5);
        }

        var answer = await StepAsync(ride.Driver, ride.Trip, "end");

        var fare = answer.Json.GetProperty("finalFare");
        Assert.Equal((method, metres), (fare.GetProperty("distanceMethod").GetString(), fare.GetProperty("distanceMetres").GetInt32()));
        Assert.Equal(AmountOf(fare.GetProperty("total")), "flagFall distance time minimum rounding".Split(' ').Sum(part => AmountOf(fare.GetProperty(part))));
        Assert.Equal(metres * 20 / 1000m, AmountOf(fare.GetProperty("distance")), 2);

        var paid = await ride.Driver.PostOnceAsync($"{Address}/{ride.Trip}/cash-payment", Guid.NewGuid(), new { received = fare.GetProperty("total") });
        Assert.True(paid.Status == HttpStatusCode.OK, paid.Text);
        var invoice = (await ride.Rider.AskAsync($"{Address}/{ride.Trip}/invoice")).Json;
        Assert.Equal(metres, invoice.GetProperty("distanceMetres").GetInt32());
        Assert.Equal(fare.GetProperty("total").ToString(), invoice.GetProperty("total").ToString());

        // No app reads what else the measurement saw.
        foreach (var text in (string[])[answer.Text, invoice.ToString(), (await ride.Rider.AskAsync($"{Address}/{ride.Trip}")).Text])
        {
            Assert.All(["onfidence", "matchedMetres", "cleanedMetres", "tracePoints", "ridgedGaps"], word => Assert.DoesNotContain(word, text, StringComparison.Ordinal));
        }
    }

    /// <summary>C-15/AC-8: 20 minutes of a ride, whose end arrives four minutes after its press.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10)]
    public async Task A_ride_ends_at_its_press_and_its_payment_waits_from_the_arrival(int minutesAway)
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 20);
        await _host.DriveAsync(ride.Driver);
        var pressed = Now;
        await UntilAsync(ride, minutes: 24);
        // He is on his next way already, and this is none of the rider's.
        await _host.SendPlaceAsync(ride.Driver, FromPickup(12_000));

        var answer = await StepAsync(ride.Driver, ride.Trip, "end", new
        {
            pressedAt = Points.Text(pressed.AddMinutes(minutesAway)),
            sentAt = Points.Text(Now.AddMinutes(minutesAway)),
        });

        Assert.Equal(("400.00", "Matched", 10_000, 1200), FareOf(answer));
        Assert.Equal(pressed, answer.Json.GetProperty("moments").GetProperty("endedAt").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
        var trip = await TripRows.ReadAsync(_host.Host, ride.Trip);
        Assert.Equal((181, Now), (trip.TracePoints, trip.EndReceivedAt));
        Assert.Equal([Now], await _host.QueryAsync<DateTimeOffset>($"SELECT happened_at FROM trips.trip_events WHERE trip_id = '{ride.Trip}' AND step = 'End'"));

        // 15 minutes after the arrival, and not after the press.
        _host.Clock.Advance(TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds(1));
        Assert.Equal(0, await CountLateAsync());
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, await CountLateAsync());

        async Task<int> CountLateAsync()
        {
            await _host.Catalog.CallAsync<LatePayments, int>(late => late.RunAsync(Cancellation));
            return (await _host.EventsAsync(ride.Trip, "attention_needed")).Count(news => news.GetProperty("reason").GetString() == "PaymentNotConfirmed");
        }
    }

    [Theory]
    [InlineData("no body")]
    [InlineData("a body of no length")]
    [InlineData("null")]
    [InlineData("an empty body")]
    [InlineData("null for both")]
    [InlineData("before the start")]
    [InlineData("after its sending")]
    public async Task Without_a_press_that_can_be_believed_the_ride_ends_at_the_arrival(string what)
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 20);
        await _host.DriveAsync(ride.Driver);
        var path = $"{Address}/{ride.Trip}/end";

        var answer = what switch
        {
            "no body" => await ride.Driver.PostNothingAsync(path),
            "a body of no length" => await ride.Driver.PostTextAsync(path, ""),
            "null" => await ride.Driver.PostTextAsync(path, "null"),
            "an empty body" => await ride.Driver.PostAsync(path, new { }),
            "null for both" => await ride.Driver.PostAsync(path, new { pressedAt = (string?)null, sentAt = (string?)null }),
            "before the start" => await ride.Driver.PostAsync(path, new { pressedAt = Points.Text(ride.StartedAt.AddSeconds(-1)), sentAt = Points.Text(Now) }),
            _ => await ride.Driver.PostAsync(path, new { pressedAt = Points.Text(Now.AddSeconds(1)), sentAt = Points.Text(Now) }),
        };

        Assert.Equal(("400.00", "Matched", 10_000, 1200), FareOf(answer));
        Assert.Equal(Now, answer.Json.GetProperty("moments").GetProperty("endedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Half_a_press_is_refused_at_the_half_that_is_missing()
    {
        var ride = await RideAsync();
        foreach (var (body, field) in ((object, string)[])[(new { pressedAt = Points.Text(Now) }, "sentAt: required"), (new { sentAt = Points.Text(Now) }, "pressedAt: required")])
        {
            var answer = await StepAsync(ride.Driver, ride.Trip, "end", body);
            Assert.Equal(("400 common.validation_failed", field), (AppUser.Short(answer), string.Join(", ", answer.FieldErrors())));
        }

        Assert.Equal("400 common.validation_failed", AppUser.Short(await StepAsync(ride.Driver, ride.Trip, "end", new { pressedAt = "yesterday", sentAt = Points.Text(Now) })));
        Assert.Equal(TripState.InProgress, (await TripRows.ReadAsync(_host.Host, ride.Trip)).State);
    }

    [Fact]
    public async Task Staff_end_a_ride_at_the_arrival_and_with_the_measured_way()
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 20);
        await _host.DriveAsync(ride.Driver);
        _roads.MatchedMetres = 12_000;

        await _host.CallAsync<IStaffTrips>(trips => trips.EndAsync(
            CatalogCalls.StaffWith(Permissions.Trips.TripAssist), ride.Trip, "الهاتف معطل", Cancellation));

        var trip = await TripRows.ReadAsync(_host.Host, ride.Trip);
        Assert.Equal((440m, DistanceMethod.Matched, Now, Now), (trip.FinalFare, trip.DistanceMethod, trip.EndedAt, trip.EndReceivedAt));
    }

    /// <summary>AC-21-e and C-15/AC-7: what comes at another time, or from another driver, is no part of the fare.</summary>
    [Fact]
    public async Task Only_the_points_of_the_ride_count_and_nothing_after_its_end_changes_the_fare()
    {
        var before = await _host.DriverAsync();
        var driver = await _host.DriverAsync();
        var rider = await _host.RiderAsync();
        var trip = await _host.SearchAsync(rider);
        await _host.MoveAsync(trip, TripState.Accepted, await _host.AccountOfAsync(before));
        await _host.GiveBackAsync(trip, await _host.AccountOfAsync(before));
        // The way to the rider.
        await _host.DriveAsync(driver, metres: 3_000, steps: 50);
        await _host.MoveAsync(trip, TripState.InProgress, await _host.AccountOfAsync(driver));
        _host.Catalog.Maps.Routes.Reply = _roads.ReplyAsync;
        await _host.AdvanceAsync(TimeSpan.FromMinutes(20), before, driver, rider);
        await _host.DriveAsync(before, metres: 5_000);
        await _host.DriveAsync(driver, metres: 4_999.5);

        Assert.Equal(("300.00", "Matched", 5_000, 1200), FareOf(await StepAsync(driver, trip, "end")));

        // One point of the ride comes too late, a second end is refused, and so is one after the completion.
        await _host.SendPlaceAsync(driver, FromPickup(9_000), age: TimeSpan.FromMinutes(17));
        Assert.Equal("409 trips.invalid_transition", AppUser.Short(await StepAsync(driver, trip, "end")));
        var paid = await driver.PostOnceAsync($"{Address}/{trip}/cash-payment", Guid.NewGuid(), new { received = new { amount = "300.00", currency = "SYP" } });
        Assert.True(paid.Status == HttpStatusCode.OK, paid.Text);
        Assert.Equal("409 trips.invalid_transition", AppUser.Short(await StepAsync(driver, trip, "end")));
        Assert.Equal(("300.00", "Matched", 5_000, 1200), FareOf(await rider.AskAsync($"{Address}/{trip}")));
    }

    /// <summary>AC-21-l and C-15/AC-5: 16 km in 16 minutes cost 500, and the estimate was 380.</summary>
    [Fact]
    public async Task A_fare_that_is_far_from_its_estimate_is_told_once_and_the_answer_has_both_amounts()
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 16);
        await _host.DriveAsync(ride.Driver, metres: 15_999.5);

        var answer = await StepAsync(ride.Driver, ride.Trip, "end");

        Assert.Equal(("500.00", "Matched", 16_000, 960), FareOf(answer));
        Assert.Equal("380.00", answer.Json.GetProperty("estimatedFare").GetProperty("amount").GetString());
        Assert.Equal(["FareDifference"], await AttentionAsync(ride.Trip));
        Assert.Equal(["AwaitingPayment"], await _host.QueryAsync<string>($"SELECT state FROM trips.trips WHERE id = '{ride.Trip}'"));
        // The two of them hear of the new state alone, as before.
        Assert.Equal(["TripStatusChanged", "TripStatusChanged"], await _host.QueryAsync<string>(
            $"""
            SELECT body ->> 'type' FROM trips.outbox_events
            WHERE type = 'trips.realtime_message.sent.v1' AND body::text LIKE '%{ride.Trip}%'
                AND sequence >= (SELECT row_version FROM trips.trips WHERE id = '{ride.Trip}')
            """));
    }

    [Theory]
    [InlineData(16, 32, false)]
    [InlineData(16, 31, true)]
    [InlineData(6, 21, true)]
    [InlineData(6, 22, false)]
    public async Task The_percent_of_the_setting_counts_when_the_ride_ends(int kilometres, int percent, bool isTold)
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 16);
        await _host.DriveAsync(ride.Driver, metres: (kilometres * 1000) - 0.5);
        await _host.SetAsync("cfg.fare.difference_alert_pct", $"{percent}");

        // 500 is 31.6 percent more than 380, and 300 is 21.05 percent less.
        Assert.Equal(kilometres == 16 ? "500.00" : "300.00", FareOf(await StepAsync(ride.Driver, ride.Trip, "end")).Total);
        Assert.Equal(isTold ? ["FareDifference"] : [], await AttentionAsync(ride.Trip));
    }

    /// <summary>AC-21-k: no point, points that do not count, and a vehicle that stood.</summary>
    [Fact]
    public async Task A_ride_without_a_usable_point_counts_as_planned_and_is_told()
    {
        var ride = await RideAsync();
        await UntilAsync(ride, minutes: 16);
        var place = FromPickup(500);
        await _host.SendPlaceAsync(ride.Driver, place, isMock: true);
        Assert.Equal(("380.00", "Planned", 10_000, 960), FareOf(await StepAsync(ride.Driver, ride.Trip, "end")));
        Assert.Equal(["NoUsablePoints"], await AttentionAsync(ride.Trip));

        // An hour without a point costs 600.
        var both = await RideAsync();
        await UntilAsync(both, minutes: 60);
        Assert.Equal(("600.00", "Planned", 10_000, 3600), FareOf(await StepAsync(both.Driver, both.Trip, "end")));
        Assert.Equal(["FareDifference", "NoUsablePoints"], await AttentionAsync(both.Trip));

        var standing = await RideAsync();
        await UntilAsync(standing, minutes: 40);
        await _host.DriveAsync(standing.Driver, metres: 10);
        var asked = _host.Catalog.Maps.Routes.Questions.Count;
        Assert.Equal(("300.00", "CleanedPoints", 0, 2400), FareOf(await StepAsync(standing.Driver, standing.Trip, "end")));
        Assert.Empty(await AttentionAsync(standing.Trip));
        Assert.Equal(asked, _host.Catalog.Maps.Routes.Questions.Count);
    }

    /// <summary>AC-21-i and C-15/AC-3: without the route service every end has its fare, and after five failures none waits.</summary>
    [Fact]
    public async Task Without_the_route_service_the_cleaned_points_count_and_no_end_fails()
    {
        var rides = new List<Ride>();
        for (var number = 0; number < 6; number++)
        {
            rides.Add(await RideAsync());
        }

        await UntilAsync(rides[0], minutes: 20);
        foreach (var ride in rides)
        {
            Assert.Equal(HttpStatusCode.OK, (await ride.Driver.RefreshAsync()).Status);
            await _host.DriveAsync(ride.Driver, metres: 8_999.5);
        }

        var maps = _host.Catalog.Maps;
        maps.Routes.Reply = PlayedMapService.Break();
        foreach (var ride in rides)
        {
            var asked = maps.Routes.Questions.Count;
            var watch = Stopwatch.StartNew();
            Assert.Equal(("380.00", "CleanedPoints", 9_000, 1200), FareOf(await StepAsync(ride.Driver, ride.Trip, "end")));

            Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(5));
            // The sixth one meets the pause.
            Assert.Equal(ride != rides[5], maps.Routes.Questions.Count > asked);
        }

        Assert.Equal(5, maps.Warnings().Count);
        Assert.DoesNotContain(maps.Log.Lines, line => line.Contains("33.05", StringComparison.Ordinal));
    }

    /// <summary>AC-21-i: an end with 360 points, with a service that answers at once.</summary>
    [Fact]
    public async Task An_end_with_360_points_is_quick()
    {
        var rides = new List<(AppUser Driver, Guid Trip)>();
        for (var number = 0; number < 15; number++)
        {
            var driver = await _host.DriverAsync();
            var trip = await TripRows.SearchAsync(_host.Host, Now, fareRule: _host.Rule);
            await _host.MoveAsync(trip, TripState.InProgress, await _host.AccountOfAsync(driver));
            rides.Add((driver, trip));
        }

        _host.Catalog.Maps.Routes.Reply = _roads.ReplyAsync;
        await _host.AdvanceAsync(TimeSpan.FromMinutes(31), [.. rides.Select(ride => ride.Driver)]);
        var times = new List<double>();
        foreach (var (driver, trip) in rides)
        {
            await _host.DriveAsync(driver, metres: 15_000, steps: 359);
            var watch = Stopwatch.StartNew();
            var answer = await StepAsync(driver, trip, "end");
            times.Add(watch.Elapsed.TotalMilliseconds);
            Assert.Equal("Matched", FareOf(answer).Method);
        }

        times.Sort();
        TestContext.Current.TestOutputHelper?.WriteLine(string.Create(CultureInfo.InvariantCulture, $"median {times[7]:F1} ms, worst {times[^1]:F1} ms"));
        Assert.InRange(times[7], 0, 300);
    }

    private async Task<List<string?>> AttentionAsync(Guid trip) =>
        [.. (await _host.EventsAsync(trip, "attention_needed")).Select(news => news.GetProperty("reason").GetString()).Order(StringComparer.Ordinal)];

    private static decimal AmountOf(JsonElement money) => decimal.Parse(money.GetProperty("amount").GetString()!, CultureInfo.InvariantCulture);

    private static (string Total, string Method, int Metres, int Seconds) FareOf(Answer answer)
    {
        Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        var fare = answer.Json.GetProperty("finalFare");
        return (fare.GetProperty("total").GetProperty("amount").GetString()!, fare.GetProperty("distanceMethod").GetString()!,
            fare.GetProperty("distanceMetres").GetInt32(), fare.GetProperty("durationSeconds").GetInt32());
    }

    /// <summary>A ride that began now. From now on the played roads answer.</summary>
    private async Task<Ride> RideAsync()
    {
        _host.Catalog.Answer(10_000, 960);
        var (driver, rider) = (await _host.DriverAsync(), await _host.RiderAsync());
        var trip = await _host.SearchAsync(rider);
        var started = (await _host.MoveAsync(trip, TripState.InProgress, await _host.AccountOfAsync(driver))).StartedAt!.Value;
        _host.Catalog.Maps.Routes.Reply = _roads.ReplyAsync;
        return new(driver, rider, trip, started);
    }

    /// <summary>Moves the clock to so many minutes after the start of a ride.</summary>
    private Task UntilAsync(Ride ride, int minutes) => _host.AdvanceAsync(ride.StartedAt.AddMinutes(minutes) - Now, ride.Driver, ride.Rider);

    private sealed record Ride(AppUser Driver, AppUser Rider, Guid Trip, DateTimeOffset StartedAt);
}
