using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-o and AC-18-p: the mode <c>Manual</c>, and an offer that staff send in every mode (PLAN-18 sections 3.10 and 3.11).</summary>
public sealed class StaffOfferTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private static readonly Actor Sara = CatalogCalls.StaffWith(Permissions.Dispatch.TripAssign);

    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture, DispatchMode.Manual);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // The mode

    /// <summary>C-02/AC-6 at the event.</summary>
    [Fact]
    public async Task A_manual_search_sends_no_offer_and_calls_staff_once()
    {
        var driver = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.GoOnAsync(10);

        Assert.Empty(await _host.OffersAsync(trip));
        Assert.Equal([$$"""{"tripId": "{{trip}}"}"""], await CallsAsync());
        await _host.RepeatEventsAsync(trip);
        Assert.Single(await CallsAsync());

        // A driver gives it back, and staff are called for the new search.
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, driver.Account, _host.Vehicle));
        await _host.Trips.GiveBackAsync(trip, driver.Account);
        await _host.DeliverAsync();
        await _host.RoundAsync();
        Assert.Equal(2, (await CallsAsync()).Count);
        Assert.Empty(await _host.OffersAsync(trip));

        // The other modes call nobody.
        _host.Mode = DispatchMode.Broadcast;
        await _host.SearchAsync();
        Assert.Equal(2, (await CallsAsync()).Count);

        Task<List<string>> CallsAsync() => _host.Trips.QueryAsync<string>(
            "SELECT body::text FROM dispatch.outbox_events WHERE type = 'dispatch.trip.assignment_needed.v1'");
    }

    /// <summary>F-16/AC-9.</summary>
    [Fact]
    public async Task A_manual_search_has_a_time_of_its_own()
    {
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(599);
        await _host.RoundAsync();
        Assert.Equal(TripState.Searching, await StateAsync(trip));

        await _host.AdvanceAsync(1);
        await _host.RoundAsync();

        Assert.Equal((TripState.NoDriverFound, SearchEnd.NoDriverFound), (await StateAsync(trip), (await _host.SearchOfAsync(trip)).Outcome));
    }

    // Who may, and what is written down

    [Fact]
    public async Task Two_of_the_five_roles_may_offer_a_trip()
    {
        var driver = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        var may = new List<string>();
        foreach (var (role, _) in RoleTable.Roles)
        {
            var refusal = await OfferAsync(trip, driver.Account, CatalogCalls.StaffWith([.. RoleTable.Of(role)]));
            Assert.Contains(refusal, (string[])["", "common.permission_denied"]);
            if (refusal.Length == 0)
            {
                may.Add(role);
            }
        }

        Assert.Equal((5, 2), (RoleTable.Roles.Count, may.Count));
        Assert.Equal(RoleTable.Roles.Select(role => role.Name).Where(role => RoleTable.Of(role).Contains(Permissions.Dispatch.TripAssign)), may);
        Assert.Equal("common.permission_denied", await OfferAsync(trip, driver.Account, CatalogCalls.Without(Permissions.Dispatch.TripAssign)));
        Assert.Equal(2, (await _host.OffersAsync(trip)).Count);
    }

    [Fact]
    public async Task The_offer_and_the_audit_log_name_the_staff_member()
    {
        var driver = await _host.DriverAsync(650, seconds: 95, road: 1_250);
        var trip = await _host.SearchAsync();

        Assert.Equal("", await OfferAsync(trip, driver.Account));

        var offer = Assert.Single(await _host.OffersAsync(trip));
        Assert.Equal(
            (driver.Account, _host.Vehicle, Sara.AccountId, null, 95, 1_250, OfferOrdering.Road),
            (offer.DriverId, offer.VehicleId, offer.StaffId, offer.Rank, offer.ArrivalSeconds, offer.PickupMetres, offer.Ordering));
        Assert.Equal((_host.Now, _host.Now.AddSeconds(15), OfferResult.Open), (offer.SentAt, offer.Deadline, offer.Result));
        var entry = JsonDocument.Parse(Assert.Single(await _host.Trips.QueryAsync<string>(
            "SELECT body::text FROM dispatch.outbox_events WHERE type = 'dispatch.audit.recorded.v1'"))).RootElement;
        Assert.Equal(
            ("dispatch.trip.offered", "trip", trip.ToString()),
            (entry.GetProperty("action").GetString(), entry.GetProperty("subjectKind").GetString(), entry.GetProperty("subjectId").GetString()));
        Assert.Contains(Sara.AccountId.ToString()!, entry.GetRawText(), StringComparison.Ordinal);
        var change = Assert.Single(entry.GetProperty("changes").EnumerateArray());
        Assert.Equal(("driver", driver.Account.ToString()), (change.GetProperty("field").GetString(), change.GetProperty("after")[0].GetString()));
        foreach (var place in (string[])["33.0", "36.0"])
        {
            Assert.DoesNotContain(place, entry.GetRawText(), StringComparison.Ordinal);
        }
    }

    // The answer of the chosen driver

    /// <summary>F-16/AC-7 and F-16/AC-8.</summary>
    [Fact]
    public async Task In_the_manual_mode_the_chosen_driver_rejects_and_the_next_one_accepts()
    {
        var (first, second) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(7_000, signsIn: true));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal("", await OfferAsync(trip, first.Account));
        await _host.AdvanceAsync(5);

        await AnswerAsync(first, trip, "reject", HttpStatusCode.NoContent);
        await _host.RoundAsync();

        // The trip searches on, and nobody else is asked until staff choose.
        Assert.Equal((TripState.Searching, "1 Rejected"), (await StateAsync(trip), await _host.TellAsync(trip, first, second)));
        await _host.GoOnAsync(20);
        Assert.Equal("1 Rejected", await _host.TellAsync(trip, first, second));

        // Far beyond the radius of a search.
        Assert.Equal("", await OfferAsync(trip, second.Account));
        await _host.AdvanceAsync(14);
        await AnswerAsync(second, trip, "accept", HttpStatusCode.OK);

        var taken = await TripRows.ReadAsync(_host.Host, trip);
        Assert.Equal((TripState.Accepted, second.Account), (taken.State, taken.DriverId));
        Assert.Equal("1 Rejected, 2 Accepted", await _host.TellAsync(trip, first, second));
    }

    /// <summary>F-16/AC-10.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task In_a_broadcast_the_open_offers_end_first_and_the_search_goes_on_after_the_chosen_one(bool isOneOfTheFive)
    {
        _host.Mode = DispatchMode.Broadcast;
        var drivers = new List<Worker>();
        for (var number = 1; number <= 7; number++)
        {
            drivers.Add(await _host.DriverAsync(100 * number));
        }

        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(4);
        var chosen = drivers[isOneOfTheFive ? 1 : 6];

        Assert.Equal("", await OfferAsync(trip, chosen.Account));

        var offers = await _host.OffersAsync(trip);
        Assert.Equal(6, offers.Count);
        Assert.All(offers.Take(5), offer => Assert.Equal((OfferResult.Withdrawn, _host.Now), (offer.Result, offer.EndedAt)));
        Assert.Equal([chosen.Account], await _host.AskedAsync(trip));

        // Nobody else is asked while it is open, whatever makes the search due before.
        await _host.Trips.QueryAsync<int>($"UPDATE dispatch.searches SET due_at = '{_host.Now:O}' WHERE trip_id = '{trip}' RETURNING 1");
        await _host.RoundAsync();
        await _host.GoOnAsync(14);
        Assert.Equal([chosen.Account], await _host.AskedAsync(trip));
        await _host.GoOnAsync(1);
        Assert.Equal(OfferResult.Expired, (await _host.OffersAsync(trip))[5].Result);
        Assert.Equal(drivers.Where(driver => driver != chosen).Take(5).Select(driver => driver.Account), await _host.AskedAsync(trip));
    }

    [Fact]
    public async Task Who_refused_the_trip_before_may_get_it_from_staff()
    {
        _host.Mode = DispatchMode.Sequential;
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await AnswerAsync(driver, trip, "reject", HttpStatusCode.NoContent);
        await _host.GoOnAsync(6);
        Assert.Equal("1 Rejected", await _host.TellAsync(trip, driver));

        Assert.Equal("", await OfferAsync(trip, driver.Account));

        await AnswerAsync(driver, trip, "accept", HttpStatusCode.OK);
        Assert.Equal("1 Rejected, 1 Accepted", await _host.TellAsync(trip, driver));
    }

    // Whom staff may choose

    /// <summary>F-16 BR-10: the seats count, and the service type does not.</summary>
    [Fact]
    public async Task A_vehicle_of_another_service_type_may_come_when_it_has_seats_enough()
    {
        var other = await _host.Trips.Catalog.AddTypeAsync(CatalogCalls.TypeForm("آخر", "Other", capacity: 2));
        var (large, small) = (await VehicleAsync(other, seats: 4), await VehicleAsync(other, seats: 3));
        var (fits, tooSmall) = (await _host.DriverAsync(100, vehicle: large, signsIn: true), await _host.DriverAsync(200, vehicle: small));
        var trip = await _host.SearchAsync();

        Assert.Equal("dispatch.driver_not_available The vehicle of the driver has too few seats.", await OfferAsync(trip, tooSmall.Account));
        Assert.Equal("", await OfferAsync(trip, fits.Account));

        await AnswerAsync(fits, trip, "accept", HttpStatusCode.OK);
        Assert.Equal(large, (await TripRows.ReadAsync(_host.Host, trip)).VehicleId);
    }

    [Fact]
    public async Task Each_refusal_says_why_and_leaves_the_open_offers_as_they_are()
    {
        _host.Mode = DispatchMode.Broadcast;
        var drivers = (Worker[])[await _host.DriverAsync(100), await _host.DriverAsync(200)];
        var gaveBack = await _host.DriverAsync(300);
        var trip = await _host.RequestAsync();
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, gaveBack.Account, _host.Vehicle));
        await _host.Trips.GiveBackAsync(trip, gaveBack.Account);
        await _host.DeliverAsync();
        await _host.RoundAsync();
        Assert.Equal(drivers.Select(driver => driver.Account), await _host.AskedAsync(trip));

        var offline = await _host.AddAsync(9_000, _host.Vehicle);
        await _host.SendAsync(offline);
        var silent = await _host.AddAsync(9_000, _host.Vehicle);
        await _host.GoOnlineAsync(silent);
        var busy = await _host.DriverAsync(9_000);
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(await _host.RequestAsync(), busy.Account, _host.Vehicle));
        var asked = await _host.DriverAsync(9_000);
        _host.Mode = DispatchMode.Manual;
        Assert.Equal("", await OfferAsync(await _host.SearchAsync(), asked.Account));
        var without = await _host.DriverAsync(9_000, hasVehicle: false);
        var off = await _host.Trips.AddVehicleAsync();
        var stopped = await _host.DriverAsync(9_000, vehicle: off);
        await _host.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, off, isActive: false, 1, Cancellation));

        foreach (var (driver, reason) in new[]
            {
                (gaveBack.Account, "The driver gave this trip back before."),
                (offline.Account, "The driver is offline."),
                (Guid.NewGuid(), "The driver is offline."),
                (silent.Account, "No place of the driver arrives now."),
                (busy.Account, "The driver is in another trip."),
                (asked.Account, "The driver has an offer of another trip."),
                (without.Account, "The driver has no vehicle."),
                (stopped.Account, "The vehicle of the driver is switched off."),
            })
        {
            Assert.Equal($"dispatch.driver_not_available {reason}", await OfferAsync(trip, driver));
            Assert.Equal("1 Open, 2 Open", await _host.TellAsync(trip, drivers));
        }
    }

    [Fact]
    public async Task Who_is_taken_while_the_other_modules_are_asked_is_refused_and_nothing_is_withdrawn()
    {
        _host.Mode = DispatchMode.Broadcast;
        var near = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var chosen = await _host.DriverAsync(9_000);
        _host.WhileAsking = () => _host.Trips.QueryAsync<int>(
            $"UPDATE dispatch.driver_states SET wish = 'Offline' WHERE driver_id = '{chosen.Account}' RETURNING 1");

        Assert.Equal("dispatch.driver_not_available The state of the driver changed a moment ago.", await OfferAsync(trip, chosen.Account));

        Assert.Equal("1 Open", await _host.TellAsync(trip, near));
        Assert.Equal(["OfferCreated"], await _host.MessagesAsync(near));
        Assert.Empty(await _host.Trips.QueryAsync<int>("SELECT 1 FROM dispatch.outbox_events WHERE type = 'dispatch.audit.recorded.v1'"));
    }

    [Fact]
    public async Task A_trip_that_does_not_search_takes_no_offer()
    {
        const string NotSearching = "dispatch.trip_not_searching";
        var driver = await _host.DriverAsync(100);
        Assert.Equal(NotSearching, await OfferAsync(Guid.NewGuid(), driver.Account));

        var taken = await _host.SearchAsync();
        await _host.Trips.MoveAsync(taken, TripState.Accepted, Guid.NewGuid());
        Assert.Equal(NotSearching, await OfferAsync(taken, driver.Account));
        await _host.DeliverAsync();
        Assert.Equal(NotSearching, await OfferAsync(taken, driver.Account));

        // Its time is over, and the round of this moment has not come yet.
        var late = await _host.SearchAsync(since: 600);
        Assert.Equal(NotSearching, await OfferAsync(late, driver.Account));
    }

    [Fact]
    public async Task Without_the_route_service_and_without_a_road_the_card_tells_the_straight_line()
    {
        var driver = await _host.DriverAsync(700);
        _host.Lead(driver, seconds: null);
        var trip = await _host.SearchAsync();
        Assert.Equal("", await OfferAsync(trip, driver.Account));
        _host.Trips.Catalog.Maps.Routes.Reply = PlayedMapService.Break();
        await _host.AdvanceAsync(1);
        Assert.Equal("", await OfferAsync(trip, driver.Account));

        Assert.All(await _host.OffersAsync(trip), offer => Assert.Equal(
            (null, 700, OfferOrdering.StraightLine), (offer.ArrivalSeconds, offer.PickupMetres, offer.Ordering)));
    }

    /// <summary>What staff read as a refusal, or nothing.</summary>
    private Task<string> OfferAsync(Guid trip, Guid driver, Actor? staff = null) =>
        _host.Trips.RefusalAsync<IStaffDispatch>(dispatch => dispatch.OfferAsync(staff ?? Sara, trip, driver, Cancellation));

    private async Task AnswerAsync(Worker driver, Guid trip, string act, HttpStatusCode expected)
    {
        var offer = (await _host.OffersAsync(trip)).Last(offer => offer.DriverId == driver.Account).Id;
        Assert.Equal(expected, (await driver.User.PostOnceAsync($"/driver/offers/{offer}/{act}", Guid.NewGuid(), new { })).Status);
    }

    private async Task<Guid> VehicleAsync(Guid serviceType, int seats)
    {
        var type = await _host.Trips.Catalog.CallAsync<IVehicleTypes, Guid>(
            types => types.AddAsync(Actor.System, CatalogCalls.SeatsForm(seats), Cancellation));
        return await _host.Trips.Catalog.CallAsync<IVehicles, Guid>(
            vehicles => vehicles.AddAsync(Actor.System, CatalogCalls.VehicleForm(type, serviceType), Cancellation));
    }

    private async Task<TripState> StateAsync(Guid trip) => (await TripRows.ReadAsync(_host.Host, trip)).State;
}
