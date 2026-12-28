using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Persistence.Store;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// The newest place, the presence and the questions of the other modules, with a moved clock. What has two answers in
/// one test is asked on both ways: with the fast store, and from the table alone (AC-17-m and AC-17-n).
/// </summary>
public sealed class DriverPlacesTests(IdentityServer server, TestStore store) : IClassFixture<IdentityServer>, IClassFixture<TestStore>
{
    /// <summary>One degree of latitude.</summary>
    private const double MetresOfADegree = 111_195.08;

    private static readonly GeoPoint Damascus = new(33.5138, 36.2765);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_newest_moment_decides(bool withStore)
    {
        await using var side = await StartAsync(withStore, "newest");
        var driver = Guid.CreateVersion7();
        var start = side.Now;
        Assert.Null(await side.LastAsync(driver));

        await side.SendAsync(driver, (-10, 100));
        Assert.Equal((100, start.AddSeconds(-10)), await side.LastAsync(driver));

        // An older one, in a batch that comes later.
        side.Clock.Advance(TimeSpan.FromSeconds(5));
        await side.SendAsync(driver, (-40, 900));
        Assert.Equal((100, start.AddSeconds(-10)), await side.LastAsync(driver));

        // The newest one of a batch stands in its middle.
        await side.SendAsync(driver, (-3, 130), (-1, 140), (-2, 135));
        Assert.Equal((140, start.AddSeconds(4)), await side.LastAsync(driver));

        // A phone that is a minute behind: its newest points all count from their arrival, and the last one stays.
        side.Clock.Advance(TimeSpan.FromSeconds(5));
        await side.SendWithClockAsync(driver, ahead: -60, (-2, 150), (-1, 155), (0, 160));
        Assert.Equal((160, start.AddSeconds(10)), await side.LastAsync(driver));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_presence_ends_and_comes_back_by_the_clock_alone(bool withStore)
    {
        await using var side = await StartAsync(withStore, "presence");
        var (driver, stranger) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var start = side.Now;
        await side.SendAsync(driver, (0, 0));

        side.Clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(new(start, IsPresent: true), Assert.Single(await side.PresenceAsync(driver, stranger, driver)).Value);
        side.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(new(start, IsPresent: false), Assert.Single(await side.PresenceAsync(driver, stranger)).Value);

        // Points that do not count: a mock location, and one without an accuracy.
        await side.SendAsync(driver, new MeasuredPoint { MeasuredAt = side.Now, Place = Damascus, AccuracyMetres = 5, IsMock = true });
        await side.SendAsync(driver, new MeasuredPoint { MeasuredAt = side.Now.AddSeconds(-1), Place = Damascus, IsMock = false });
        Assert.Equal(new(start, IsPresent: false), (await side.PresenceAsync(driver))[driver]);

        await side.SendAsync(driver, (-2, 10));
        Assert.Equal(new(start.AddSeconds(59), IsPresent: true), (await side.PresenceAsync(driver))[driver]);
        Assert.Empty(await side.PresenceAsync());
    }

    [Fact]
    public async Task The_setting_says_how_long_a_presence_holds_and_keeps_its_order()
    {
        await using var side = await StartAsync(withStore: true, "setting");
        var driver = Guid.CreateVersion7();
        await side.SendAsync(driver, (0, 0));
        await side.Host.SetAsync("cfg.tracking.presence_ttl_s", "30");
        side.Clock.Advance(TimeSpan.FromSeconds(30));
        Assert.True((await side.PresenceAsync(driver))[driver].IsPresent);
        side.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False((await side.PresenceAsync(driver))[driver].IsPresent);

        // A driver who stands still sends every 30 seconds, and stays present for at least as long.
        await RefusedAsync("cfg.tracking.interval_idle_max_s", "31");
        await side.Host.SetAsync("cfg.tracking.presence_ttl_s", "90");
        await side.Host.SetAsync("cfg.tracking.interval_idle_max_s", "90");
        await RefusedAsync("cfg.tracking.presence_ttl_s", "89");
        await side.Host.SetAsync("cfg.tracking.interval_idle_max_s", "30");
        await side.Host.SetAsync("cfg.tracking.presence_ttl_s", "60");

        async Task RefusedAsync(string key, string value) => Assert.Equal(
            CommonErrors.ValidationFailed, (await Assert.ThrowsAsync<AppException>(() => side.Host.SetAsync(key, value))).Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_place_for_an_arrival_is_not_older_than_a_minute_and_a_mock_one_counts_while_it_is_allowed(bool withStore)
    {
        await using var side = await StartAsync(withStore, "arrival");
        var driver = Guid.CreateVersion7();
        // Longer than the time of the arrival, which is not a setting.
        await side.Host.SetAsync("cfg.tracking.presence_ttl_s", "300");
        Assert.Null(await side.NewestAsync(driver));

        await side.SendAsync(driver, (0, 40));
        foreach (var (step, isThere) in ((int, bool)[])[(59, true), (1, true), (1, false)])
        {
            side.Clock.Advance(TimeSpan.FromSeconds(step));
            Assert.Equal(isThere ? North(40) : null, await side.NewestAsync(driver));
        }

        // The phone kept the point for a while, and that counts too.
        await side.SendAsync(driver, (-50, 45));
        Assert.Equal(North(45), await side.NewestAsync(driver));
        side.Clock.Advance(TimeSpan.FromSeconds(11));
        Assert.Null(await side.NewestAsync(driver));

        MeasuredPoint Mock() => new() { MeasuredAt = side.Now, Place = Damascus, AccuracyMetres = 5, IsMock = true };
        await side.SendAsync(driver, Mock());
        Assert.Null(await side.NewestAsync(driver));
        await side.Host.SetAsync("cfg.security.mock_location_block", "off");
        side.Clock.Advance(TimeSpan.FromSeconds(1));
        await side.SendAsync(driver, Mock());
        Assert.Equal(Damascus, await side.NewestAsync(driver));
        await side.Host.SetAsync("cfg.security.mock_location_block", "on");
        await side.Host.SetAsync("cfg.tracking.presence_ttl_s", "60");
    }

    [Fact]
    public async Task What_the_store_does_not_know_the_table_says()
    {
        await using var side = await StartAsync(withStore: true, "forgets");
        await using var blind = await StartAsync(withStore: false, "", side.Clock);
        // For the time of a presence after its start a server asks the table who is near.
        side.Clock.Advance(TimeSpan.FromSeconds(61));
        var driver = Guid.CreateVersion7();
        var first = new[] { (0, 100) };
        await side.SendAsync(driver, first);
        var said = (await side.LastAsync(driver), await side.NewestAsync(driver), (await side.PresenceAsync(driver))[driver]);

        // The store starts again and has nothing.
        await using var keys = await store.Container.ConnectAsync();
        Assert.Equal(3, await keys.GetDatabase().KeyDeleteAsync(side.Keys));
        Assert.Equal(said, (await side.LastAsync(driver), await side.NewestAsync(driver), (await side.PresenceAsync(driver))[driver]));
        Assert.Empty(await side.NearAsync(Damascus, 1000, 10));

        // A point that is known brings nobody back, and a new one does.
        await side.SendAsync(driver, first);
        Assert.Empty(await side.NearAsync(Damascus, 1000, 10));
        side.Clock.Advance(TimeSpan.FromSeconds(5));
        await side.SendAsync(driver, (0, 110));
        Assert.Single(await side.NearAsync(Damascus, 1000, 10));

        // The store was away while the driver went on, and came back with his old place. Nobody calls him silent.
        for (var turn = 1; turn <= 5; turn++)
        {
            side.Clock.Advance(TimeSpan.FromSeconds(15));
            await blind.SendAsync(driver, (0, 110 + turn));
        }

        Assert.Equal((115, side.Now), await side.LastAsync(driver));
        Assert.Equal(new(side.Now, IsPresent: true), (await side.PresenceAsync(driver))[driver]);
        Assert.Equal(North(115), await side.NewestAsync(driver));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_first_question_finds_the_present_drivers_around_a_point(bool withStore)
    {
        await using var side = await StartAsync(withStore, "near");
        var (inside, outside, near, silent, behind) =
            (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await side.SendAsync(silent, (0, 5));
        side.Clock.Advance(TimeSpan.FromSeconds(61));
        await side.SendAsync(inside, (0, 990));
        await side.SendAsync(outside, (0, 1010));
        await side.SendAsync(near, (0, -20));
        await side.SendAsync(behind, (0, 300));

        var found = await side.NearAsync(Damascus, 1000, 10);
        Assert.Equal([near, behind, inside], found.Select(driver => driver.DriverId));
        Assert.Equal([20, 300, 990], found.Select(driver => (int)Math.Round(driver.Metres)));
        Assert.Equal([North(-20), North(300), North(990)], found.Select(driver => driver.Place));

        // The edge itself, by the distance that this server counts.
        Assert.Equal(3, (await side.NearAsync(Damascus, (int)Math.Ceiling(found[2].Metres), 10)).Count);
        Assert.Equal(2, (await side.NearAsync(Damascus, (int)Math.Floor(found[2].Metres), 10)).Count);
        Assert.Equal([near, behind], (await side.NearAsync(Damascus, 5000, 2)).Select(driver => driver.DriverId));
        Assert.Empty(await side.NearAsync(new(35, 40), 1000, 10));

        // The silent one takes no place of the ones who are there.
        Assert.Equal(4, (await side.NearAsync(Damascus, 5000, 4)).Count);
        side.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Empty(await side.NearAsync(Damascus, 5000, 10));
    }

    [Fact]
    public async Task The_second_question_lists_the_drivers_of_the_last_minutes()
    {
        await using var side = await StartAsync(withStore: true, "list");
        var (old, silent, present) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await side.SendAsync(old, (0, 10));
        side.Clock.Advance(TimeSpan.FromSeconds(1));
        await side.SendAsync(silent, (0, 20));
        side.Clock.Advance(TimeSpan.FromMinutes(10));
        await side.SendAsync(present, (0, 30));

        Assert.Equal(
            new[] { (silent, North(20), side.Now.AddMinutes(-10), false), (present, North(30), side.Now, true) },
            (await side.ListAsync(TimeSpan.FromMinutes(10)))!.OrderBy(driver => driver.At)
                .Select(driver => (driver.DriverId, driver.Place, driver.At, driver.IsPresent)));

        // Twelve hours after its moment a place is gone from the store, and the table still knows it.
        side.Clock.Advance(TimeSpan.FromHours(12) - TimeSpan.FromMinutes(10));
        Assert.Equal(2, (await side.ListAsync(TimeSpan.FromDays(1)))!.Count);
        await side.SendAsync(present, (0, 40));
        await using var keys = await store.Container.ConnectAsync();
        Assert.Equal(2, await keys.GetDatabase().HashLengthAsync(side.Keys[2]));
        Assert.Equal(2, await keys.GetDatabase().SortedSetLengthAsync(side.Keys[0]));
        Assert.All(side.Keys, key => Assert.InRange(keys.GetDatabase().KeyTimeToLive(key)!.Value.TotalHours, 11, 12));
        side.Clock.Advance(TimeSpan.FromHours(24));
        Assert.Equal(20, (await side.LastAsync(silent))!.Value.North);
        Assert.Empty((await side.ListAsync(TimeSpan.FromDays(2)))!);
    }

    [Fact]
    public async Task Without_the_store_nobody_lists_the_drivers_of_the_last_minutes()
    {
        await using var side = await StartAsync(withStore: false, "");
        var driver = Guid.CreateVersion7();
        await side.SendAsync(driver, (0, 10));

        Assert.Single(await side.NearAsync(Damascus, 1000, 10));
        Assert.Null(await side.ListAsync(TimeSpan.FromMinutes(10)));
        Assert.True((await side.PresenceAsync(driver))[driver].IsPresent);
        Assert.Equal((10, side.Now), await side.LastAsync(driver));
    }

    /// <summary>
    /// The store may have started a moment ago with nothing, and the server too. A driver who sent his place before that
    /// is found from the first second on, and from the time of a presence on the store answers alone.
    /// </summary>
    [Fact]
    public async Task A_store_that_came_a_moment_ago_hides_nobody()
    {
        await using var blind = await StartAsync(withStore: false, "");
        var clock = blind.Clock;
        var (before, after) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await blind.SendAsync(before, (0, 100));
        clock.Advance(TimeSpan.FromSeconds(10));

        await using var side = await StartAsync(withStore: true, "young", clock);
        await side.SendAsync(after, (0, 200));
        Assert.Equal([before, after], await FoundAsync());
        clock.Advance(TimeSpan.FromSeconds(50));
        Assert.Equal([before, after], await FoundAsync());

        // Who wrote into the table alone shows whether it is asked: from the same second on it is not.
        await blind.SendAsync(before, (0, 100));
        clock.Advance(TimeSpan.FromSeconds(9));
        Assert.Equal([before, after], await FoundAsync());
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([after], await FoundAsync());

        async Task<IEnumerable<Guid>> FoundAsync() => (await side.NearAsync(Damascus, 1000, 10)).Select(driver => driver.DriverId);
    }

    /// <summary>The point before the first one of a batch is the newest one of the store.</summary>
    [Fact]
    public async Task A_jump_between_two_batches_is_refused()
    {
        await using var side = await StartAsync(withStore: true, "jump");
        await using var blind = await StartAsync(withStore: false, "", side.Clock);
        var (driver, other) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await side.SendAsync(driver, (0, 0));
        await blind.SendAsync(other, (0, 0));
        side.Clock.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(1, (await side.SendAsync(driver, (0, 5000))).RefusedPoints);
        Assert.Equal(0, (await side.LastAsync(driver))!.Value.North);
        // Without the store the first point of a batch has none before it.
        Assert.Equal(0, (await blind.SendAsync(other, (0, 5000))).RefusedPoints);
    }

    /// <summary>The index of the store ends before the poles. Such a point must not look like a store that is away.</summary>
    [Fact]
    public async Task A_place_that_the_index_cannot_take_harms_nobody()
    {
        await using var side = await StartAsync(withStore: true, "pole");
        side.Clock.Advance(TimeSpan.FromSeconds(61));
        var (driver, polar) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await side.SendAsync(driver, (0, 0));
        await side.SendAsync(polar, new MeasuredPoint { MeasuredAt = side.Now, Place = new(-90, 180), AccuracyMetres = 5, IsMock = false });

        Assert.True(side.Host.Services.GetRequiredService<FastStore>().IsThere);
        Assert.Equal(new(-90, 180), await side.NewestAsync(polar));
        Assert.Equal(2, (await side.ListAsync(TimeSpan.FromMinutes(1)))!.Count);
        Assert.Empty(await side.NearAsync(new(90, 0), 1000, 10));
        Assert.Single(await side.NearAsync(Damascus, 1000, 10));
    }

    private static GeoPoint North(int metres) => new(Damascus.Lat + (metres / MetresOfADegree), Damascus.Lng);

    private async Task<Side> StartAsync(bool withStore, string name, TestClock? clock = null)
    {
        if (clock is null)
        {
            // The tests share the table, and each one begins at the same moment. Without the store the table answers.
            clock = new();
            await server.QueryAsync<int>("DELETE FROM tracking.location_pings RETURNING 1");
        }

        var prefix = store.Prefix + "-" + name;
        var host = server.Start(builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
            if (withStore)
            {
                store.Container.AddTo(builder, prefix);
            }
        });
        if (withStore)
        {
            await StoreSettings.UntilItIsThereAsync(host);
        }

        return new(host, clock, [$"{prefix}:tracking:places", $"{prefix}:tracking:moments", $"{prefix}:tracking:points"]);
    }

    /// <summary>A server, and what its other modules ask of the module Tracking.</summary>
    private sealed class Side(TaxiHost host, TestClock clock, RedisKey[] keys) : IAsyncDisposable
    {
        public TaxiHost Host => host;

        public TestClock Clock => clock;

        public RedisKey[] Keys => keys;

        public DateTimeOffset Now => clock.GetUtcNow();

        /// <summary>A batch of points: the seconds from now on, and the metres north of the first place.</summary>
        public Task<LocationsReceived> SendAsync(Guid driver, params (int Seconds, int North)[] points) => SendWithClockAsync(driver, 0, points);

        public Task<LocationsReceived> SendWithClockAsync(Guid driver, int ahead, params (int Seconds, int North)[] points) =>
            host.Services.GetRequiredService<ILocationIngest>().ReceiveAsync(driver, Now.AddSeconds(ahead), [.. points.Select(point => new MeasuredPoint
            {
                MeasuredAt = Now.AddSeconds(ahead + point.Seconds),
                Place = North(point.North),
                AccuracyMetres = 30,
                IsMock = false,
            })]);

        public Task<LocationsReceived> SendAsync(Guid driver, MeasuredPoint point) =>
            host.Services.GetRequiredService<ILocationIngest>().ReceiveAsync(driver, Now, [point]);

        /// <summary>The metres north of the first place, and the moment.</summary>
        public async Task<(int North, DateTimeOffset At)?> LastAsync(Guid driver) =>
            await AskAsync<IDriverPlaces, DriverPlace?>(places => places.FindLastAsync(driver, Cancellation)) is { } last
                ? ((int)Math.Round((last.Place.Lat - Damascus.Lat) * MetresOfADegree), last.At)
                : null;

        public Task<GeoPoint?> NewestAsync(Guid driver) => AskAsync<IDriverPlaces, GeoPoint?>(places => places.FindNewestAsync(driver, Cancellation));

        public Task<IReadOnlyDictionary<Guid, DriverPresence>> PresenceAsync(params Guid[] drivers) =>
            AskAsync<IDriverPresence, IReadOnlyDictionary<Guid, DriverPresence>>(presence => presence.FindAsync(drivers, Cancellation));

        public Task<IReadOnlyList<NearDriver>> NearAsync(GeoPoint point, int within, int most) =>
            AskAsync<IDriverLocator, IReadOnlyList<NearDriver>>(locator => locator.FindPresentAsync(point, within, most, Cancellation));

        public Task<IReadOnlyList<LocatedDriver>?> ListAsync(TimeSpan oldest) =>
            AskAsync<IDriverLocator, IReadOnlyList<LocatedDriver>?>(locator => locator.ListAsync(oldest, Cancellation));

        public ValueTask DisposeAsync() => host.DisposeAsync();

        private async Task<TAnswer> AskAsync<TService, TAnswer>(Func<TService, Task<TAnswer>> question)
            where TService : notnull
        {
            await using var scope = host.Services.CreateAsyncScope();
            return await question(scope.ServiceProvider.GetRequiredService<TService>());
        }
    }
}
