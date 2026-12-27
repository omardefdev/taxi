using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-o, and the cells of staff of AC-16-m: what staff do for a trip through <see cref="IStaffTrips"/> (PLAN-16 section 3.13).</summary>
public sealed class StaffTripTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string WrongState = "trips.invalid_transition";
    private const string NotAllowed = "common.permission_denied";

    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData("SystemAdmin", true, true)]
    [InlineData("OperationsSupervisor", true, true)]
    [InlineData("Accountant", false, false)]
    [InlineData("CustomerService", true, false)]
    [InlineData("Auditor", false, false)]
    public async Task Each_role_may_do_what_the_file_of_the_roles_says(string role, bool cancels, bool helps)
    {
        var (staff, driver) = (RoleActor(role), Guid.NewGuid());
        // The same answer for a trip that nobody knows: the permission comes first.
        Assert.Equal(cancels ? "common.not_found" : NotAllowed, await CancelAsync(staff, Guid.NewGuid()));
        var id = await InAsync(TripState.Accepted, driver);
        Assert.Equal(cancels ? "" : NotAllowed, await CancelAsync(staff, id));
        Assert.Equal(cancels ? TripState.Cancelled : TripState.Accepted, (await ReadAsync(id)).State);

        id = await InAsync(TripState.InProgress, Guid.NewGuid());
        Assert.Equal(helps ? "" : NotAllowed, await EndAsync(staff, id));
        await _host.MoveAsync(id, TripState.AwaitingPayment, (await ReadAsync(id)).DriverId!.Value);
        Assert.Equal(helps ? "" : NotAllowed, await ConfirmAsync(staff, id));
        Assert.Equal(helps ? TripState.Completed : TripState.AwaitingPayment, (await ReadAsync(id)).State);
    }

    [Fact]
    public void The_five_roles_are_the_ones_of_the_file() => Assert.Equal(
        ["SystemAdmin", "OperationsSupervisor", "Accountant", "CustomerService", "Auditor"], RoleTable.Roles.Select(role => role.Name));

    [Theory]
    [InlineData(TripState.Searching, "")]
    [InlineData(TripState.Accepted, "")]
    [InlineData(TripState.Arrived, "")]
    [InlineData(TripState.InProgress, WrongState)]
    [InlineData(TripState.AwaitingPayment, WrongState)]
    [InlineData(TripState.Completed, WrongState)]
    [InlineData(TripState.NoDriverFound, WrongState)]
    [InlineData(TripState.Cancelled, WrongState)]
    public async Task Staff_cancel_only_before_the_ride(TripState state, string expected)
    {
        var id = await InAsync(state, Guid.NewGuid());

        Assert.Equal(expected, await CancelAsync(RoleActor("OperationsSupervisor"), id));
        Assert.Equal(expected.Length == 0 ? TripState.Cancelled : state, (await ReadAsync(id)).State);
    }

    [Fact]
    public async Task Staff_have_the_five_reasons_of_the_administration()
    {
        var staff = RoleActor("CustomerService");
        foreach (var reason in Enum.GetValues<CancellationReason>())
        {
            var id = await InAsync(TripState.Searching, Guid.Empty);
            var isOwn = CancellationReasons.ActorOf(reason) == TripActorKind.Staff;
            Assert.Equal((reason, isOwn ? "" : "reason: unknown_value"), (reason, await CancelAsync(staff, id, reason, "نص")));
        }

        var trip = await InAsync(TripState.Searching, Guid.Empty);
        Assert.Equal("text: required", await CancelAsync(staff, trip, CancellationReason.AdminOther));
        Assert.Equal("text: out_of_range", await CancelAsync(staff, trip, CancellationReason.AdminOther, new string('ن', 201)));
    }

    [Fact]
    public async Task A_supervisor_cancels_an_accepted_trip_for_safety()
    {
        var (staff, chauffeur) = (RoleActor("OperationsSupervisor"), await _host.DriverAsync());
        var driver = await _host.AccountOfAsync(chauffeur);
        var id = await InAsync(TripState.Accepted, driver);

        // F-16/AC-11 at the interface.
        Assert.Equal("", await CancelAsync(staff, id, CancellationReason.AdminSafety, "لا يُحفظ"));

        var trip = await ReadAsync(id);
        Assert.Equal(
            (TripState.Cancelled, TripActorKind.Staff, staff.AccountId, CancellationReason.AdminSafety),
            (trip.State, trip.CancelledByKind, trip.CancelledById, trip.CancellationReason));
        Assert.Equal([$"Cancel Staff {staff.AccountId} - admin_safety -"], await EventsOfAsync(id, staff));
        // The parties read that the administration did it, and not who.
        var read = await chauffeur.AskAsync($"{Address}/{id}");
        Assert.Equal("""{"cancelledBy":"Staff","reason":"admin_safety"}""", read.Member("cancellation"));
        Assert.DoesNotContain(staff.AccountId!.Value.ToString(), read.Text, StringComparison.Ordinal);
        Assert.Equal(
            [$"trips.trip.cancelled trip {staff.AccountId} state=Accepted>Cancelled reason=>admin_safety"], await EntriesAsync(id));
        // The driver is free.
        await InAsync(TripState.Accepted, driver);
    }

    [Fact]
    public async Task A_supervisor_ends_a_trip_for_its_driver_and_confirms_the_cash()
    {
        var (staff, driver) = (RoleActor("OperationsSupervisor"), Guid.NewGuid());
        var id = await InAsync(TripState.InProgress, driver);
        _host.Clock.Advance(TimeSpan.FromMinutes(20));

        Assert.Equal("", await EndAsync(staff, id, " هاتف السائق  معطل "));
        var ended = await ReadAsync(id);
        Assert.Equal((TripState.AwaitingPayment, 400m, driver), (ended.State, ended.FinalFare, ended.DriverId));
        Assert.Equal("", await ConfirmAsync(staff, id, new(new(350, "SYP"), "نقص"), "اتصل السائق"));

        var trip = await ReadAsync(id);
        Assert.Equal(
            (TripState.Completed, 350m, 50m, TripActorKind.Staff, staff.AccountId),
            (trip.State, trip.ReceivedAmount, trip.UncollectedAmount, trip.ConfirmedByKind, trip.ConfirmedById));
        // Both rows name the staff member and the driver.
        Assert.Equal(
            [$"End Staff {staff.AccountId} {driver} - هاتف السائق معطل", $"Complete Staff {staff.AccountId} {driver} - اتصل السائق"], await EventsOfAsync(id, staff));
        Assert.Equal(
            [
                $"trips.trip.ended trip {staff.AccountId} state=InProgress>AwaitingPayment reason_text=>هاتف السائق معطل final_fare=>400.00 SYP",
                $"trips.trip.completed trip {staff.AccountId} state=AwaitingPayment>Completed reason_text=>اتصل السائق final_fare=>400.00 SYP received=>350.00 SYP uncollected=>50.00 SYP lower_amount_reason=>نقص",
            ],
            await EntriesAsync(id));
        var completed = Assert.Single(await _host.EventsAsync(id, "completed"));
        Assert.Equal(
            ("Staff", staff.AccountId!.Value.ToString()),
            (completed.GetProperty("confirmedBy").GetProperty("kind").GetString(), completed.GetProperty("confirmedBy").GetProperty("accountId").GetString()));
    }

    [Fact]
    public async Task Help_needs_a_reason_and_has_the_rules_of_the_driver()
    {
        var staff = RoleActor("SystemAdmin");
        var id = await InAsync(TripState.InProgress, Guid.NewGuid());

        Assert.Equal("reason: required", await EndAsync(staff, id, " "));
        Assert.Equal("reason: out_of_range", await EndAsync(staff, id, new string('س', 201)));
        Assert.Equal(WrongState, await ConfirmAsync(staff, id));
        Assert.Equal("", await EndAsync(staff, id));
        Assert.Equal(WrongState, await EndAsync(staff, id));
        Assert.Equal("reason: required", await ConfirmAsync(staff, id, reason: ""));
        Assert.Equal("received: out_of_range", await ConfirmAsync(staff, id, new(new(10_000, "SYP"))));
        Assert.Equal("lowerAmountReason: required", await ConfirmAsync(staff, id, new(new(1, "SYP"))));
        // A refused act writes nothing.
        Assert.Single(await EntriesAsync(id));
    }

    [Fact]
    public async Task The_system_takes_none_of_these_steps()
    {
        var id = await InAsync(TripState.Accepted, Guid.NewGuid());

        Assert.NotEqual("", await CancelAsync(Actor.System, id));
        Assert.Equal(TripState.Accepted, (await ReadAsync(id)).State);
    }

    [Fact]
    public async Task A_step_of_a_party_writes_no_entry_and_no_entry_holds_a_place()
    {
        var chauffeur = await _host.DriverAsync();
        var id = await InAsync(TripState.Arrived, await _host.AccountOfAsync(chauffeur));
        Assert.Equal(System.Net.HttpStatusCode.NoContent, (await StepAsync(chauffeur, id, "cancel", new { reason = "driver_emergency" })).Status);
        Assert.Empty(await EntriesAsync(id));

        Assert.Equal("", await CancelAsync(RoleActor("SystemAdmin"), id, CancellationReason.AdminOther, "بلا مكان"));
        var body = Assert.Single(await _host.QueryAsync<string>(
            $"SELECT body::text FROM trips.outbox_events WHERE type = 'trips.audit.recorded.v1' AND body ->> 'subjectId' = '{id}'"));
        foreach (var part in (string[])["33.05", "36.05", "33.25", "uxi|"])
        {
            Assert.DoesNotContain(part, body, StringComparison.Ordinal);
        }
    }

    private static Actor RoleActor(string role) => CatalogCalls.StaffWith([.. RoleTable.Of(role)]);

    private Task<string> CancelAsync(Actor actor, Guid trip, CancellationReason reason = CancellationReason.AdminDuplicate, string? text = null) =>
        _host.RefusalAsync<IStaffTrips>(trips => trips.CancelAsync(actor, trip, reason, text, Cancellation));

    private Task<string> EndAsync(Actor actor, Guid trip, string reason = "هاتف السائق معطل") =>
        _host.RefusalAsync<IStaffTrips>(trips => trips.EndAsync(actor, trip, reason, Cancellation));

    /// <summary>The whole final fare when nothing else is said.</summary>
    private async Task<string> ConfirmAsync(Actor actor, Guid trip, ReceivedCash? cash = null, string reason = "اتصل السائق")
    {
        var received = cash ?? new(new((await ReadAsync(trip)).FinalFare ?? 380, "SYP"));
        return await _host.RefusalAsync<IStaffTrips>(trips => trips.ConfirmCashAsync(actor, trip, received, reason, Cancellation));
    }

    private async Task<Guid> InAsync(TripState state, Guid driver)
    {
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, state, driver);
        return id;
    }

    private Task<Modules.Trips.Domain.Trip> ReadAsync(Guid trip) => TripRows.ReadAsync(_host.Host, trip);

    /// <summary>What a staff member did, from the trip events: the step, who, the driver, the code and the text.</summary>
    private Task<List<string>> EventsOfAsync(Guid trip, Actor staff) => _host.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', step, actor_kind, actor_id, coalesce(driver_id::text, '-'), coalesce(reason_code, '-'), coalesce(reason_text, '-'))
        FROM trips.trip_events WHERE trip_id = '{trip}' AND actor_id = '{staff.AccountId}' ORDER BY row_version
        """);

    /// <summary>The entries of the audit log about a trip: the act, the kind of record, who, and each field with its two values.</summary>
    private Task<List<string>> EntriesAsync(Guid trip) => _host.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', body ->> 'action', body ->> 'subjectKind', body ->> 'actorId', (
            SELECT string_agg(concat(
                change ->> 'field', '=',
                (SELECT string_agg(value, ',') FROM jsonb_array_elements_text(change -> 'before') AS value), '>',
                (SELECT string_agg(value, ',') FROM jsonb_array_elements_text(change -> 'after') AS value)), ' ' ORDER BY place)
            FROM jsonb_array_elements(body -> 'changes') WITH ORDINALITY AS changes (change, place)))
        FROM trips.outbox_events WHERE type = 'trips.audit.recorded.v1' AND body ->> 'subjectId' = '{trip}' ORDER BY body ->> 'action' DESC
        """);
}
