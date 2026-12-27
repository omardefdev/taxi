using System.Net;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-16-h and AC-16-r: what the dispatch asks of a trip, and what the trips tell the modules Identity and
/// Catalog (PLAN-16 section 3.8).
/// </summary>
public sealed class TripDispatchTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_driver_takes_a_trip_with_what_the_trip_keeps_of_the_vehicle()
    {
        var id = await _host.SearchAsync(await _host.RiderAsync());
        var (driver, vehicle) = (Guid.NewGuid(), await VehicleAsync("كيا ريو", "Kia Rio", "خط أصفر"));

        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, vehicle));

        // The vehicle changes later, and the trip keeps what it was.
        var info = Assert.IsType<VehicleInfo>(await FindVehicleAsync(vehicle));
        await _host.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, vehicle, false, 1, Cancellation));
        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((TripState.Accepted, driver, vehicle), (trip.State, trip.DriverId, trip.VehicleId));
        Assert.Equal(
            (info.Plate, "كيا ريو", "Kia Rio", VehicleColour.White, "خط أصفر"),
            (trip.VehiclePlate, trip.VehicleTypeArabic, trip.VehicleTypeEnglish, trip.VehicleColour, trip.VehicleMark));
    }

    [Fact]
    public async Task Each_reason_against_a_driver_has_its_own_answer_and_changes_nothing()
    {
        var (rider, vehicle) = (await _host.RiderAsync(), await VehicleAsync());
        var (driver, other) = (Guid.NewGuid(), Guid.NewGuid());
        var held = await _host.SearchAsync(rider);
        var id = await _host.SearchAsync(await _host.RiderAsync());
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(held, driver, vehicle));

        // The state comes first.
        Assert.Equal(AcceptOutcome.NotSearching, await _host.AcceptAsync(Guid.NewGuid(), other, vehicle));
        Assert.Equal(AcceptOutcome.NotSearching, await _host.AcceptAsync(held, other, Guid.NewGuid()));
        Assert.Equal(AcceptOutcome.NotSearching, await _host.AcceptAsync(held, driver, vehicle));
        Assert.Equal(AcceptOutcome.VehicleUnknown, await _host.AcceptAsync(id, other, Guid.NewGuid()));
        Assert.Equal(AcceptOutcome.DriverHoldsAnotherTrip, await _host.AcceptAsync(id, driver, vehicle));
        await _host.GiveBackAsync(held, driver);
        Assert.Equal(AcceptOutcome.DriverGaveItBack, await _host.AcceptAsync(held, driver, vehicle));

        var untouched = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((TripState.Searching, 2), (untouched.State, untouched.RowVersion));
        // Another trip is open to him, and that trip to another driver.
        Assert.Equal((AcceptOutcome.Done, AcceptOutcome.Done), (await _host.AcceptAsync(id, driver, vehicle), await _host.AcceptAsync(held, other, vehicle)));
    }

    [Fact]
    public async Task A_driver_is_free_again_when_his_trip_is_over()
    {
        var (driver, vehicle) = (Guid.NewGuid(), await VehicleAsync());
        foreach (var target in (TripState[])[TripState.Completed, TripState.Cancelled])
        {
            var id = await _host.SearchAsync(await _host.RiderAsync());
            Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, vehicle));
            await _host.MoveAsync(id, target, driver);
        }
    }

    [Fact]
    public async Task A_search_ends_once_and_only_while_it_goes_on()
    {
        var rider = await _host.RiderAsync();
        var id = await _host.SearchAsync(rider);

        Assert.Equal(EndSearchOutcome.Done, await EndSearchAsync(id));
        Assert.Equal((EndSearchOutcome.NotSearching, EndSearchOutcome.NotSearching), (await EndSearchAsync(id), await EndSearchAsync(Guid.NewGuid())));
        Assert.Equal(AcceptOutcome.NotSearching, await _host.AcceptAsync(id, Guid.NewGuid(), await VehicleAsync()));

        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((TripState.NoDriverFound, _host.Clock.GetUtcNow()), (trip.State, trip.NoDriverFoundAt));
        Assert.Single(await _host.EventsAsync(id, "no_driver_found"));
        Assert.Equal(
            "EndSearch Searching NoDriverFound System", Assert.Single(await _host.QueryAsync<string>(
                $"SELECT concat_ws(' ', step, from_state, to_state, actor_kind, actor_id) FROM trips.trip_events WHERE trip_id = '{id}' AND row_version = 3")));
        // The rider may ask again at once.
        await _host.SearchAsync(rider);
    }

    [Fact]
    public async Task A_search_has_what_it_needs_and_its_time_begins_again_when_the_trip_comes_back()
    {
        var id = await _host.SearchAsync(await _host.RiderAsync());
        var (begin, driver, vehicle) = (_host.Clock.GetUtcNow(), Guid.NewGuid(), await VehicleAsync());

        var search = Assert.IsType<TripSearch>(await FindSearchAsync(id));
        Assert.Equal(
            (id, EstimateHost.Pickup, _host.Type, DispatchMode.Sequential, begin), (search.TripId, search.Pickup, search.ServiceTypeId, search.Mode, search.Since));
        Assert.Empty(search.DriversWhoGaveItBack);

        _host.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, vehicle));
        Assert.Null(await FindSearchAsync(id));
        _host.Clock.Advance(TimeSpan.FromSeconds(30));
        await _host.GiveBackAsync(id, driver);

        search = Assert.IsType<TripSearch>(await FindSearchAsync(id));
        Assert.Equal((EstimateHost.Pickup, begin.AddSeconds(50)), (search.Pickup, search.Since));
        Assert.Equal([driver], search.DriversWhoGaveItBack);
        Assert.Null(await FindSearchAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task The_trips_say_in_each_state_whether_a_rider_or_a_driver_has_an_open_one()
    {
        Assert.Equal((false, false), await OpenAsync(Guid.NewGuid(), Guid.NewGuid()));
        foreach (var (target, ofRider, ofDriver) in ((TripState, bool, bool)[])
            [
                (TripState.Requested, true, false), (TripState.Searching, true, false), (TripState.Accepted, true, true),
                (TripState.Arrived, true, true), (TripState.InProgress, true, true), (TripState.AwaitingPayment, true, true),
                (TripState.Completed, false, false), (TripState.NoDriverFound, false, false), (TripState.Cancelled, false, false),
            ])
        {
            var (trip, driver) = (TripRows.New(_host.Clock.GetUtcNow()), Guid.NewGuid());
            await TripRows.AddAsync(_host.Host, trip);
            await _host.MoveAsync(trip.Id, target, driver);

            Assert.Equal((target, (ofRider, ofDriver)), (target, await OpenAsync(trip.RiderId, driver)));
            // The identifier of the one is no account of the other kind.
            Assert.Equal((target, (false, false)), (target, await OpenAsync(driver, trip.RiderId)));
        }
    }

    [Fact]
    public async Task A_driver_with_a_trip_keeps_the_first_device_until_the_trip_is_over()
    {
        const string Path = "/driver/profile";
        var first = await _host.DriverAsync();
        var driver = await _host.AccountOfAsync(first);
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.Accepted, driver);
        _host.Clock.Advance(TimeSpan.FromSeconds(1));

        // F-01 BR-8.
        var second = await first.OnAnotherDevice().EnterAsync();
        Assert.Equal(("200", "200"), (await first.TryAsync(Path), await second.TryAsync(Path)));
        await _host.MoveAsync(id, TripState.Completed, driver);
        // The older device ends when its app asks for new tokens.
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Unauthorized), ((await second.RefreshAsync()).Status, (await first.RefreshAsync()).Status));
        Assert.Equal(("401 identity.session_expired", "200"), (await first.TryAsync(Path), await second.TryAsync(Path)));
    }

    [Fact]
    public async Task What_a_trip_names_stays_in_the_catalog()
    {
        const string InUse = "catalog.record_in_use A trip uses it.";
        var rider = await _host.RiderAsync();
        var (held, givenBack, free) = (await VehicleAsync(), await VehicleAsync(), await VehicleAsync());
        var (id, driver) = (await _host.SearchAsync(rider), Guid.NewGuid());
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, givenBack));
        await _host.GiveBackAsync(id, driver);
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, Guid.NewGuid(), held));
        await _host.MoveAsync(id, TripState.Cancelled, driver);

        // The trip is over, and it stays for years.
        Assert.Equal((InUse, InUse, ""), (await RemoveAsync(held), await RemoveAsync(givenBack), await RemoveAsync(free)));
        Assert.Contains("تستخدمه رحلة.", await UsesAsync(CatalogRecordKind.ServiceType, _host.Type));
        // The same identifier of another kind is another record.
        Assert.DoesNotContain("تستخدمه رحلة.", await UsesAsync(CatalogRecordKind.Zone, _host.Type));
        Assert.DoesNotContain("تستخدمه رحلة.", await UsesAsync(CatalogRecordKind.Vehicle, _host.Type));

        Task<string> RemoveAsync(Guid vehicle) => _host.RefusalAsync<IVehicles>(vehicles => vehicles.RemoveAsync(Actor.System, vehicle, 1, Cancellation));
    }

    private Task<Guid> VehicleAsync(string? arabic = null, string? english = null, string? mark = null) =>
        _host.AddVehicleAsync(arabic, english, mark);

    private Task<VehicleInfo?> FindVehicleAsync(Guid vehicle) =>
        _host.Catalog.CallAsync<IVehicles, VehicleInfo?>(vehicles => vehicles.FindAsync(vehicle, Cancellation));

    private Task<TripSearch?> FindSearchAsync(Guid trip) =>
        _host.Catalog.CallAsync<ITripDispatch, TripSearch?>(dispatch => dispatch.FindSearchAsync(trip, Cancellation));

    private Task<EndSearchOutcome> EndSearchAsync(Guid trip) =>
        _host.Catalog.CallAsync<ITripDispatch, EndSearchOutcome>(dispatch => dispatch.EndSearchAsync(trip, Cancellation));

    private Task<(bool Rider, bool Driver)> OpenAsync(Guid rider, Guid driver) =>
        _host.Catalog.CallAsync<IOpenTrips, (bool, bool)>(async trips => (
            await trips.HasOpenTripAsync(Shared.Requests.AccountKind.Rider, rider, Cancellation),
            await trips.HasOpenTripAsync(Shared.Requests.AccountKind.Driver, driver, Cancellation)));

    /// <summary>The Arabic sentences of everything that uses a record.</summary>
    private Task<List<string>> UsesAsync(CatalogRecordKind kind, Guid id) =>
        _host.Catalog.CallAsync<IEnumerable<ICatalogUse>, List<string>>(async uses =>
        {
            List<string> reasons = [];
            foreach (var use in uses)
            {
                if (await use.IsUsedAsync(kind, id, Cancellation))
                {
                    reasons.Add(use.Reason?.Arabic ?? "");
                }
            }

            return reasons;
        });
}
