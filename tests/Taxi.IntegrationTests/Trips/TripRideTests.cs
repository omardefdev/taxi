using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-i, AC-16-j and AC-16-k: the driver arrives, starts the ride and ends it (F-08, PLAN-16 section 3.9).</summary>
public sealed class TripRideTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string TooFar = "409 trips.not_at_pickup";
    private const string WrongState = "409 trips.invalid_transition";

    private readonly CapturedLog _log = new();
    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server, builder =>
    {
        PlayedCodes.AddTo(builder);
        _log.AddTo(builder);
    });

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // Arrive

    [Fact]
    public async Task A_driver_who_is_near_arrives()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        await _host.SendPlaceAsync(driver, FromPickup(100));

        // F-08/AC-4.
        var answer = await StepAsync(driver, id, "arrive");

        Assert.Equal((HttpStatusCode.OK, "Arrived", "4"), (answer.Status, answer.Member("state"), answer.Member("sequence")));
        Assert.Equal(_host.Clock.GetUtcNow(), answer.Json.GetProperty("moments").GetProperty("arrivedAt").GetDateTimeOffset());
        Assert.Single(await _host.EventsAsync(id, "driver_arrived"));
        Assert.Equal(WrongState, AppUser.Short(await StepAsync(driver, id, "arrive")));
    }

    [Fact]
    public async Task A_driver_who_is_far_learns_how_far()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        await _host.SendPlaceAsync(driver, FromPickup(400));

        // F-08/AC-5.
        var answer = await StepAsync(driver, id, "arrive");

        Assert.Equal((TooFar, "400"), (AppUser.Short(answer), answer.Member("distanceMetres")));
        Assert.Equal((TripState.Accepted, 3), await StateAsync(id));
    }

    [Theory]
    [InlineData(149.5, "200", null)]
    [InlineData(150.5, TooFar, "151")]
    public async Task The_radius_is_the_edge(double metres, string expected, string? distance)
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        await _host.SendPlaceAsync(driver, FromPickup(metres));

        var answer = await StepAsync(driver, id, "arrive");

        Assert.Equal((expected, distance), (AppUser.Short(answer), answer.Member("distanceMetres")));
    }

    [Fact]
    public async Task Only_a_fresh_place_that_is_no_mock_location_counts()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        await AssertUnknownAsync();

        // The phone kept this one for two minutes before it sent it.
        await _host.SendPlaceAsync(driver, FromPickup(10), age: TimeSpan.FromMinutes(2));
        await AssertUnknownAsync();

        await _host.SendPlaceAsync(driver, FromPickup(10), isMock: true);
        await AssertUnknownAsync();

        // This one is too old by the time on its way and on the server together.
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        await _host.SendPlaceAsync(driver, FromPickup(10), age: TimeSpan.FromSeconds(30));
        _host.Clock.Advance(TimeSpan.FromSeconds(31));
        await AssertUnknownAsync();

        // The newest place counts, also when an older one arrives after it.
        await _host.SendPlaceAsync(driver, FromPickup(499.5));
        await _host.SendPlaceAsync(driver, FromPickup(10), age: TimeSpan.FromSeconds(20));
        Assert.Equal("500", (await StepAsync(driver, id, "arrive")).Member("distanceMetres"));
        // A mock location after it changes nothing.
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        await _host.SendPlaceAsync(driver, FromPickup(10), isMock: true);
        Assert.Equal("500", (await StepAsync(driver, id, "arrive")).Member("distanceMetres"));

        await _host.SendPlaceAsync(driver, FromPickup(20), age: TimeSpan.FromMilliseconds(500));
        _host.Clock.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "arrive")));

        async Task AssertUnknownAsync()
        {
            var answer = await StepAsync(driver, id, "arrive");
            Assert.Equal((TooFar, null), (AppUser.Short(answer), answer.Member("distanceMetres")));
        }
    }

    [Fact]
    public async Task The_radius_is_the_one_of_the_request()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        await _host.SetAsync("cfg.trip.arrival_radius_m", "1000");
        await _host.SendPlaceAsync(driver, FromPickup(400));

        Assert.Equal(TooFar, AppUser.Short(await StepAsync(driver, id, "arrive")));
    }

    [Fact]
    public async Task Another_driver_who_stands_there_does_not_help()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);
        var other = await _host.DriverAsync();
        await _host.SendPlaceAsync(other, FromPickup(0));

        Assert.Equal(TooFar, AppUser.Short(await StepAsync(driver, id, "arrive")));
        foreach (var step in (string[])["arrive", "start", "end"])
        {
            Assert.Equal((step, "404 common.not_found"), (step, AppUser.Short(await StepAsync(other, id, step, new { code = PlayedCodes.Right }))));
        }
    }

    // Start

    [Fact]
    public async Task The_state_is_asked_before_the_code()
    {
        var (driver, id) = await HeldAsync(TripState.Accepted);

        // C-05/AC-3.
        Assert.Equal(WrongState, AppUser.Short(await StepAsync(driver, id, "start", new { code = "0000" })));
        Assert.Equal(WrongState, AppUser.Short(await StepAsync(driver, id, "start", new { code = PlayedCodes.Right })));
    }

    [Fact]
    public async Task Only_the_right_code_starts_the_ride_and_no_code_leaves_the_server()
    {
        var (driver, id) = await HeldAsync(TripState.Arrived);

        var wrong = await StepAsync(driver, id, "start", new { code = PlayedCodes.Wrong });
        Assert.Equal("422 trips.code_wrong", AppUser.Short(wrong));
        Assert.Equal((TripState.Arrived, 4), await StateAsync(id));
        var right = await StepAsync(driver, id, "start", new { code = PlayedCodes.Right });
        Assert.Equal((HttpStatusCode.OK, "InProgress"), (right.Status, right.Member("state")));
        Assert.Equal(_host.Clock.GetUtcNow(), right.Json.GetProperty("moments").GetProperty("startedAt").GetDateTimeOffset());
        Assert.Single(await _host.EventsAsync(id, "started"));

        foreach (var code in (string[])[PlayedCodes.Right, PlayedCodes.Wrong])
        {
            Assert.DoesNotContain(code, wrong.Text, StringComparison.Ordinal);
            Assert.DoesNotContain(code, right.Text, StringComparison.Ordinal);
            Assert.DoesNotContain(_log.Lines, line => line.Contains(code, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task A_code_that_is_missing_or_empty_is_refused_at_its_field()
    {
        var (driver, id) = await HeldAsync(TripState.Arrived);

        foreach (var body in (object[])[new { }, new { code = "" }, new { code = " " }])
        {
            var answer = await StepAsync(driver, id, "start", body);
            Assert.Equal(("400 common.validation_failed", "code: required"), (AppUser.Short(answer), string.Join(", ", answer.FieldErrors())));
        }
    }

    [Fact]
    public async Task On_the_server_as_it_runs_no_code_is_right()
    {
        var (driver, id) = await HeldAsync(TripState.Arrived);
        await using var real = server.Start();
        driver.Host = real;

        foreach (var code in (string[])["0000", "1234", PlayedCodes.Right])
        {
            Assert.Equal("422 trips.code_wrong", AppUser.Short(await StepAsync(driver, id, "start", new { code })));
        }
    }

    // End

    [Fact]
    public async Task The_end_of_the_ride_gives_the_final_fare_with_its_parts()
    {
        var (driver, id) = await HeldAsync(TripState.InProgress);
        // A part of a second is dropped.
        await _host.AdvanceAsync(TimeSpan.FromMinutes(20) + TimeSpan.FromMilliseconds(900), driver);

        // F-04: 100 + 10 km x 20 + 20 min x 5.
        var answer = await StepAsync(driver, id, "end");

        Assert.Equal((HttpStatusCode.OK, "AwaitingPayment"), (answer.Status, answer.Member("state")));
        var fare = answer.Json.GetProperty("finalFare");
        var parts = "flagFall distance time minimum rounding".Split(' ')
            .Select(part => decimal.Parse(fare.GetProperty(part).GetProperty("amount").GetString()!, CultureInfo.InvariantCulture)).ToList();
        Assert.Equal([100m, 200m, 100m, 0m, 0m], parts);
        Assert.Equal(("400.00", 400m), (fare.GetProperty("total").GetProperty("amount").GetString(), parts.Sum()));
        Assert.Equal(
            (10_000, 1200, "Planned"),
            (fare.GetProperty("distanceMetres").GetInt32(), fare.GetProperty("durationSeconds").GetInt32(), fare.GetProperty("distanceMethod").GetString()));
        var ended = Assert.Single(await _host.EventsAsync(id, "ended"));
        Assert.Equal("400.00", ended.GetProperty("finalFare").GetProperty("amount").GetString());
        // The estimate stays what the rider confirmed.
        Assert.Equal("380.00", answer.Json.GetProperty("estimatedFare").GetProperty("amount").GetString());
    }

    [Fact]
    public async Task A_new_version_during_the_ride_changes_nothing()
    {
        var (driver, id) = await HeldAsync(TripState.InProgress);
        await _host.Catalog.AddRuleAsync(_host.Type, flagFall: 900);
        var started = (await TripRows.ReadAsync(_host.Host, id)).StartedAt!.Value;
        await _host.AdvanceAsync(started.AddMinutes(20) - _host.Clock.GetUtcNow(), driver);

        // C-08/AC-3.
        var answer = await StepAsync(driver, id, "end");

        Assert.Equal("400.00", answer.Json.GetProperty("finalFare").GetProperty("total").GetProperty("amount").GetString());
    }

    [Fact]
    public async Task The_final_fare_never_changes_after_the_end()
    {
        var (driver, id) = await HeldAsync(TripState.InProgress);
        await _host.AdvanceAsync(TimeSpan.FromMinutes(20), driver);
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "end")));
        await _host.AdvanceAsync(TimeSpan.FromMinutes(20), driver);

        // C-15/AC-7. No other path takes a fare, and the machine has one step that sets it.
        Assert.Equal(WrongState, AppUser.Short(await StepAsync(driver, id, "end")));
        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((400m, 1200, 6), (trip.FinalFare, trip.FinalSeconds, trip.RowVersion));
        Assert.Equal([TripStep.End], Enum.GetValues<TripStep>().Where(step => TripRules.Of(step).To == TripState.AwaitingPayment));
    }

    [Fact]
    public async Task A_version_that_nobody_knows_leaves_the_trip_in_progress()
    {
        var (driver, id) = await HeldAsync(TripState.InProgress);
        await _host.QueryAsync<int>($"UPDATE trips.trips SET fare_rule_id = gen_random_uuid() WHERE id = '{id}' RETURNING 1");

        Assert.Equal("500 common.unexpected_error", AppUser.Short(await StepAsync(driver, id, "end")));
        Assert.Equal((TripState.InProgress, 5), await StateAsync(id));
    }

    /// <summary>A trip in a state, with the driver who holds it.</summary>
    private async Task<(AppUser Driver, Guid Trip)> HeldAsync(TripState state)
    {
        var driver = await _host.DriverAsync();
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, state, await _host.AccountOfAsync(driver));
        return (driver, id);
    }

    private async Task<(TripState State, long Version)> StateAsync(Guid id)
    {
        var trip = await TripRows.ReadAsync(_host.Host, id);
        return (trip.State, trip.RowVersion);
    }
}

/// <summary>The codes of the tests alone: one code is right for every trip.</summary>
internal sealed class PlayedCodes : ITripCodes
{
    public const string Right = "777123";
    public const string Wrong = "777456";

    public static void AddTo(IWebHostBuilder builder) => builder.ConfigureServices(services => services.AddSingleton<ITripCodes, PlayedCodes>());

    public Task<bool> IsCodeOfAsync(Guid tripId, string code, CancellationToken cancellationToken) => Task.FromResult(code == Right);
}
