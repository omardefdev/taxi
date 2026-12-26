using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;
using static Taxi.IntegrationTests.Catalog.EstimateHost;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-15-j: what a rider gets for two points, with a played route service.</summary>
public sealed partial class EstimateTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private EstimateHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_fare_follows_the_planned_route_and_the_test_rule()
    {
        await _host.AddRuleAsync(await _host.AddTypeAsync());
        var rider = await _host.RiderAsync();

        // F-04/AC-1, AC-2 and AC-3.
        foreach (var (metres, seconds, fare) in ((int, int, string)[])[(10_000, 960, "380.00 SYP"), (1_000, 120, "150.00 SYP"), (10_300, 900, "380.00 SYP")])
        {
            _host.Answer(metres, seconds);
            Assert.Equal(fare, Assert.Single(await EstimateAsync(rider)).Fare);
        }
    }

    [Fact]
    public async Task An_answer_has_the_route_its_end_and_an_item_for_each_active_type_in_its_order()
    {
        var van = await _host.AddTypeAsync(TypeForm("عائلي", "Family", capacity: 6, order: 3));
        var economy = await _host.AddTypeAsync(TypeForm("اقتصادي", "Economy", capacity: 4, order: 2));
        var off = await _host.AddTypeAsync(TypeForm("سياحي", "Tourist", order: 4, isActive: false));
        // A type without a rule is left out as well.
        await _host.AddTypeAsync(TypeForm("بلا قاعدة", "Without a rule", order: 1));
        foreach (var (type, flagFall) in ((Guid, decimal)[])[(van, 250), (economy, 100), (off, 100)])
        {
            await _host.AddRuleAsync(type, flagFall: flagFall);
        }

        var rider = await _host.RiderAsync();
        var line = JsonDocument.Parse(PlayedMapService.Text("route.json")).RootElement.GetProperty("routes")[0].GetProperty("geometry").GetString();
        var endsAt = JsonSerializer.Serialize(_host.Clock.GetUtcNow().AddMinutes(10)).Trim('"').Replace("+00:00", "Z", StringComparison.Ordinal);

        foreach (var (language, first, second) in ((string, string, string)[])[("ar", "اقتصادي", "عائلي"), ("en", "Economy", "Family")])
        {
            rider.Language = language;
            var answer = await AskAsync(rider);

            Assert.Equal(HttpStatusCode.OK, answer.Status);
            Assert.Equal(line, answer.Member("line"));
            Assert.Equal(
                $$$"""{"distanceMetres":10000,"durationSeconds":960,"line":"-","endsAt":"{{{endsAt}}}","items":[{"id":"-","serviceTypeId":"{{{economy}}}","name":"{{{first}}}","capacity":4,"fare":{"amount":"380.00","currency":"SYP"}},{"id":"-","serviceTypeId":"{{{van}}}","name":"{{{second}}}","capacity":6,"fare":{"amount":"530.00","currency":"SYP"}}]}""",
                Changing().Replace(answer.Text, "\"$1\":\"-\""));
            var ids = answer.Json.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
            Assert.Equal(2, ids.Distinct().Count());
        }

        // F-02/AC-4: the types that are offered now.
        Assert.Equal([economy, van], (await EstimateAsync(rider)).Select(item => item.Type));
        await _host.CallAsync<IServiceTypes, bool>(async types =>
        {
            await types.SwitchAsync(Actor.System, economy, isActive: false, 1, Cancellation);
            await types.SwitchAsync(Actor.System, off, isActive: true, 1, Cancellation);
            return true;
        });
        Assert.Equal([van, off], (await EstimateAsync(rider)).Select(item => item.Type));
    }

    [Fact]
    public async Task A_version_of_tomorrow_does_not_count_today_and_the_pickup_point_picks_the_zone()
    {
        var (type, city) = (await _host.AddTypeAsync(), await _host.AddZoneAsync(ZoneForm(FareRuleTests.Square(33.2, 36), "المدينة")));
        await _host.PublishAsync(type, _host.NextMinute().AddDays(1), flagFall: 200);
        await _host.AddRuleAsync(type);
        await _host.AddRuleAsync(type, city, flagFall: 700);
        var rider = await _host.RiderAsync();

        // F-04/AC-4. The destination lies in the city, and that changes nothing.
        Assert.Equal((type, "380.00 SYP"), Of(Assert.Single(await EstimateAsync(rider))));
        Assert.Equal((type, "980.00 SYP"), Of(Assert.Single(await EstimateAsync(rider, Dropoff, Pickup))));

        _host.Clock.Advance(TimeSpan.FromDays(1));
        var next = await _host.RiderAsync();
        Assert.Equal((type, "480.00 SYP"), Of(Assert.Single(await EstimateAsync(next))));

        static (Guid, string) Of((Guid Id, Guid Type, string Fare) item) => (item.Type, item.Fare);
    }

    [Fact]
    public async Task Without_a_rule_the_answer_has_no_items_and_nothing_of_it_is_kept()
    {
        await _host.AddTypeAsync();
        var rider = await _host.RiderAsync();

        var answer = await AskAsync(rider);

        Assert.Equal((HttpStatusCode.OK, 10_000, "[]"), (answer.Status, answer.Json.GetProperty("distanceMetres").GetInt32(), answer.Json.GetProperty("items").GetRawText()));
        Assert.Equal(0, await _host.CountAsync("estimated_routes"));
    }

    [Fact]
    public async Task A_wrong_body_is_refused_before_anything_is_counted_or_asked()
    {
        await _host.AddRuleAsync(await _host.AddTypeAsync());
        var rider = await _host.RiderAsync();
        var point = new { lat = 33.05, lng = 36.05 };
        // 49.9 and 50.0 metres to the north.
        var (near, far) = (new GeoPoint(33.050449, 36.05), new GeoPoint(33.05045, 36.05));

        foreach (var (body, fields) in ((object, string)[])
        [
            (new { }, "body malformed"),
            (new { pickup = point }, "body malformed"),
            (new { pickup = (object?)null, dropoff = (object?)null }, "dropoff required, pickup required"),
            (new { pickup = new { lat = 91, lng = 36.05 }, dropoff = point }, "pickup malformed"),
            (new { pickup = new { lat = 33.05 }, dropoff = point }, "pickup malformed"),
            (new { pickup = Pickup, dropoff = Pickup }, "dropoff out_of_range"),
            (new { pickup = Pickup, dropoff = near }, "dropoff out_of_range"),
            // The rider comes from the session. A rider in the body is no part of the question.
            (new { pickup = Pickup, dropoff = near, riderId = Guid.NewGuid() }, "dropoff out_of_range"),
        ])
        {
            var answer = await rider.PostAsync(Address, body);

            Assert.Equal(("400 common.validation_failed", fields), (AppUser.Short(answer), string.Join(", ", MapPathTests.Fields(answer).Split(", ").Order(StringComparer.Ordinal))));
        }

        Assert.Equal(0, await _host.CountAsync("estimate_requests"));
        Assert.Empty(_host.Maps.Routes.Questions);
        Assert.Contains(
            "The destination must be at least 50 metres from the pickup point.",
            (await (await _host.RiderAsync("en")).PostAsync(Address, new { pickup = Pickup, dropoff = near })).Text,
            StringComparison.Ordinal);
        Assert.Single(await EstimateAsync(rider, Pickup, far));
    }

    [Fact]
    public async Task Each_step_has_its_failure_in_its_order()
    {
        await _host.AddRuleAsync(await _host.AddTypeAsync());
        var rider = await _host.RiderAsync();

        // F-15/AC-1. Nobody outside the area makes the server ask for a route.
        Assert.Equal("422 catalog.outside_service_area", AppUser.Short(await AskAsync(rider, Dropoff, Pickup)));
        Assert.Empty(_host.Maps.Routes.Questions);

        _host.Maps.Routes.Reply = PlayedMapService.Recorded("no-route.json", HttpStatusCode.BadRequest);
        Assert.Equal("422 catalog.route_not_found", AppUser.Short(await AskAsync(rider)));
        // F-04/AC-6, the half of the server.
        _host.Maps.Routes.Reply = PlayedMapService.Break();
        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await AskAsync(rider)));

        Assert.Equal((0, 3), (await _host.CountAsync("estimated_routes"), await _host.CountAsync("estimate_requests")));
        await _host.ChangeSettingAsync("cfg.maps.service_area_required", "off");
        _host.Answer(10_000, 960);
        Assert.Single(await EstimateAsync(rider, Dropoff, Pickup));
        // From the pickup point to the destination, and not the other way round.
        Assert.Contains("/36.050000,33.250000;36.050000,33.050000?", _host.Maps.Routes.Questions[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Only_a_rider_who_has_finished_the_registration_may_ask()
    {
        await _host.AddRuleAsync(await _host.AddTypeAsync());
        var registering = _host.Stranger();
        await registering.SignInAsync();

        Assert.Equal("401 identity.session_expired", AppUser.Short(await AskAsync(_host.Stranger())));
        // A path of the riders does not exist for the app of a driver.
        Assert.Equal("404 common.not_found", AppUser.Short(await AskAsync(await _host.DriverAsync())));
        Assert.Equal("403 identity.consent_required", AppUser.Short(await AskAsync(registering)));
        Assert.Empty(_host.Maps.Routes.Questions);
    }

    [GeneratedRegex("\"(line|id)\":\"[^\"]+\"", RegexOptions.CultureInvariant)]
    private static partial Regex Changing();
}
