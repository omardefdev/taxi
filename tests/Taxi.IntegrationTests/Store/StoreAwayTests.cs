using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Trips.Application;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Store;

/// <summary>
/// AC-17-t: the table of PLAN-17 section 3.15, row by row, with a store that stops and starts in the middle of the
/// work. The channel has <see cref="ChannelOverStoreTests"/>.
/// </summary>
public sealed class StoreAwayTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(10);

    private readonly CapturedLog _log = new();
    private StoreContainer _store = null!;
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _store = await StoreContainer.StartAsync();
        _host = await TripHost.StartAsync(fixture.Apps, builder =>
        {
            // The time of a real server.
            _store.AddTo(builder, "away", TimeSpan.FromSeconds(2));
            builder.UseSetting(ChannelOverStore.Setting, "true");
            _log.AddWithSettingsTo(builder);
        });
        await StoreSettings.UntilItIsThereAsync(_host.Host);
    }

    public async ValueTask DisposeAsync()
    {
        // The tests share the database, and a round of one must not find the drivers of another.
        await _host.QueryAsync<int>("DELETE FROM dispatch.driver_states RETURNING 1");
        await _host.QueryAsync<int>("UPDATE trips.trips SET state = 'Completed' WHERE state IN ('Accepted', 'Arrived', 'InProgress') RETURNING 1");
        await _host.DisposeAsync();
        await _store.DisposeAsync();
    }

    [Theory]
    [InlineData("stops")]
    [InlineData("hangs")]
    public async Task Everybody_works_on_from_the_tables(string how)
    {
        var (rider, driver, free) = (await _host.RiderAsync(), await _host.DriverAsync(), await _host.DriverAsync());
        var (account, freeAccount) = (await _host.AccountOfAsync(driver), await _host.AccountOfAsync(free));
        await driver.PostAsync("/driver/online", new { });
        await free.PostAsync("/driver/online", new { });
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(300));
        await _host.SendPlaceAsync(free, TripHost.FromPickup(500));
        var trip = await _host.SearchAsync(rider);
        await _host.AcceptAsync(trip, account, await _host.AddVehicleAsync());
        Assert.Equal([account, freeAccount], await NearAsync());
        await RoundsAsync();

        await (how == "stops" ? _store.StopAsync() : _store.HangAsync());

        // The first request finds it out, and waits for two seconds at most. The others do not wait.
        var time = Stopwatch.StartNew();
        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(100));
        Assert.InRange(time.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        await EventHost.WaitUntilAsync(() => _log.Lines.Any(line => line.Contains("The fast store is away", StringComparison.Ordinal)));

        // A batch is judged, written and answered as always. Its first point has none before it.
        _host.Clock.Advance(AMoment);
        var now = _host.Clock.GetUtcNow();
        var inaccurate = Points.Point(now.AddSeconds(-1));
        inaccurate["accuracyMetres"] = 80;
        Assert.Equal("1 0", await driver.SendAndCountAsync(Points.BatchOf(now, [inaccurate])));
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(20), isMock: true);
        Assert.Equal(["Accepted", "Accepted", "Accuracy", "Mock"], await _host.QueryAsync<string>(
            $"SELECT verdict FROM tracking.location_pings WHERE driver_id = '{account}' ORDER BY measured_at, verdict"));

        // One driver, a list of drivers, who is near, and the one question that nobody can answer now.
        var places = await _host.Catalog.CallAsync<IDriverPlaces, DriverPlace?>(places => places.FindLastAsync(account, Cancellation));
        Assert.Equal(100, Math.Round(places!.Place.MetresTo(TripHost.FromPickup(0))));
        var presence = await _host.Catalog.CallAsync<IDriverPresence, IReadOnlyDictionary<Guid, DriverPresence>>(
            async presence => await presence.FindAsync([account, freeAccount], Cancellation));
        Assert.Equal((true, true), (presence[account].IsPresent, presence[freeAccount].IsPresent));
        Assert.Equal([account, freeAccount], await NearAsync());
        Assert.Null(await _host.Catalog.CallAsync<IDriverLocator, IReadOnlyList<LocatedDriver>?>(
            locator => locator.ListAsync(TimeSpan.FromMinutes(5), Cancellation)));

        // The trip: what the rider reads, and the arrival by the stored place, which is 100 metres away.
        var read = (await rider.AskAsync($"{TripHost.Address}/{trip}")).Json.GetProperty("driverPlace").GetProperty("place");
        Assert.Equal(TripHost.FromPickup(100), new GeoPoint(read.GetProperty("lat").GetDouble(), read.GetProperty("lng").GetDouble()));
        Assert.Equal(System.Net.HttpStatusCode.OK, (await TripHost.StepAsync(driver, trip, "arrive")).Status);

        // The wish and the state of a driver.
        Assert.Equal("Online True", await StateAsync(free));
        Assert.Equal("Offline", (await free.PostAsync("/driver/offline", new { })).Json.GetProperty("wish").GetString());
        Assert.Equal("Online", (await free.PostAsync("/driver/online", new { })).Json.GetProperty("wish").GetString());
        Assert.Equal("Online False", await StateAsync(free));

        // Both rounds. The one with a trip fell silent, and the free one sends.
        await _host.AdvanceAsync(TimeSpan.FromMinutes(6), rider, driver, free);
        await _host.SendPlaceAsync(free, TripHost.FromPickup(500));
        await RoundsAsync();
        Assert.Equal((1, 0), (await LossesAsync(account), await LossesAsync(freeAccount)));
        Assert.Equal("SignalLost", Assert.Single(await _host.EventsAsync(trip, "attention_needed")).GetProperty("reason").GetString());
        Assert.Equal(TripState.Arrived, (await TripRows.ReadAsync(_host.Host, trip)).State);

        // Whoever asks whether the server is ready hears no, and the process itself runs.
        using var client = _host.Host.CreateClient();
        for (var request = 0; request < 100; request++)
        {
            Assert.Equal(System.Net.HttpStatusCode.OK, (await free.AskAsync("/driver/state")).Status);
        }

        Assert.Equal(503, await StatusAsync(client, "/health/ready"));
        Assert.Equal(200, await StatusAsync(client, "/health"));

        await (how == "stops" ? _store.StartAgainAsync() : _store.GoOnAsync());
        await StoreSettings.UntilItIsThereAsync(_host.Host);

        Assert.Equal(200, await StatusAsync(client, "/health/ready"));
        // The store knows nobody yet, and the free driver is found all the same.
        Assert.Equal([freeAccount], await NearAsync());
        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(free, TripHost.FromPickup(510));
        Assert.Equal([freeAccount], await NearAsync());
        Assert.Equal(["Warning The fast store is away", "Information The fast store is back"], Said());
    }

    /// <summary>N-20 in small. The last criterion of it, with a restart of the server, belongs to a later plan.</summary>
    [Fact]
    public async Task After_its_return_every_driver_who_sends_is_known_again_and_nobody_was_lost()
    {
        const int Count = 50;
        var drivers = new List<(AppUser User, Guid Account)>();
        foreach (var user in await Task.WhenAll(Enumerable.Range(0, Count).Select(_ => _host.DriverAsync())))
        {
            drivers.Add((user, await _host.AccountOfAsync(user)));
        }

        await Task.WhenAll(drivers.Select(driver => driver.User.PostAsync("/driver/online", new { })));
        await SendAllAsync(300);
        var trips = new List<Guid>();
        foreach (var state in (TripState[])[TripState.Accepted, TripState.Arrived, TripState.InProgress])
        {
            var trip = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow());
            await _host.MoveAsync(trip, state, drivers[trips.Count].Account);
            trips.Add(trip);
        }

        await RoundsAsync();

        // Everything that the store held is gone. The drivers send every ten seconds, and the rounds look.
        await _store.StopAsync();
        for (var turn = 0; turn < 9; turn++)
        {
            _host.Clock.Advance(AMoment);
            await SendAllAsync(300 + turn);
            await RoundsAsync();
        }

        await _store.StartAgainAsync();
        await StoreSettings.UntilItIsThereAsync(_host.Host);
        var all = drivers.Select(driver => driver.Account).Order().ToList();
        Assert.Equal(all, (await NearAsync()).Order());
        _host.Clock.Advance(AMoment);
        await SendAllAsync(320);
        await RoundsAsync();

        Assert.Equal(all, (await NearAsync()).Order());
        Assert.Equal(all, (await _host.Catalog.CallAsync<IDriverLocator, IReadOnlyList<LocatedDriver>?>(
            locator => locator.ListAsync(TimeSpan.FromMinutes(5), Cancellation)))!.Select(driver => driver.DriverId).Order());
        Assert.All(
            (await _host.Catalog.CallAsync<IDriverPresence, IReadOnlyDictionary<Guid, DriverPresence>>(
                async presence => await presence.FindAsync(all, Cancellation))).Values, driver => Assert.True(driver.IsPresent));
        Assert.Equal([0L], await _host.QueryAsync<long>(
            $"SELECT count(*) FROM dispatch.outbox_events WHERE type = 'dispatch.driver.presence_ended.v1' AND ordering_key IN ({string.Join(", ", all.Select(id => $"'{id}'"))})"));
        Assert.Equal(
            ["Accepted", "Arrived", "InProgress"],
            await _host.QueryAsync<string>($"SELECT state FROM trips.trips WHERE id IN ({string.Join(", ", trips.Select(id => $"'{id}'"))}) ORDER BY state"));
        Assert.Equal(["Warning The fast store is away", "Information The fast store is back"], Said());

        async Task SendAllAsync(int metres) =>
            await Task.WhenAll(drivers.Select(driver => _host.SendPlaceAsync(driver.User, TripHost.FromPickup(metres))));
    }

    private async Task<IReadOnlyList<Guid>> NearAsync() => [.. (await _host.Catalog.CallAsync<IDriverLocator, IReadOnlyList<NearDriver>>(
        locator => locator.FindPresentAsync(TripHost.FromPickup(0), 2_000, 100, Cancellation))).Select(driver => driver.DriverId)];

    private async Task RoundsAsync()
    {
        await _host.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        await _host.CallAsync<LostSignals>(round => round.RunAsync(Cancellation));
    }

    private async Task<long> LossesAsync(Guid driver) => Assert.Single(await _host.QueryAsync<long>(
        $"SELECT count(*) FROM dispatch.outbox_events WHERE type = 'dispatch.driver.presence_ended.v1' AND ordering_key = '{driver}'"));

    private static async Task<string> StateAsync(AppUser driver)
    {
        var state = (await driver.AskAsync("/driver/state")).Json;
        return $"{state.GetProperty("wish").GetString()} {state.GetProperty("isPresent").GetBoolean()}";
    }

    private static async Task<int> StatusAsync(HttpClient client, string path)
    {
        using var answer = await client.GetAsync(new Uri(path, UriKind.Relative), Cancellation);
        return (int)answer.StatusCode;
    }

    /// <summary>
    /// Everything that a person has to look at, and what the base says of the store. A server in memory has no limit
    /// for a body, and says so once for a path.
    /// </summary>
    private IEnumerable<string> Said() =>
        from entry in _log.Entries
        let level = entry.GetProperty("level").GetString()
        let message = entry.GetProperty("message").GetString()!
        where (level is "Warning" or "Error" or "Critical" && !message.StartsWith("A request body size limit", StringComparison.Ordinal))
            || message.StartsWith("The fast store", StringComparison.Ordinal)
        // The error comes first, because the text of a failed test is cut off.
        let error = entry.TryGetProperty("exception", out var thrown) ? thrown.GetString()!.Split('\n')[0] + " " : ""
        select $"{level} {error}{message.Split(" (")[0]}";
}
