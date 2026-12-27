using System.Net;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-16-m for the rider and the driver, and AC-16-n: who may cancel when and why, and the report that a rider
/// does not come (PLAN-16 sections 3.11 and 3.12). The cells of staff are in <see cref="StaffTripTests"/>.
/// </summary>
public sealed class TripCancellationTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string WrongState = "409 trips.invalid_transition";
    private const string NotFound = "404 common.not_found";
    private const string WrongForm = "400 common.validation_failed";
    private const string TooEarly = "409 trips.no_show_too_early";

    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // The table of section 3.11

    [Theory]
    [InlineData(TripState.Searching, "204", NotFound, TripState.Cancelled, TripState.Searching)]
    [InlineData(TripState.Accepted, "204", "204", TripState.Cancelled, TripState.Searching)]
    [InlineData(TripState.Arrived, "204", "204", TripState.Cancelled, TripState.Searching)]
    [InlineData(TripState.InProgress, WrongState, WrongState, TripState.InProgress, TripState.InProgress)]
    [InlineData(TripState.AwaitingPayment, WrongState, WrongState, TripState.AwaitingPayment, TripState.AwaitingPayment)]
    [InlineData(TripState.Completed, WrongState, WrongState, TripState.Completed, TripState.Completed)]
    [InlineData(TripState.NoDriverFound, WrongState, NotFound, TripState.NoDriverFound, TripState.NoDriverFound)]
    [InlineData(TripState.Cancelled, WrongState, NotFound, TripState.Cancelled, TripState.Cancelled)]
    public async Task Each_state_allows_what_the_table_says(TripState state, string rider, string driver, TripState afterRider, TripState afterDriver)
    {
        var chauffeur = await _host.DriverAsync();
        var account = await _host.AccountOfAsync(chauffeur);

        var (_, id) = await InAsync(state, account);
        Assert.Equal((driver, afterDriver), (await CancelAsync(chauffeur, id, "driver_emergency"), await StateAsync(id)));
        // Each actor meets a trip of its own, and a driver holds one at a time.
        await FinishAsync(id, account);
        (var person, id) = await InAsync(state, account);
        Assert.Equal((rider, afterRider), (await CancelAsync(person, id, "rider_changed_mind"), await StateAsync(id)));
    }

    [Fact]
    public async Task A_cancellation_of_a_rider_ends_the_trip_and_frees_the_driver_at_once()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var driver = await _host.AccountOfAsync(chauffeur);
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Arrived, driver);

        Assert.Equal("204", await CancelAsync(person, id, "rider_driver_late", "لا يُحفظ"));

        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal(
            (TripState.Cancelled, TripActorKind.Rider, trip.RiderId, CancellationReason.RiderDriverLate, _host.Clock.GetUtcNow()),
            (trip.State, trip.CancelledByKind, trip.CancelledById, trip.CancellationReason, trip.CancelledAt));
        // The driver still reads it, with who and why, and may take another one.
        var read = await chauffeur.AskAsync($"{Address}/{id}");
        Assert.Equal(
            ("Cancelled", """{"cancelledBy":"Rider","reason":"rider_driver_late"}"""), (read.Member("state"), read.Member("cancellation")));
        Assert.Equal("""{"items":[]}""", (await chauffeur.AskAsync($"{Address}/current")).Text);
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(await _host.SearchAsync(person), driver, await _host.AddVehicleAsync()));
        // A text beside a code that says enough is kept nowhere.
        Assert.Equal(["rider_driver_late -"], await ReasonsAsync(id, "Cancel"));
        var told = Assert.Single(await _host.EventsAsync(id, "cancelled"));
        Assert.Equal(("rider_driver_late", "Arrived"), (told.GetProperty("reason").GetString(), told.GetProperty("stateBefore").GetString()));
    }

    [Fact]
    public async Task A_driver_who_gives_a_trip_back_is_free_and_the_trip_searches_again()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var (driver, vehicle) = (await _host.AccountOfAsync(chauffeur), await _host.AddVehicleAsync());
        var id = await _host.SearchAsync(person);
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, vehicle));
        _host.Clock.Advance(TimeSpan.FromMinutes(1));

        // F-08/AC-6.
        Assert.Equal("204", await CancelAsync(chauffeur, id, "driver_vehicle_problem"));

        var read = await person.AskAsync($"{Address}/{id}");
        Assert.Equal(("Searching", ""), (read.Member("state"), read.Member("vehicle")));
        Assert.Equal(_host.Clock.GetUtcNow(), read.Json.GetProperty("moments").GetProperty("searchingAt").GetDateTimeOffset());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, read.Json.GetProperty("moments").GetProperty("acceptedAt").ValueKind);
        Assert.Equal("", read.Member("cancellation"));
        Assert.Equal(NotFound, await chauffeur.TryAsync($"{Address}/{id}"));
        Assert.Equal(AcceptOutcome.DriverGaveItBack, await _host.AcceptAsync(id, driver, vehicle));
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(await _host.SearchAsync(await _host.RiderAsync()), driver, vehicle));
        // The rows of the trip events say what was.
        Assert.Equal(
            ["Accept Searching Accepted 3", "GiveBack Accepted Searching 4"],
            await _host.QueryAsync<string>(
                $"SELECT concat_ws(' ', step, from_state, to_state, row_version) FROM trips.trip_events WHERE trip_id = '{id}' AND driver_id = '{driver}' ORDER BY row_version"));
        Assert.Single(await _host.EventsAsync(id, "returned_to_search"));
        Assert.Empty(await _host.EventsAsync(id, "cancelled"));
    }

    // The reasons

    [Fact]
    public async Task Each_actor_has_its_own_reasons()
    {
        var chauffeur = await _host.DriverAsync();
        var driver = await _host.AccountOfAsync(chauffeur);
        foreach (var reason in Enum.GetValues<CancellationReason>())
        {
            var code = CancellationReasons.CodeOf(reason);
            var (person, id) = await InAsync(TripState.Accepted, driver);

            foreach (var (user, kind) in ((AppUser, TripActorKind)[])[(chauffeur, TripActorKind.Driver), (person, TripActorKind.Rider)])
            {
                var answer = await StepAsync(user, id, "cancel", new { reason = code, text = "نص" });
                // A trip that the driver gave back is still one that its rider may cancel.
                var isOwn = CancellationReasons.ActorOf(reason) == kind;
                Assert.Equal((code, kind, isOwn ? "204" : WrongForm), (code, kind, AppUser.Short(answer)));
                Assert.Equal(isOwn ? [] : ["reason: unknown_value"], isOwn ? [] : answer.FieldErrors());
            }

            await FinishAsync(id, driver);
        }
    }

    [Theory]
    [InlineData("rider_other", null, "text: required")]
    [InlineData("rider_other", "  \t ", "text: required")]
    [InlineData("rider_other", "LONG", "text: out_of_range")]
    [InlineData("other", "نص", "reason: malformed")]
    [InlineData("RiderOther", "نص", "reason: malformed")]
    [InlineData(null, null, "reason: malformed")]
    public async Task A_reason_that_says_not_enough_is_refused_at_its_field(string? reason, string? text, string expected)
    {
        var (person, id) = await InAsync(TripState.Searching, Guid.Empty);

        var answer = await StepAsync(person, id, "cancel", new { reason, text = text == "LONG" ? new string('ن', 201) : text });

        Assert.Equal((WrongForm, expected), (AppUser.Short(answer), Assert.Single(answer.FieldErrors())));
        Assert.Equal(TripState.Searching, await StateAsync(id));
    }

    [Fact]
    public async Task Another_reason_needs_a_text_and_only_the_trip_event_keeps_it()
    {
        var chauffeur = await _host.DriverAsync();
        var (person, id) = await InAsync(TripState.Accepted, await _host.AccountOfAsync(chauffeur));

        Assert.Equal(WrongForm, await CancelAsync(chauffeur, id, "driver_other"));
        Assert.Equal("204", await CancelAsync(chauffeur, id, "driver_other", " إطار  مثقوب "));
        Assert.Equal("204", await CancelAsync(person, id, "rider_other", new string('ن', 200)));

        Assert.Equal(["driver_other إطار مثقوب"], await ReasonsAsync(id, "GiveBack"));
        Assert.Equal([$"rider_other {new string('ن', 200)}"], await ReasonsAsync(id, "Cancel"));
        Assert.DoesNotContain("مثقوب", string.Join('\n', await _host.QueryAsync<string>($"SELECT body::text FROM trips.outbox_events WHERE ordering_key = '{id}'")), StringComparison.Ordinal);
        Assert.DoesNotContain("نننن", (await person.AskAsync($"{Address}/{id}")).Text, StringComparison.Ordinal);
    }

    // The report of section 3.12

    [Fact]
    public async Task A_driver_reports_after_the_wait_and_once()
    {
        var chauffeur = await _host.DriverAsync();
        var (_, id) = await InAsync(TripState.Arrived, await _host.AccountOfAsync(chauffeur));
        // The trip keeps the wait of its request.
        await _host.SetAsync("cfg.trip.no_show_wait_min", "1");
        var arrived = _host.Clock.GetUtcNow();
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), chauffeur);

        var early = await StepAsync(chauffeur, id, "no-show");
        Assert.Equal((TooEarly, TimeSpan.FromSeconds(1)), (AppUser.Short(early), early.Headers.RetryAfter!.Delta));
        Assert.Empty(await _host.EventsAsync(id, "attention_needed"));
        await _host.AdvanceAsync(TimeSpan.FromSeconds(2), chauffeur);
        var reported = _host.Clock.GetUtcNow();
        var first = await StepAsync(chauffeur, id, "no-show");
        await _host.AdvanceAsync(TimeSpan.FromMinutes(1), chauffeur);
        var second = await StepAsync(chauffeur, id, "no-show");

        Assert.Equal((HttpStatusCode.OK, "Arrived", "5"), (first.Status, first.Member("state"), first.Member("sequence")));
        Assert.Equal((first.Status, first.Text), (second.Status, second.Text));
        var noShow = first.Json.GetProperty("noShow");
        Assert.Equal(
            (arrived.AddMinutes(10), reported), (noShow.GetProperty("possibleFrom").GetDateTimeOffset(), noShow.GetProperty("reportedAt").GetDateTimeOffset()));
        Assert.Equal(["ReportNoShow Arrived Arrived"], await _host.QueryAsync<string>(
            $"SELECT concat_ws(' ', step, from_state, to_state) FROM trips.trip_events WHERE trip_id = '{id}' AND step = 'ReportNoShow'"));
        Assert.Equal("RiderNoShow", Assert.Single(await _host.EventsAsync(id, "attention_needed")).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task A_report_needs_the_arrival_and_goes_with_the_driver_who_made_it()
    {
        var (chauffeur, other) = (await _host.DriverAsync(), await _host.DriverAsync());
        var (driver, next) = (await _host.AccountOfAsync(chauffeur), await _host.AccountOfAsync(other));
        var (person, id) = await InAsync(TripState.Accepted, driver);
        await _host.AdvanceAsync(TimeSpan.FromMinutes(11), chauffeur, other, person);

        Assert.Equal(WrongState, AppUser.Short(await StepAsync(chauffeur, id, "no-show")));
        await _host.MoveAsync(id, TripState.Arrived, driver);
        Assert.Equal(TooEarly, AppUser.Short(await StepAsync(chauffeur, id, "no-show")));
        Assert.Equal(NotFound, AppUser.Short(await StepAsync(other, id, "no-show")));
        Assert.Equal(NotFound, AppUser.Short(await StepAsync(person, id, "no-show")));
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10), chauffeur, other);
        Assert.Equal("200", AppUser.Short(await StepAsync(chauffeur, id, "no-show")));

        // The next driver waits his own minutes.
        Assert.Equal("204", await CancelAsync(chauffeur, id, "driver_emergency"));
        Assert.Null((await TripRows.ReadAsync(_host.Host, id)).NoShowReportedAt);
        await _host.MoveAsync(id, TripState.Arrived, next);
        Assert.Equal(TooEarly, AppUser.Short(await StepAsync(other, id, "no-show")));
    }

    private static async Task<string> CancelAsync(AppUser user, Guid trip, string reason, string? text = null) =>
        AppUser.Short(await StepAsync(user, trip, "cancel", new { reason, text }));

    /// <summary>A trip of a new rider in a state.</summary>
    private async Task<(AppUser Rider, Guid Trip)> InAsync(TripState state, Guid driver)
    {
        var rider = await _host.RiderAsync();
        var id = await _host.SearchAsync(rider);
        await _host.MoveAsync(id, state, driver);
        return (rider, id);
    }

    /// <summary>Whatever the state is, the driver is free after it.</summary>
    private async Task FinishAsync(Guid trip, Guid driver)
    {
        if (await StateAsync(trip) is TripState.InProgress or TripState.AwaitingPayment)
        {
            await _host.MoveAsync(trip, TripState.Completed, driver);
        }
        else if (await StateAsync(trip) is TripState.Searching or TripState.Accepted or TripState.Arrived)
        {
            await _host.MoveAsync(trip, TripState.Cancelled, driver);
        }
    }

    private async Task<TripState> StateAsync(Guid trip) => (await TripRows.ReadAsync(_host.Host, trip)).State;

    private Task<List<string>> ReasonsAsync(Guid trip, string step) => _host.QueryAsync<string>(
        $"SELECT concat_ws(' ', reason_code, coalesce(reason_text, '-')) FROM trips.trip_events WHERE trip_id = '{trip}' AND step = '{step}'");
}
