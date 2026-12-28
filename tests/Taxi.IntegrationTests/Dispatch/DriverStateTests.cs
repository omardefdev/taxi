using System.Net;
using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>
/// AC-17-o: the wish of a driver to get offers, by the paths of the app, by the end of a trip and by the end of a
/// session (PLAN-17 section 3.10).
/// </summary>
public sealed class DriverStateTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Online = "Online";
    private const string Waits = "Online, offline after the trip, holds a trip";
    private const string Offline = "Offline";
    private const string Holds = ", holds a trip";

    private readonly IdentityServer _server = fixture.Apps;
    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await TripHost.StartAsync(_server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_driver_goes_online_and_offline_and_a_second_call_changes_nothing()
    {
        var driver = await _host.DriverAsync();
        Assert.Equal((Offline, "0"), await ReadAsync(driver));
        // Who was never online has nothing to take back.
        Assert.Equal((Offline, "0"), await CallAsync(driver, "offline"));
        Assert.Empty(await ChangesAsync(driver));

        var first = _host.Clock.GetUtcNow();
        foreach (var _ in (int[])[1, 2, 3])
        {
            Assert.Equal((Online, "1"), await CallAsync(driver, "online"));
            Assert.Equal((Online, "1"), await ReadAsync(driver));
            _host.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        var second = _host.Clock.GetUtcNow();
        Assert.Equal((Offline, "2"), await CallAsync(driver, "offline"));
        Assert.Equal((Offline, "2"), await CallAsync(driver, "offline"));
        Assert.Equal((Offline, "2"), await ReadAsync(driver));

        Assert.Equal(["Online DriverAsked", "Offline DriverAsked"], await ChangesAsync(driver));
        Assert.Equal(
            [first, second],
            await _host.QueryAsync<DateTimeOffset>($"SELECT at FROM dispatch.wish_changes WHERE driver_id = '{await _host.AccountOfAsync(driver)}' ORDER BY at"));
    }

    [Fact]
    public async Task Two_calls_at_the_same_moment_make_one_change()
    {
        var driver = await _host.DriverAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => CallAsync(driver, "online")));

        Assert.All(answers, answer => Assert.Equal((Online, "1"), answer));
        Assert.Equal(["Online DriverAsked"], await ChangesAsync(driver));
    }

    [Fact]
    public async Task Only_a_driver_with_a_session_knows_the_paths()
    {
        var (rider, stranger) = (await _host.RiderAsync(), _server.Rider());
        foreach (var path in (string[])["/driver/online", "/driver/offline"])
        {
            Assert.Equal("404 common.not_found", AppUser.Short(await rider.PostAsync(path, new { })));
            Assert.Equal("401 identity.session_expired", AppUser.Short(await stranger.PostAsync(path, new { })));
        }

        Assert.Equal("404 common.not_found", await rider.TryAsync("/driver/state"));
        Assert.Equal("401 identity.session_expired", await stranger.TryAsync("/driver/state"));

        // A cookie of the panel is no session of an app, so a staff member is nobody here too.
        var blocked = await _host.DriverAsync();
        await _server.BlockAsync(blocked);
        Assert.Equal("403 identity.account_blocked", AppUser.Short(await blocked.PostAsync("/driver/online", new { })));
    }

    [Fact]
    public async Task The_answer_says_whether_the_driver_is_present()
    {
        var driver = await _host.DriverAsync();
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0));
        Assert.Equal("Offline, present", (await ReadAsync(driver)).State);

        // A place from before the moment of going online proves nothing.
        _host.Clock.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(Online, (await CallAsync(driver, "online")).State);
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0));
        Assert.Equal("Online, present", (await ReadAsync(driver)).State);
        Assert.Equal("Online, present", (await CallAsync(driver, "online")).State);

        _host.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Equal(Online, (await ReadAsync(driver)).State);
    }

    // The end of a trip

    [Theory]
    [InlineData(nameof(TripState.Completed))]
    [InlineData(nameof(TripState.Cancelled))]
    [InlineData(nameof(TripState.Searching))]
    public async Task An_offline_in_a_trip_waits_for_its_end(string end)
    {
        var driver = await _host.DriverAsync();
        await CallAsync(driver, "online");
        var trip = await TripOfAsync(driver);
        Assert.Equal(Online + Holds, (await ReadAsync(driver)).State);

        Assert.Equal((Waits, "2"), await CallAsync(driver, "offline"));
        Assert.Equal((Waits, "2"), await CallAsync(driver, "offline"));
        Assert.Equal((Waits, "2"), await ReadAsync(driver));
        Assert.Equal(["Online DriverAsked"], await ChangesAsync(driver));

        await EndAsync(trip, driver, Enum.Parse<TripState>(end));
        // The answer is right at once, and the row comes with the event.
        Assert.Equal(Offline, (await ReadAsync(driver)).State);
        await UntilAsync(driver, "Online DriverAsked", "Offline DriverAsked after a trip");
        Assert.Equal((Offline, "3"), await ReadAsync(driver));

        // The same events come again, and change nothing.
        await _host.QueryAsync<Guid>(
            $"""
            UPDATE trips.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[], next_attempt_at = occurred_at
            WHERE ordering_key = '{trip}' RETURNING id
            """);
        await AllHandledAsync("trips");
        Assert.Equal((Offline, "3"), await ReadAsync(driver));
        Assert.Equal(2, (await ChangesAsync(driver)).Count);
    }

    [Fact]
    public async Task Going_online_before_the_end_takes_the_offline_back()
    {
        var driver = await _host.DriverAsync();
        await CallAsync(driver, "online");
        var trip = await TripOfAsync(driver);
        await CallAsync(driver, "offline");

        Assert.Equal((Online + Holds, "3"), await CallAsync(driver, "online"));
        await EndAsync(trip, driver, TripState.Completed);
        await AllHandledAsync("trips");

        Assert.Equal((Online, "3"), await ReadAsync(driver));
        Assert.Equal(["Online DriverAsked"], await ChangesAsync(driver));
    }

    [Fact]
    public async Task An_offline_right_after_the_trip_does_not_wait_for_the_event()
    {
        var driver = await _host.DriverAsync();
        await CallAsync(driver, "online");
        var trip = await TripOfAsync(driver);
        await CallAsync(driver, "offline");
        await EndAsync(trip, driver, TripState.Cancelled);

        Assert.Equal(Offline, (await CallAsync(driver, "offline")).State);
        await AllHandledAsync("trips");

        Assert.Equal(["Online DriverAsked", "Offline DriverAsked after a trip"], await ChangesAsync(driver));
    }

    // The end of a session

    [Theory]
    [InlineData("SignedOut", false)]
    [InlineData("SignedOut", true)]
    [InlineData("AccountBlocked", false)]
    [InlineData("AccountBlocked", true)]
    [InlineData("SignedInAgain", false)]
    [InlineData("SignedInAgain", true)]
    public async Task The_end_of_the_session_ends_the_wish_that_it_set(string reason, bool inTrip)
    {
        var driver = await _host.DriverAsync();
        await CallAsync(driver, "online");
        var trip = inTrip ? await TripOfAsync(driver) : Guid.Empty;

        await (reason switch
        {
            "SignedOut" => driver.SignOutAsync(),
            "AccountBlocked" => _server.BlockAsync(driver),
            _ => driver.SignInAsync(),
        });
        await AllHandledAsync("identity");

        if (inTrip)
        {
            Assert.Equal(["Online DriverAsked"], await ChangesAsync(driver));
            Assert.Equal([reason], await _host.QueryAsync<string>(
                $"SELECT offline_after_trip FROM dispatch.driver_states WHERE driver_id = '{await _host.AccountOfAsync(driver)}'"));
            await EndAsync(trip, driver, TripState.Completed);
        }

        await UntilAsync(driver, "Online DriverAsked", $"Offline {reason}{(inTrip ? " after a trip" : "")}");
    }

    [Fact]
    public async Task Another_device_ends_the_wish_when_the_older_session_ends()
    {
        var older = await _host.DriverAsync();
        await CallAsync(older, "online");
        var newer = await older.OnAnotherDevice().EnterAsync();
        await UntilAsync(older, "Online DriverAsked", "Offline AnotherDevice");

        // In a trip both live, and the older one ends when it asks for new tokens after the trip.
        await CallAsync(newer, "online");
        var trip = await TripOfAsync(newer);
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        var newest = await older.OnAnotherDevice().EnterAsync();
        await AllHandledAsync("identity");
        Assert.Equal(Online + Holds, (await ReadAsync(newest)).State);
        await EndAsync(trip, newer, TripState.Completed);
        Assert.Equal("401 identity.session_expired", AppUser.Short(await newer.RefreshAsync()));
        await UntilAsync(newest, "Online DriverAsked", "Offline AnotherDevice", "Online DriverAsked", "Offline AnotherDevice");
        Assert.Equal(Offline, (await ReadAsync(newest)).State);
    }

    [Fact]
    public async Task The_end_of_an_older_session_leaves_the_wish_of_a_newer_one()
    {
        var older = await _host.DriverAsync();
        await CallAsync(older, "online");
        var trip = await TripOfAsync(older);
        var newer = await older.OnAnotherDevice().EnterAsync();
        Assert.Equal(Online + Holds, (await CallAsync(newer, "online")).State);

        await older.SignOutAsync();
        await AllHandledAsync("identity");
        await EndAsync(trip, newer, TripState.Completed);
        await AllHandledAsync("trips");

        Assert.Equal(Online, (await ReadAsync(newer)).State);
        Assert.Equal(["Online DriverAsked"], await ChangesAsync(newer));
        await newer.SignOutAsync();
        await UntilAsync(newer, "Online DriverAsked", "Offline SignedOut");
    }

    // What the driver hears, and what the database keeps

    [Fact]
    public async Task Each_change_reaches_the_driver_and_nobody_else()
    {
        var (driver, other, rider) = (await _host.DriverAsync(), await _host.DriverAsync(), await _host.RiderAsync());
        await using var one = await ChannelClient.OfAsync(driver);
        await using var two = await ChannelClient.OfAsync(other);
        await using var three = await ChannelClient.OfAsync(rider);

        await CallAsync(driver, "online");
        await CallAsync(driver, "online");
        var trip = await TripOfAsync(driver);
        await CallAsync(driver, "offline");
        await EndAsync(trip, driver, TripState.Cancelled);
        await UntilAsync(driver, "Online DriverAsked", "Offline DriverAsked after a trip");
        await AllHandledAsync("dispatch");
        await EventHost.WaitUntilAsync(() => Heard(one).Count >= 3);

        Assert.Equal([(Online, "1"), (Waits, "2"), (Offline, "3")], Heard(one));
        Assert.Empty(Heard(two));
        Assert.Empty(Heard(three));
        // The message holds what the answer holds, and the envelope has the sequence.
        Assert.Equal(await ReadAsync(driver), Heard(one)[^1]);
        Assert.Equal(
            ["holdsTrip", "isPresent", "offlineAfterTrip", "wish"],
            one.Events.First(IsState).GetProperty("data").EnumerateObject().Select(part => part.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_database_keeps_every_change_as_it_was()
    {
        await CallAsync(await _host.DriverAsync(), "online");
        foreach (var right in (string[])["", "GRANT UPDATE, DELETE, TRUNCATE ON dispatch.wish_changes TO CURRENT_USER; "])
        {
            foreach (var sql in (string[])["UPDATE dispatch.wish_changes SET wish = 'Offline'", "DELETE FROM dispatch.wish_changes", "TRUNCATE dispatch.wish_changes"])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => _host.QueryAsync<int>(right + sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    private async Task<Guid> TripOfAsync(AppUser driver)
    {
        var trip = await _host.SearchAsync(await _host.RiderAsync());
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(trip, await _host.AccountOfAsync(driver), await _host.AddVehicleAsync()));
        return trip;
    }

    private async Task EndAsync(Guid trip, AppUser driver, TripState end)
    {
        var account = await _host.AccountOfAsync(driver);
        await (end == TripState.Searching ? _host.GiveBackAsync(trip, account) : _host.MoveAsync(trip, end, account));
    }

    private static async Task<(string State, string Sequence)> CallAsync(AppUser driver, string path) =>
        Read(await driver.PostAsync("/driver/" + path, new { }));

    private static async Task<(string State, string Sequence)> ReadAsync(AppUser driver) => Read(await driver.AskAsync("/driver/state"));

    private static (string State, string Sequence) Read(Answer answer)
    {
        Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        return (Write(answer.Json), answer.Member("sequence")!);
    }

    private static string Write(System.Text.Json.JsonElement state) => string.Join(
        ", ",
        new[]
        {
            state.GetProperty("wish").GetString()!,
            state.GetProperty("offlineAfterTrip").GetBoolean() ? "offline after the trip" : "",
            state.GetProperty("isPresent").GetBoolean() ? "present" : "",
            state.GetProperty("holdsTrip").GetBoolean() ? "holds a trip" : "",
        }.Where(part => part.Length > 0));

    private static bool IsState(System.Text.Json.JsonElement envelope) => envelope.GetProperty("type").GetString() == "DriverStateChanged";

    private static List<(string State, string Sequence)> Heard(ChannelClient client) =>
        [.. client.Events.Where(IsState).Select(envelope => (Write(envelope.GetProperty("data")), envelope.GetProperty("sequence").GetRawText()))];

    /// <summary>The rows of a driver, the oldest first. The clock of a test stands still, and the table only grows.</summary>
    private async Task<List<string>> ChangesAsync(AppUser driver) => await _host.QueryAsync<string>(
        $"""
        SELECT wish || ' ' || reason || CASE WHEN after_trip THEN ' after a trip' ELSE '' END
        FROM dispatch.wish_changes WHERE driver_id = '{await _host.AccountOfAsync(driver)}' ORDER BY at, ctid
        """);

    private async Task UntilAsync(AppUser driver, params string[] changes)
    {
        await EventHost.WaitUntilAsync(async () => (await ChangesAsync(driver)).Count >= changes.Length);
        Assert.Equal(changes, await ChangesAsync(driver));
    }

    private Task AllHandledAsync(string schema) => EventHost.WaitUntilAsync(async () =>
        Assert.Single(await _host.QueryAsync<long>($"SELECT count(*) FROM {schema}.outbox_events WHERE handled_at IS NULL")) == 0);
}
