using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>
/// AC-17-p: who is available, and the one word about a driver who fell silent (PLAN-17 section 3.11, F-06/AC-6 at the
/// event). The test moves the clock, and it runs each round itself.
/// </summary>
public sealed class PresenceRoundTests(DispatchServer fixture, TestStore store)
    : IClassFixture<DispatchServer>, IClassFixture<TestStore>, IAsyncLifetime
{
    private readonly IdentityServer _server = fixture.Apps;
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private TestClock Clock => _server.Clock;

    public ValueTask InitializeAsync()
    {
        _host = _server.Start();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        // The tests of this class share the database, and a round of one must not find the drivers of another.
        await _server.QueryAsync<int>("DELETE FROM dispatch.driver_states RETURNING 1");
        await _host.DisposeAsync();
    }

    [Fact]
    public async Task A_driver_is_available_when_he_is_online_and_present_and_holds_no_trip()
    {
        var found = new List<string>();
        foreach (var isOnline in (bool[])[false, true])
        {
            foreach (var isPresent in (bool[])[false, true])
            {
                foreach (var holdsTrip in (bool[])[false, true])
                {
                    var driver = await DriverAsync(isOnline);
                    if (isPresent)
                    {
                        await SendAsync(driver);
                    }

                    if (holdsTrip)
                    {
                        _server.Trips.Open(driver.Account);
                    }

                    if (await IsAvailableAsync(driver))
                    {
                        found.Add($"{isOnline} {isPresent} {holdsTrip}");
                    }
                }
            }
        }

        Assert.Equal(["True True False"], found);
        // Nobody knows this one.
        Assert.Empty(await CallAsync<DriverWork, IReadOnlySet<Guid>>(
            _host, work => work.FindAvailableAsync([Guid.CreateVersion7()], Cancellation)));
    }

    [Fact]
    public async Task An_offline_that_waited_holds_from_the_end_of_the_trip_on()
    {
        var driver = await DriverAsync(isOnline: true);
        await SendAsync(driver);
        _server.Trips.Open(driver.Account);
        await driver.User.PostAsync("/driver/offline", new { });
        Assert.False(await IsAvailableAsync(driver));

        // The trip is over, and its event is not here yet.
        _server.Trips.Close(driver.Account);

        Assert.False(await IsAvailableAsync(driver));
        await driver.User.PostAsync("/driver/online", new { });
        Assert.True(await IsAvailableAsync(driver));
    }

    [Fact]
    public async Task Who_went_online_and_never_sent_a_place_is_no_loss()
    {
        var (never, before) = (await DriverAsync(isOnline: true), await DriverAsync(isOnline: false));
        // This one sent a place, went online a moment later, and sends nothing since then.
        await SendAsync(before);
        Clock.Advance(TimeSpan.FromSeconds(1));
        await before.User.PostAsync("/driver/online", new { });

        foreach (var _ in Enumerable.Range(0, 30))
        {
            await RunAsync();
            Clock.Advance(TimeSpan.FromSeconds(5));
        }

        Assert.Equal((0, 0), (await LossesAsync(never), await LossesAsync(before)));
        Assert.False(await IsAvailableAsync(before));
    }

    [Fact]
    public async Task A_driver_who_falls_silent_is_told_once_for_each_silence()
    {
        // He listens before he goes online. The message of that takes its time, and could come to a later connection too.
        var driver = await DriverAsync(isOnline: false);
        await using var channel = await ChannelClient.OfAsync(driver.User, host: _host);
        await driver.User.PostAsync("/driver/online", new { });
        await SendAsync(driver);
        await RunAsync();
        Assert.Equal(0, await LossesAsync(driver));

        Clock.Advance(TimeSpan.FromSeconds(60));
        await RunAsync();
        Assert.Equal(0, await LossesAsync(driver));
        Clock.Advance(TimeSpan.FromSeconds(1));
        await RunAsync();
        Assert.Equal(1, await LossesAsync(driver));
        for (var round = 0; round < 10; round++)
        {
            Clock.Advance(TimeSpan.FromSeconds(5));
            await RunAsync();
        }

        Assert.Equal(1, await LossesAsync(driver));

        // A place that the checks refuse brings nobody back.
        await SendAsync(driver, isMock: true);
        await RunAsync();
        Clock.Advance(TimeSpan.FromSeconds(1));
        await SendAsync(driver);
        await RunAsync();
        await RunAsync();
        Assert.Equal(1, await LossesAsync(driver));
        Clock.Advance(TimeSpan.FromSeconds(61));
        await RunAsync();
        Assert.Equal(2, await LossesAsync(driver));

        // The event names the driver and nothing else.
        Assert.All(
            await _server.QueryAsync<string>(
                $"SELECT body::text FROM dispatch.outbox_events WHERE type = 'dispatch.driver.presence_ended.v1' AND ordering_key = '{driver.Account}'"),
            body => Assert.Equal($$"""{"driverId": "{{driver.Account}}"}""", body));
        // The driver hears of each end and of each return.
        await EventHost.WaitUntilAsync(() => channel.Events.Count >= 5);
        Assert.Equal(
            ["1 False", "2 True", "3 False", "4 True", "5 False"],
            channel.Events.Select(heard => $"{heard.GetProperty("sequence")} {heard.GetProperty("data").GetProperty("isPresent").GetBoolean()}"));
    }

    [Fact]
    public async Task Rounds_at_the_same_moment_tell_it_once()
    {
        var drivers = new List<Driver>();
        for (var number = 0; number < 4; number++)
        {
            drivers.Add(await DriverAsync(isOnline: true));
            await SendAsync(drivers[^1]);
        }

        await RunAsync();
        Clock.Advance(TimeSpan.FromSeconds(61));
        await using var other = _server.Start();

        await Task.WhenAll(Enumerable.Range(0, 6).Select(number => RunAsync(number % 2 == 0 ? _host : other)));

        foreach (var driver in drivers)
        {
            Assert.Equal(1, await LossesAsync(driver));
        }
    }

    [Fact]
    public async Task An_offline_driver_is_never_a_loss()
    {
        var (before, after) = (await DriverAsync(isOnline: true), await DriverAsync(isOnline: true));
        await SendAsync(before);
        await SendAsync(after);
        await RunAsync();
        await before.User.PostAsync("/driver/offline", new { });
        Clock.Advance(TimeSpan.FromSeconds(61));
        await RunAsync();
        Assert.Equal((0, 1), (await LossesAsync(before), await LossesAsync(after)));

        // What the rounds saw before belongs to the time before.
        await after.User.PostAsync("/driver/offline", new { });
        await after.User.PostAsync("/driver/online", new { });
        await RunAsync();
        Assert.Equal((0, 1), (await LossesAsync(before), await LossesAsync(after)));
    }

    /// <summary>N-20: a start of the store sends no driver a false word, and it hides no true one.</summary>
    [Fact]
    public async Task A_store_that_started_a_moment_ago_makes_nobody_silent()
    {
        await using var host = _server.Start(builder => store.Container.AddTo(builder, store.Prefix));
        await StoreSettings.UntilItIsThereAsync(host);
        var (sending, waiting, silent) = (await DriverAsync(isOnline: true), await DriverAsync(isOnline: true), await DriverAsync(isOnline: true));
        foreach (var driver in (Driver[])[sending, waiting, silent])
        {
            await SendAsync(driver, host: host);
        }

        await RunAsync(host);
        Clock.Advance(TimeSpan.FromSeconds(40));
        await SendAsync(sending, host: host);
        await SendAsync(waiting, host: host);
        Clock.Advance(TimeSpan.FromSeconds(21));

        await using var keys = await store.Container.ConnectAsync();
        Assert.Equal(3, await keys.GetDatabase().KeyDeleteAsync(
            [$"{store.Prefix}:tracking:places", $"{store.Prefix}:tracking:moments", $"{store.Prefix}:tracking:points"]));
        await SendAsync(sending, host: host);
        foreach (var _ in (int[])[1, 2, 3])
        {
            await RunAsync(host);
        }

        Assert.Equal((0, 0, 1), (await LossesAsync(sending), await LossesAsync(waiting), await LossesAsync(silent)));
    }

    [Fact]
    public async Task A_server_looks_for_them_by_itself()
    {
        var driver = await DriverAsync(isOnline: true);
        await SendAsync(driver);
        await RunAsync();
        Clock.Advance(TimeSpan.FromSeconds(61));

        await using var other = _server.Start(builder => builder.ConfigureServices(services =>
            services.Configure<PresenceWatchOptions>(watch => watch.Interval = TimeSpan.FromMilliseconds(20))));
        Assert.NotNull(other.Services);
        await EventHost.WaitUntilAsync(async () => await LossesAsync(driver) == 1);

        // The servers of the tests do not look by themselves, and the real ones do every five seconds.
        Assert.Equal(TimeSpan.FromSeconds(5), new PresenceWatchOptions().Interval);
    }

    private async Task<Driver> DriverAsync(bool isOnline)
    {
        var user = await _server.DriverAsync();
        user.Host = _host;
        await user.EnterAsync();
        if (isOnline)
        {
            await user.PostAsync("/driver/online", new { });
        }

        return new(user, await _server.AccountOfAsync(user));
    }

    private async Task SendAsync(Driver driver, bool isMock = false, TaxiHost? host = null)
    {
        await using var scope = (host ?? _host).Services.CreateAsyncScope();
        var now = Clock.GetUtcNow();
        await scope.ServiceProvider.GetRequiredService<Modules.Tracking.Application.ILocationIngest>().ReceiveAsync(
            driver.Account, now, [new() { MeasuredAt = now, Place = new(33.5, 36.3), AccuracyMetres = 5, IsMock = isMock }]);
    }

    private Task<bool> RunAsync(TaxiHost? host = null) => CallAsync<PresenceRound, bool>(host ?? _host, async round =>
    {
        await round.RunAsync(Cancellation);
        return true;
    });

    private async Task<bool> IsAvailableAsync(Driver driver) => (await CallAsync<DriverWork, IReadOnlySet<Guid>>(
        _host, work => work.FindAvailableAsync([driver.Account], Cancellation))).Contains(driver.Account);

    /// <summary>How often the other modules were told that this driver fell silent.</summary>
    private async Task<int> LossesAsync(Driver driver) => (int)Assert.Single(await _server.QueryAsync<long>(
        $"SELECT count(*) FROM dispatch.outbox_events WHERE type = 'dispatch.driver.presence_ended.v1' AND ordering_key = '{driver.Account}'"));

    private static async Task<TAnswer> CallAsync<TService, TAnswer>(TaxiHost host, Func<TService, Task<TAnswer>> call)
        where TService : notnull
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private sealed record Driver(AppUser User, Guid Account);
}
