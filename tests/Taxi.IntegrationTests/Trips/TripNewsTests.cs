using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-16-q: what the other modules and the apps hear of a trip (PLAN-16 section 3.15). The event of the
/// attention after the wait for a payment is in <see cref="LatePaymentTests"/> too.
/// </summary>
public sealed class TripNewsTests(TripNewsTests.Server fixture) : IClassFixture<TripNewsTests.Server>, IAsyncLifetime
{
    /// <summary>What a text of a reason would show. Every reason of these tests that takes a text gets it.</summary>
    private const string Secret = "نص سري";

    private readonly IdentityServer _server = fixture.Apps;
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(_server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // The events of the other modules

    [Fact]
    public async Task Each_step_and_each_note_stores_one_event_with_the_fields_of_the_table()
    {
        var (person, chauffeur, staff) = (await _host.RiderAsync(), await _host.DriverAsync(), CatalogCalls.Without());
        var (rider, driver, vehicle) = (await _host.AccountOfAsync(person), await _host.AccountOfAsync(chauffeur), await _host.AddVehicleAsync());
        var (byRider, byDriver, byStaff) = (Actor("Rider", rider), Actor("Driver", driver), Actor("Staff", staff.AccountId!.Value));

        // A whole trip, with a report, and with a payment that comes late.
        var id = await _host.SearchAsync(person);
        await AssertToldAsync(id, 2, "search_started", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","serviceTypeId":"{{_host.Type}}","dispatchMode":"Sequential"}""");
        await _host.AcceptAsync(id, driver, vehicle);
        await AssertToldAsync(id, 3, "accepted", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}","vehicleId":"{{vehicle}}"}""");
        await _host.SendPlaceAsync(chauffeur, FromPickup(10));
        await StepOkAsync(chauffeur, id, "arrive");
        await AssertToldAsync(id, 4, "driver_arrived", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}"}""");
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10), chauffeur, person);
        await StepOkAsync(chauffeur, id, "no-show");
        await AssertToldAsync(id, 5, "attention_needed", $$"""{"tripId":"{{id}}","reason":"RiderNoShow"}""");
        await StepOkAsync(chauffeur, id, "start", new { code = await _host.CodeOfAsync(id) });
        await AssertToldAsync(id, 6, "started", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}"}""");
        await _host.AdvanceAsync(TimeSpan.FromMinutes(20), chauffeur, person);
        // Without a point staff would hear of the ride too.
        await _host.DriveAsync(chauffeur);
        await StepOkAsync(chauffeur, id, "end");
        await AssertToldAsync(id, 7, "ended", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}","finalFare":{{Money(400)}}}""");
        await _host.AdvanceAsync(TimeSpan.FromMinutes(15), chauffeur, person);
        await _host.CallAsync<LatePayments>(round => round.RunAsync(Cancellation));
        await AssertToldAsync(id, 8, "attention_needed", $$"""{"tripId":"{{id}}","reason":"PaymentNotConfirmed"}""");
        Assert.Equal(HttpStatusCode.OK, (await chauffeur.PostOnceAsync(
            $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = "350", currency = "SYP" }, lowerAmountReason = Secret })).Status);
        await AssertToldAsync(
            id, 9, "completed",
            $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}","method":"Cash","due":{{Money(400)}},"received":{{Money(350)}},"uncollected":{{Money(50)}},"confirmedBy":{{byDriver}}}""");

        // A trip that comes back, and that staff cancel while another driver holds it.
        id = await _host.SearchAsync(person);
        await _host.AcceptAsync(id, driver, vehicle);
        Assert.Equal(HttpStatusCode.NoContent, (await StepAsync(chauffeur, id, "cancel", new { reason = "driver_other", text = Secret })).Status);
        await AssertToldAsync(id, 4, "returned_to_search", $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{driver}}","reason":"driver_other"}""");
        var next = Guid.NewGuid();
        await _host.AcceptAsync(id, next, vehicle);
        await _host.CallAsync<IStaffTrips>(trips => trips.CancelAsync(staff, id, CancellationReason.AdminOther, Secret, Cancellation));
        await AssertToldAsync(
            id, 6, "cancelled",
            $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":"{{next}}","cancelledBy":{{byStaff}},"reason":"admin_other","stateBefore":"Accepted"}""");

        // A trip that its rider cancels before a driver has it, and one that finds none.
        id = await _host.SearchAsync(person);
        Assert.Equal(HttpStatusCode.NoContent, (await StepAsync(person, id, "cancel", new { reason = "rider_other", text = Secret })).Status);
        await AssertToldAsync(
            id, 3, "cancelled",
            $$"""{"tripId":"{{id}}","riderId":"{{rider}}","driverId":null,"cancelledBy":{{byRider}},"reason":"rider_other","stateBefore":"Searching"}""");
        id = await _host.SearchAsync(person);
        await _host.CallAsync<ITripDispatch>(dispatch => dispatch.EndSearchAsync(id, Cancellation));
        await AssertToldAsync(id, 3, "no_driver_found", $$"""{"tripId":"{{id}}","riderId":"{{rider}}"}""");
    }

    [Fact]
    public async Task No_stored_event_holds_a_place_a_line_or_a_text()
    {
        const string Code = "777123";
        await _host.SetAsync("cfg.trip.code_length", "6");
        _host.Digits.Next(Code);
        await Each_step_and_each_note_stores_one_event_with_the_fields_of_the_table();

        // Every row of the module: the events, and the messages for the apps. An entry of the audit log holds the text.
        var bodies = await _host.QueryAsync<string>("SELECT body::text FROM trips.outbox_events WHERE type <> 'trips.audit.recorded.v1'");
        Assert.True(bodies.Count > 20, "The test has nothing to read.");
        foreach (var part in (string[])["33.05", "36.05", "33.25", "uxi|", Secret, Code, "lat", "كيا", "ليلى"])
        {
            Assert.DoesNotContain(bodies, body => body.Contains(part, StringComparison.Ordinal));
        }
    }

    // The realtime channel

    [Fact]
    public async Task The_parties_hear_each_new_state_in_its_order_and_nobody_else_hears_anything()
    {
        var (person, stranger) = (await _host.RiderAsync(), await _host.RiderAsync());
        var (first, second) = (await _host.DriverAsync(), await _host.DriverAsync());
        var (driver, other, vehicle) = (await _host.AccountOfAsync(first), await _host.AccountOfAsync(second), await _host.AddVehicleAsync());
        await using var rider = await ChannelClient.OfAsync(person);
        await using var nobody = await ChannelClient.OfAsync(stranger);
        await using var one = await ChannelClient.OfAsync(first);
        await using var two = await ChannelClient.OfAsync(second);

        // A whole trip.
        var whole = await _host.SearchAsync(person);
        await _host.AcceptAsync(whole, driver, vehicle);
        await _host.SendPlaceAsync(first, FromPickup(10));
        await StepOkAsync(first, whole, "arrive");
        await StepOkAsync(first, whole, "start", new { code = await _host.CodeOfAsync(whole) });
        await StepOkAsync(first, whole, "end");
        Assert.Equal(HttpStatusCode.OK, (await first.PostOnceAsync(
            $"{Address}/{whole}/cash-payment", Guid.NewGuid(), new { received = new { amount = "300", currency = "SYP" } })).Status);
        // A trip that comes back, finds a second driver, and is cancelled.
        var returned = await _host.SearchAsync(person);
        await _host.AcceptAsync(returned, driver, vehicle);
        await StepAsync(first, returned, "cancel", new { reason = "driver_emergency" });
        await _host.AcceptAsync(returned, other, vehicle);
        await StepAsync(person, returned, "cancel", new { reason = "rider_changed_mind" });
        await EventHost.WaitUntilAsync(async () =>
            Assert.Single(await _host.QueryAsync<long>("SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL")) == 0);
        // The server has sent everything then, and the last message can still be on its way to a client.
        await EventHost.WaitUntilAsync(() => rider.Events.Count >= 20 && one.Events.Count >= 6 && two.Events.Count >= 3);

        Assert.Equal(["Searching 2", "Accepted 3", "Arrived 4", "InProgress 5", "AwaitingPayment 6", "Completed 7"], Heard(rider, whole));
        Assert.Equal(["Accepted 3", "Arrived 4", "InProgress 5", "AwaitingPayment 6", "Completed 7"], Heard(one, whole));
        Assert.Equal(["Searching 2", "Accepted 3", "Searching 4", "Accepted 5", "Cancelled 6"], Heard(rider, returned));
        Assert.Equal(["Accepted 3"], Heard(one, returned));
        Assert.Equal(["Accepted 5", "Cancelled 6"], Heard(two, returned));
        // The place that the driver sent for his arrival reached the rider too, and since PLAN-19 the notifications do: for
        // the rider five of the first trip and three of the second one, and for the second driver that he lost it.
        Assert.Equal((20, 6, 3, 0), (rider.Events.Count, one.Events.Count, two.Events.Count, nobody.Events.Count));
        Assert.Equal((8, 0, 1), (rider.Events.Count(IsNotification), one.Events.Count(IsNotification), two.Events.Count(IsNotification)));
        // The data are the state and nothing else.
        Assert.Single(rider.Events, heard => !IsState(heard) && !IsNotification(heard));
        Assert.All(rider.Events.Where(IsState), heard => Assert.Equal(
            ("TripStatusChanged", 1, "state"),
            (heard.GetProperty("type").GetString(), heard.GetProperty("version").GetInt32(), Assert.Single(heard.GetProperty("data").EnumerateObject()).Name)));
        // The sequence is the one that the trip is read with.
        Assert.Equal("6", (await person.AskAsync($"{Address}/{returned}")).Member("sequence"));
    }

    [Fact]
    public async Task A_report_tells_the_apps_nothing()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Arrived, await _host.AccountOfAsync(chauffeur));
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10), chauffeur);
        var before = await CountMessagesAsync();

        await StepOkAsync(chauffeur, id, "no-show");

        Assert.Equal(before, await CountMessagesAsync());

        async Task<long> CountMessagesAsync() => Assert.Single(await _host.QueryAsync<long>(
            $"SELECT count(*) FROM trips.outbox_events WHERE type NOT LIKE 'trips.trip.%' AND body::text LIKE '%{id}%'"));
    }

    private static string Actor(string kind, Guid account) => $$"""{"kind":"{{kind}}","accountId":"{{account}}"}""";

    private static string Money(int amount) => $$"""{"amount":"{{amount}}.00","currency":"SYP"}""";

    private static async Task StepOkAsync(AppUser user, Guid trip, string step, object? body = null)
    {
        var answer = await StepAsync(user, trip, step, body);
        Assert.True(answer.Status == HttpStatusCode.OK, $"{step}: {answer.Text}");
    }

    /// <summary>What a client heard of a trip, in the order in which it came.</summary>
    private static IEnumerable<string> Heard(ChannelClient client, Guid trip) =>
        from heard in client.Events
        where IsState(heard) && heard.GetProperty("tripId").GetGuid() == trip
        select $"{heard.GetProperty("data").GetProperty("state").GetString()} {heard.GetProperty("sequence").GetInt64()}";

    private static bool IsState(JsonElement heard) => heard.GetProperty("type").GetString() == "TripStatusChanged";

    private static bool IsNotification(JsonElement heard) => heard.GetProperty("type").GetString() == "NotificationCreated";

    /// <summary>The change with this version told the other modules one thing, with these members and no other one.</summary>
    private async Task AssertToldAsync(Guid trip, long sequence, string name, string body)
    {
        var told = await _host.QueryAsync<string>(
            $"SELECT type || ' ' || body::text FROM trips.outbox_events WHERE ordering_key = '{trip}' AND sequence = {sequence} AND type LIKE 'trips.trip.%'");
        var (type, stored) = Assert.Single(told).Split(' ', 2) is [var first, var rest] ? (first, rest) : default;
        Assert.Equal($"trips.trip.{name}.v1", type);
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(body).RootElement, JsonDocument.Parse(stored).RootElement), $"{name}: {stored}");
    }

    /// <summary>
    /// A message reaches only the connections of the server that handles it (D-141), so the first server leaves
    /// every event to the one of the test.
    /// </summary>
    public sealed class Server(PostgresServer postgres) : IAsyncLifetime
    {
        internal IdentityServer Apps { get; } = new(postgres)
        {
            First = builder => builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery)),
        };

        public ValueTask InitializeAsync() => Apps.InitializeAsync();

        public ValueTask DisposeAsync() => Apps.DisposeAsync();
    }
}
