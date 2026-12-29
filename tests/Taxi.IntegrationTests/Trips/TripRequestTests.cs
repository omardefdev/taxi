using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application.Estimates;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-e: what a request needs, what a trip keeps, and each refusal in its order (F-05, PLAN-16 section 3.5).</summary>
public sealed class TripRequestTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_request_makes_a_trip_that_searches_with_its_two_rows_and_its_event()
    {
        var rider = await _host.RiderAsync();
        var estimate = await _host.EstimateAsync(rider);
        var now = _host.Clock.GetUtcNow();

        var answer = await RequestAsync(rider, estimate);

        Assert.Equal(HttpStatusCode.Created, answer.Status);
        var (id, account) = (answer.Json.GetProperty("id").GetGuid(), await _host.AccountOfAsync(rider));
        Assert.Equal(("Searching", "2", "Cash"), (answer.Member("state"), answer.Member("sequence"), answer.Member("paymentMethod")));
        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((TripState.Searching, 2, now, now), (trip.State, trip.RowVersion, trip.RequestedAt, trip.SearchingAt));
        Assert.Equal((account, estimate, trip.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)), (trip.RiderId, trip.EstimateId, answer.Member("number")));
        Assert.Equal(
            [$"- - Requested 1 Rider {account}", $"StartSearch Requested Searching 2 Rider {account}"],
            await _host.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', coalesce(step, '-'), coalesce(from_state, '-'), to_state, row_version, actor_kind, actor_id)
                FROM trips.trip_events WHERE trip_id = '{id}' ORDER BY row_version
                """));
        var started = Assert.Single(await _host.EventsAsync(id, "search_started"));
        Assert.Equal(
            $$"""{"tripId":"{{id}}","riderId":"{{account}}","dispatchMode":"Sequential","serviceTypeId":"{{_host.Type}}"}""",
            JsonSerializer.Serialize(started.EnumerateObject().ToDictionary(member => member.Name, member => member.Value)));
    }

    [Fact]
    public async Task A_trip_keeps_what_the_estimate_the_type_and_the_settings_were()
    {
        var rider = await _host.RiderAsync();
        var id = await _host.SearchAsync(rider);

        await _host.SetAsync("cfg.trip.arrival_radius_m", "300");
        await _host.SetAsync("cfg.trip.no_show_wait_min", "20");
        await _host.SetAsync("cfg.trip.attention_payment_min", "30");
        await _host.SetAsync("cfg.trip.code_length", "6");
        await _host.SetAsync("cfg.trip.code_max_attempts", "10");
        await _host.SetAsync("cfg.trip.rating_window_h", "720");
        await _host.Catalog.AddRuleAsync(_host.Type, flagFall: 500);
        await _host.CallAsync<IServiceTypes>(types => types.ChangeAsync(
            Actor.System, _host.Type, CatalogCalls.TypeForm("فخم", "Luxury", capacity: 3, mode: DispatchMode.Manual), 1, Cancellation));

        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal(
            (EstimateHost.Pickup, EstimateHost.Dropoff, 10_000, 960, 380m, "SYP", _host.Rule, 1),
            (trip.Pickup, trip.Dropoff, trip.PlannedMetres, trip.PlannedSeconds, trip.EstimatedFare, trip.Currency, trip.FareRuleId, trip.FareRuleNumber));
        Assert.StartsWith("uxi|~@", trip.PlannedLine, StringComparison.Ordinal);
        Assert.Equal(
            (_host.Type, "اقتصادي", "Economy", 4, DispatchMode.Sequential),
            (trip.ServiceTypeId, trip.ServiceTypeArabic, trip.ServiceTypeEnglish, trip.Capacity, trip.DispatchMode));
        Assert.Equal((150, 10, 15), (trip.ArrivalRadiusMetres, trip.NoShowWaitMinutes, trip.PaymentAttentionMinutes));
        Assert.Equal((4, 5, 72), (trip.CodeLength, trip.CodeMostAttempts, trip.RatingWindowHours));
        // The next trip takes the new ones.
        await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);
        var next = await TripRows.ReadAsync(_host.Host, await _host.SearchAsync(rider));
        Assert.Equal((300, 20, 30, 780m, "فخم", 3), (next.ArrivalRadiusMetres, next.NoShowWaitMinutes, next.PaymentAttentionMinutes, next.EstimatedFare, next.ServiceTypeArabic, next.Capacity));
        Assert.Equal((6, 10, 720), (next.CodeLength, next.CodeMostAttempts, next.RatingWindowHours));
    }

    [Fact]
    public async Task The_first_check_that_fails_answers()
    {
        var rider = await _host.RiderAsync();
        var (used, other) = (await _host.EstimateAsync(rider), await _host.EstimateAsync(rider));
        var key = Guid.NewGuid();
        var trip = (await RequestAsync(rider, used, key)).Json.GetProperty("id").GetGuid();
        await _host.SetAsync("cfg.security.trip_requests_per_h", "1");
        await _host.SwitchTypeAsync(false);
        await _host.SwitchZoneAsync(false);

        // Everything is wrong at first, and each line repairs what the line before it was refused for.
        Assert.Equal("400 common.idempotency_key_required", AppUser.Short(await rider.PostTextAsync(Address, "{}")));
        Assert.Equal("400 common.validation_failed", AppUser.Short(await rider.PostTextAsync(Address, "{}", ("Idempotency-Key", "1"))));
        Assert.Equal("422 common.idempotency_key_reused", AppUser.Short(await rider.PostOnceAsync(Address, key, new { })));
        Assert.Equal("400 common.validation_failed", AppUser.Short(await rider.PostOnceAsync(Address, Guid.NewGuid(), new { })));
        Assert.Equal("409 trips.active_trip_exists", await TryAsync(rider, used));
        await _host.MoveAsync(trip, TripState.Cancelled, Guid.Empty);
        Assert.Equal("429 common.rate_limited", await TryAsync(rider, used));
        await _host.SetAsync("cfg.security.trip_requests_per_h", "10");
        Assert.Equal("409 catalog.service_type_unavailable", await TryAsync(rider, used));
        await _host.SwitchTypeAsync(true);
        Assert.Equal("409 trips.estimate_used", await TryAsync(rider, used));
        Assert.Equal("422 catalog.outside_service_area", await TryAsync(rider, other));
        Assert.Equal(1, await _host.CountAsync(rider));
        await _host.SwitchZoneAsync(true);
        Assert.Equal("201", await TryAsync(rider, other));
    }

    [Theory]
    [InlineData("""{"paymentMethod":"Cash"}""", "body: malformed")]
    [InlineData("""{"estimateId":"ID"}""", "body: malformed")]
    [InlineData("""{"estimateId":"no","paymentMethod":"Cash"}""", "estimateId: malformed")]
    [InlineData("""{"estimateId":null,"paymentMethod":"Cash"}""", "estimateId: malformed")]
    [InlineData("""{"estimateId":"ID","paymentMethod":"Card"}""", "paymentMethod: malformed")]
    [InlineData("""{"estimateId":"ID","paymentMethod":0}""", "paymentMethod: malformed")]
    [InlineData("""{"estimateId":"ID","paymentMethod":null}""", "paymentMethod: malformed")]
    public async Task A_body_that_says_not_enough_is_refused_at_its_field(string body, string expected)
    {
        var rider = await _host.RiderAsync();

        var answer = await rider.PostTextAsync(
            Address, body.Replace("ID", Guid.NewGuid().ToString(), StringComparison.Ordinal), ("Idempotency-Key", Guid.NewGuid().ToString()));

        Assert.Equal(("400 common.validation_failed", expected), (AppUser.Short(answer), string.Join(", ", answer.FieldErrors())));
    }

    [Fact]
    public async Task A_rider_has_as_many_open_trips_as_the_setting_says()
    {
        var rider = await _host.RiderAsync();
        var first = await _host.SearchAsync(rider);
        await _host.MoveAsync(first, TripState.Accepted, Guid.NewGuid());

        // F-05/AC-5.
        Assert.Equal("409 trips.active_trip_exists", await TryAsync(rider, await _host.EstimateAsync(rider)));
        await _host.SetAsync("cfg.trip.max_active_per_rider", "2");
        var second = await _host.SearchAsync(rider);
        Assert.Equal("409 trips.active_trip_exists", await TryAsync(rider, await _host.EstimateAsync(rider)));
        // Every open state counts, and no end state does.
        await _host.MoveAsync(first, TripState.AwaitingPayment, (await TripRows.ReadAsync(_host.Host, first)).DriverId!.Value);
        Assert.Equal("409 trips.active_trip_exists", await TryAsync(rider, await _host.EstimateAsync(rider)));
        await _host.MoveAsync(second, TripState.NoDriverFound, Guid.Empty);
        Assert.Equal("201", await TryAsync(rider, await _host.EstimateAsync(rider)));
    }

    [Fact]
    public async Task A_rider_creates_ten_trips_in_an_hour()
    {
        var rider = await _host.RiderAsync();
        for (var number = 0; number < 10; number++)
        {
            var trip = await _host.SearchAsync(rider);
            // It is refused, so it does not count.
            Assert.Equal("409 trips.active_trip_exists", await TryAsync(rider, Guid.NewGuid()));
            await _host.MoveAsync(trip, TripState.Cancelled, Guid.Empty);
            await _host.AdvanceAsync(TimeSpan.FromMinutes(5), rider);
        }

        // F-05/AC-9. The first of the ten was 50 minutes ago.
        var refused = await RequestAsync(rider, await _host.EstimateAsync(rider));
        Assert.Equal("429 common.rate_limited", AppUser.Short(refused));
        Assert.Equal(TimeSpan.FromMinutes(10), refused.Headers.RetryAfter!.Delta);
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), rider);
        Assert.Equal("429 common.rate_limited", await TryAsync(rider, await _host.EstimateAsync(rider)));
        await _host.AdvanceAsync(TimeSpan.FromSeconds(1), rider);
        Assert.Equal("201", await TryAsync(rider, await _host.EstimateAsync(rider)));
        // Another rider has a count of its own.
        var other = await _host.RiderAsync();
        Assert.Equal("201", await TryAsync(other, await _host.EstimateAsync(other)));
    }

    [Fact]
    public async Task An_estimate_that_gives_no_trip_is_refused_with_the_code_of_the_catalog()
    {
        var (rider, other) = (await _host.RiderAsync(), await _host.RiderAsync());
        var (own, foreign) = (await _host.EstimateAsync(rider), await _host.EstimateAsync(other));

        Assert.Equal("404 common.not_found", await TryAsync(rider, Guid.NewGuid()));
        // F-04/AC-8.
        Assert.Equal("404 common.not_found", await TryAsync(rider, foreign));
        // F-02/AC-5.
        await _host.SwitchTypeAsync(false);
        Assert.Equal("409 catalog.service_type_unavailable", await TryAsync(rider, own));
        await _host.SwitchTypeAsync(true);
        // F-04/AC-5.
        await _host.AdvanceAsync(TimeSpan.FromMinutes(11), rider);
        Assert.Equal("409 catalog.estimate_expired", await TryAsync(rider, own));
        await _host.AdvanceAsync(TimeSpan.FromHours(2), rider);
        await _host.CallAsync<EstimateRemoval>(removal => removal.RunAsync(Cancellation));
        Assert.Equal("404 common.not_found", await TryAsync(rider, own));
        Assert.Equal(0, await _host.CountAsync(rider));
    }

    [Fact]
    public async Task An_estimate_starts_one_trip()
    {
        var rider = await _host.RiderAsync();
        var estimate = await _host.EstimateAsync(rider);
        var trip = (await RequestAsync(rider, estimate)).Json.GetProperty("id").GetGuid();
        await _host.MoveAsync(trip, TripState.Cancelled, Guid.Empty);

        Assert.Equal("409 trips.estimate_used", await TryAsync(rider, estimate));
        Assert.Equal(1, await _host.CountAsync(rider));
    }

    [Fact]
    public async Task A_zone_that_was_switched_off_since_starts_no_trip()
    {
        var rider = await _host.RiderAsync();
        var estimate = await _host.EstimateAsync(rider);
        await _host.SwitchZoneAsync(false);

        // F-05/AC-7.
        Assert.Equal("422 catalog.outside_service_area", await TryAsync(rider, estimate));
        Assert.Equal(0, await _host.CountAsync(rider));
    }

    [Fact]
    public async Task The_same_request_twice_makes_one_trip_and_gets_one_answer()
    {
        var rider = await _host.RiderAsync();
        var (estimate, key) = (await _host.EstimateAsync(rider), Guid.NewGuid());

        var first = await RequestAsync(rider, estimate, key);
        // The trip went on, and the first answer stays what it was.
        await _host.MoveAsync(first.Json.GetProperty("id").GetGuid(), TripState.Accepted, Guid.NewGuid());
        var second = await RequestAsync(rider, estimate, key);

        // F-05/AC-6.
        Assert.Equal((HttpStatusCode.Created, first.Text), (second.Status, second.Text));
        Assert.Equal(1, await _host.CountAsync(rider));
        Assert.Equal("422 common.idempotency_key_reused", AppUser.Short(await RequestAsync(rider, Guid.NewGuid(), key)));
    }

    [Fact]
    public async Task Only_a_registered_rider_requests_a_trip()
    {
        var driver = await _host.DriverAsync();
        var registering = _host.Catalog.Stranger();
        await registering.SignInAsync();

        Assert.Equal("404 common.not_found", await TryAsync(driver, Guid.NewGuid()));
        Assert.Equal("403 identity.consent_required", await TryAsync(registering, Guid.NewGuid()));
        Assert.Equal("401 identity.session_expired", await TryAsync(_host.Catalog.Stranger(), Guid.NewGuid()));
    }

    private static async Task<string> TryAsync(AppUser rider, Guid estimate) => AppUser.Short(await RequestAsync(rider, estimate));
}
