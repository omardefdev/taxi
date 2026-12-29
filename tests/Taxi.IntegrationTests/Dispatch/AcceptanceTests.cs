using System.Net;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-l: a driver takes a trip, and what happens when somebody comes in between (PLAN-18 section 3.8).</summary>
public sealed class AcceptanceTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string NoLongerOpen = "409 dispatch.offer_no_longer_open";

    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-06/AC-1.</summary>
    [Fact]
    public async Task An_acceptance_in_time_gives_the_trip_its_driver_and_his_vehicle()
    {
        var vehicle = await _host.Trips.AddVehicleAsync();
        var (driver, other) = (await _host.DriverAsync(100, vehicle: vehicle, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(10);

        var answer = await AcceptAsync(driver, trip);

        // The answer and what is kept of it name the trip, and nothing else.
        Assert.Equal((HttpStatusCode.OK, $$"""{"tripId":"{{trip}}"}"""), (answer.Status, answer.Text));
        Assert.Equal([answer.Text], await _host.Trips.QueryAsync<string>(
            $"SELECT body FROM dispatch.kept_answers WHERE account_id = '{driver.Account}'"));
        var taken = await TripRows.ReadAsync(_host.Host, trip);
        Assert.Equal((TripState.Accepted, driver.Account, vehicle), (taken.State, taken.DriverId, taken.VehicleId));
        Assert.Equal("Accepted", (await driver.User.AskAsync($"{TripHost.Address}/{trip}")).Json.GetProperty("state").GetString());

        // The rider has the code of the trip from this moment on.
        Assert.Equal(4, (await _host.Trips.CodeOfAsync(trip)).Length);

        // The search is over at once, and not only when the event of the trip came.
        Assert.Equal("1 Accepted, 2 Withdrawn", await _host.TellAsync(trip, driver, other));
        Assert.Equal((SearchEnd.Accepted, _host.Now), await _host.SearchOfAsync(trip) is var search ? (search.Outcome, search.EndedAt) : default);
        Assert.All(await _host.OffersAsync(trip), offer => Assert.Equal(_host.Now, offer.EndedAt));
        Assert.Equal("""{"offer":null}""", (await driver.User.AskAsync("/driver/offers/current")).Text);
    }

    /// <summary>F-06/AC-2.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_acceptance_after_the_time_is_too_late(bool withRound)
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(withRound ? 16 : 15);
        if (withRound)
        {
            await _host.RoundAsync();
        }

        Assert.Equal(NoLongerOpen, AppUser.Short(await AcceptAsync(driver, trip)));

        Assert.Equal(TripState.Searching, (await TripRows.ReadAsync(_host.Host, trip)).State);
        Assert.Equal(withRound ? "1 Expired" : "1 Open", await _host.TellAsync(trip, driver));
    }

    [Theory]
    [InlineData("switched off")]
    [InlineData("left the driver")]
    [InlineData("another one")]
    [InlineData("another service type")]
    public async Task A_vehicle_that_does_not_fit_any_more_ends_the_offer(string change)
    {
        var vehicle = await _host.Trips.AddVehicleAsync();
        var driver = await _host.DriverAsync(100, vehicle: vehicle, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await (change switch
        {
            "switched off" => _host.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, vehicle, isActive: false, 1, Cancellation)),
            "left the driver" => _host.SetVehicleAsync(driver.Account, null),
            "another one" => _host.SetVehicleAsync(driver.Account, _host.Vehicle),
            _ => ChangeTypeAsync(vehicle),
        });

        Assert.Equal(NoLongerOpen, AppUser.Short(await AcceptAsync(driver, trip)));

        Assert.Equal(TripState.Searching, (await TripRows.ReadAsync(_host.Host, trip)).State);
        Assert.Equal("1 Withdrawn", await _host.TellAsync(trip, driver));
        Assert.Equal(_host.Now, (await _host.SearchOfAsync(trip)).DueAt);
    }

    [Fact]
    public async Task What_the_trip_refuses_ends_the_offer_too()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        // Another trip came to him a moment before, on a way that this module does not know.
        var another = await _host.RequestAsync();
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(another, driver.Account, _host.Vehicle));

        Assert.Equal(NoLongerOpen, AppUser.Short(await AcceptAsync(driver, trip)));
        Assert.Equal("1 Withdrawn", await _host.TellAsync(trip, driver));
        await _host.Trips.MoveAsync(another, TripState.Completed, driver.Account);

        // And a trip that its rider cancelled, before its event came.
        await _host.AdvanceAsync(1);
        await _host.RoundAsync();
        Assert.Equal("1 Withdrawn, 1 Open", await _host.TellAsync(trip, driver));
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        Assert.Equal(NoLongerOpen, AppUser.Short(await AcceptAsync(driver, trip)));
        Assert.Equal("1 Withdrawn, 1 Withdrawn", await _host.TellAsync(trip, driver));
    }

    [Fact]
    public async Task The_same_acceptance_makes_one_change_and_gets_one_answer()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var path = await PathAsync(driver, trip);
        Assert.Equal("400 common.idempotency_key_required", AppUser.Short(await driver.User.PostAsync(path, new { })));
        Assert.Equal([driver.Account], await _host.AskedAsync(trip));

        var key = Guid.NewGuid();
        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => driver.User.PostOnceAsync(path, key, new { })));
        // An app sends no body at all, and another key later on.
        var again = await driver.User.PostTextAsync(path, "", ("Idempotency-Key", key.ToString()));
        await _host.DeliverAsync();
        var later = await driver.User.PostTextAsync(path, "", ("Idempotency-Key", Guid.NewGuid().ToString()));

        Assert.All([.. answers, later], answer => Assert.Equal((HttpStatusCode.OK, $$"""{"tripId":"{{trip}}"}"""), (answer.Status, answer.Text)));
        Assert.Equal("422 common.idempotency_key_reused", AppUser.Short(again));
        Assert.Equal("1 Accepted", await _host.TellAsync(trip, driver));
        Assert.Equal(3, (await TripRows.ReadAsync(_host.Host, trip)).RowVersion);
        Assert.Equal(1L, Assert.Single(await _host.Trips.QueryAsync<long>(
            $"SELECT count(*) FROM trips.outbox_events WHERE ordering_key = '{trip}' AND type = 'trips.trip.accepted.v1'")));

        // Whoever won with it has nothing to reject.
        Assert.Equal(NoLongerOpen, AppUser.Short(await driver.User.PostAsync(path.Replace("accept", "reject", StringComparison.Ordinal), new { })));
    }

    /// <summary>
    /// Of two equal acceptances at one moment the second one reads a trip that still searches, and then a driver who holds
    /// one: this one. <see cref="AcceptanceRaceTests"/> lets them meet.
    /// </summary>
    [Fact]
    public async Task Whoever_holds_the_trip_already_has_won_it_whatever_the_trip_refuses()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, driver.Account, _host.Vehicle));
        _host.Hooks.Answer = AcceptOutcome.DriverHoldsAnotherTrip;

        Assert.Equal($$"""{"tripId":"{{trip}}"}""", (await driver.User.PostOnceAsync(await PathAsync(driver, trip), Guid.NewGuid(), new { })).Text);

        Assert.Equal("1 Accepted", await _host.TellAsync(trip, driver));
        Assert.DoesNotContain(await _host.MessagesAsync(driver), message => message.StartsWith("OfferWithdrawn", StringComparison.Ordinal));
    }

    /// <summary>The server stops after the trip has its driver. The event of the trip notes the rest, or the same acceptance does.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_a_stopped_server_left_undone_is_repaired(bool byTheEvent)
    {
        var (driver, other) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        _host.Hooks.AfterAccept = _ => throw new InvalidOperationException("The server stops here.");
        var key = Guid.NewGuid();
        var path = await PathAsync(driver, trip);
        Assert.Equal(HttpStatusCode.InternalServerError, (await driver.User.PostOnceAsync(path, key, new { })).Status);
        _host.Hooks.AfterAccept = null;
        Assert.Equal(TripState.Accepted, (await TripRows.ReadAsync(_host.Host, trip)).State);
        Assert.Equal("1 Open, 2 Open", await _host.TellAsync(trip, driver, other));
        Assert.True((await _host.SearchOfAsync(trip)).IsRunning);
        // He cannot reject what he won, although his offer does not say so yet.
        Assert.Equal(NoLongerOpen, AppUser.Short(await driver.User.PostAsync(path.Replace("accept", "reject", StringComparison.Ordinal), new { })));

        if (byTheEvent)
        {
            await _host.AdvanceAsync(20);
            await _host.DeliverAsync();
            await AssertNotedAsync();
        }

        Assert.Equal($$"""{"tripId":"{{trip}}"}""", (await driver.User.PostOnceAsync(path, key, new { })).Text);
        await AssertNotedAsync();
        await _host.DeliverAsync();
        await AssertNotedAsync();

        async Task AssertNotedAsync()
        {
            // The offer of the other one had run out by then, if the event came late.
            Assert.Equal(byTheEvent ? "1 Accepted, 2 Expired" : "1 Accepted, 2 Withdrawn", await _host.TellAsync(trip, driver, other));
            Assert.Equal(SearchEnd.Accepted, (await _host.SearchOfAsync(trip)).Outcome);
        }
    }

    /// <summary>An acceptance in time counts, whoever notes the end of the offer between its check and the trip.</summary>
    [Theory]
    [InlineData("the round", OfferResult.Expired)]
    [InlineData("staff", OfferResult.Withdrawn)]
    public async Task Whoever_comes_between_the_check_and_the_trip_takes_nothing_from_the_winner(string who, OfferResult noted)
    {
        var (driver, chosen) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(3_000));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(14);
        _host.Hooks.BeforeAccept = async _ =>
        {
            _host.Hooks.BeforeAccept = null;
            if (who == "staff")
            {
                await _host.CallAsync<IStaffDispatch>(staff => staff.OfferAsync(
                    CatalogCalls.StaffWith(Permissions.Dispatch.TripAssign), trip, chosen.Account, Cancellation));
            }
            else
            {
                await _host.AdvanceAsync(1);
                await _host.RoundAsync();
            }

            Assert.Equal(noted, (await _host.OffersAsync(trip))[0].Result);
        };

        var answer = await AcceptAsync(driver, trip);

        Assert.Equal((HttpStatusCode.OK, $$"""{"tripId":"{{trip}}"}"""), (answer.Status, answer.Text));
        await AssertWonAsync();
        await _host.DeliverAsync();
        await AssertWonAsync();

        async Task AssertWonAsync()
        {
            Assert.Equal(driver.Account, (await TripRows.ReadAsync(_host.Host, trip)).DriverId);
            Assert.Equal("1 Accepted, 2 Withdrawn", await _host.TellAsync(trip, driver, chosen));
            Assert.Equal(SearchEnd.Accepted, (await _host.SearchOfAsync(trip)).Outcome);
        }
    }

    private async Task<Support.Answer> AcceptAsync(Worker driver, Guid trip) =>
        await driver.User.PostOnceAsync(await PathAsync(driver, trip), Guid.NewGuid(), new { });

    /// <summary>The path of the last offer that this driver got of the trip.</summary>
    private async Task<string> PathAsync(Worker driver, Guid trip) =>
        $"/driver/offers/{(await _host.OffersAsync(trip)).Last(offer => offer.DriverId == driver.Account).Id}/accept";

    private async Task ChangeTypeAsync(Guid vehicle)
    {
        var type = await _host.Trips.Catalog.AddTypeAsync(CatalogCalls.TypeForm("آخر", "Other"));
        await _host.Trips.QueryAsync<Guid>($"UPDATE catalog.vehicles SET service_type_id = '{type}' WHERE id = '{vehicle}' RETURNING id");
    }
}
