using System.Net;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Taxi.IntegrationTests.Store;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Persistence.Store;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-s: two servers go on with their searches while their one fast store stops and starts (PLAN-18 section 3.15).</summary>
public sealed class DispatchWithoutStoreTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private readonly CapturedLog _log = new();
    private StoreContainer _store = null!;
    private SearchHost _host = null!;
    private TaxiHost _other = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _store = await StoreContainer.StartAsync();
        _host = await SearchHost.StartAsync(fixture, configure: builder =>
        {
            _store.AddTo(builder, "dispatch", TimeSpan.FromSeconds(2));
            _log.AddWithSettingsTo(builder);
        });
        _other = _host.StartAnother();
        await StoreSettings.UntilItIsThereAsync(_host.Host);
        await StoreSettings.UntilItIsThereAsync(_other);
    }

    public async ValueTask DisposeAsync()
    {
        await _other.DisposeAsync();
        await _host.DisposeAsync();
        await _store.DisposeAsync();
    }

    [Fact]
    public async Task A_search_goes_on_through_the_loss_and_the_return_of_the_store()
    {
        // From the time of a presence on the store alone answers who is near.
        await _host.AdvanceAsync(61);
        // In the order of their arrival times, which is not the one of the straight line.
        var drivers = new List<Worker>();
        foreach (var (metres, seconds) in ((int, int)[])[(1_900, 40), (800, 90), (1_200, 120), (400, 200), (600, 250), (300, 280), (150, 300)])
        {
            drivers.Add(await _host.DriverAsync(metres, seconds, signsIn: true));
        }

        var expected = drivers.Select(driver => driver.Account).ToList();
        var trip = await _host.SearchAsync();
        Assert.True(_host.Host.Services.GetRequiredService<FastStore>().ThereSince <= _host.Now.AddSeconds(-60));
        Assert.Equal(expected, await FindAsync(trip, _host.Host));
        await _host.RoundAsync();
        Assert.Equal(expected.Take(5), await _host.AskedAsync(trip));

        await _store.StopAsync();

        // The candidates of another trip, and their order, from the stored points. The five have an offer.
        var second = await _host.SearchAsync();
        Assert.Equal(expected.Skip(5), await FindAsync(second, _host.Host));
        Assert.Equal(expected.Skip(5), await FindAsync(second, _other));
        await _host.RoundAsync(_other);
        Assert.Equal(expected.Skip(5), await _host.AskedAsync(second));

        // An acceptance without the lock.
        await AcceptAsync(drivers[0], trip);
        Assert.Equal(drivers[0].Account, (await TripRows.ReadAsync(_host.Host, trip)).DriverId);
        await _host.GoOnAsync(3);
        Assert.Equal(expected.Skip(5), (await _host.AskedAsync(second)).Take(2));

        await _store.StartAgainAsync();
        await StoreSettings.UntilItIsThereAsync(_host.Host);
        await StoreSettings.UntilItIsThereAsync(_other);

        // It is empty, and nobody has sent a point since. The stored points find everybody who is free.
        var third = await _host.SearchAsync();
        await _host.Trips.MoveAsync(second, TripState.Cancelled, Guid.NewGuid());
        await _host.DeliverAsync();
        await using (var keys = await _store.ConnectAsync())
        {
            Assert.Equal(0, await keys.GetDatabase().SortedSetLengthAsync("dispatch:tracking:places"));
        }

        Assert.Equal(expected.Skip(1), await FindAsync(third, _host.Host));
        Assert.Equal(expected.Skip(1), await FindAsync(third, _other));

        // The store loses a lock in the middle of an acceptance.
        await _host.RoundAsync(_other);
        var next = drivers[1];
        next.User.Host = _other;
        _host.Hooks.BeforeAccept = async _ =>
        {
            await using var keys = await _store.ConnectAsync();
            Assert.True(await keys.GetDatabase().KeyExistsAsync($"dispatch:dispatch:acceptances:{third:N}"));
            await _store.StopAsync();
        };
        await AcceptAsync(next, third);
        Assert.Equal((next.Account, TripState.Accepted), await TripRows.ReadAsync(_host.Host, third) is var taken ? (taken.DriverId, taken.State) : default);

        // No search failed, and nobody wrote an error. The two servers noticed what happened to the store.
        Assert.DoesNotContain(_log.Entries, entry => entry.GetProperty("level").GetString() is "Error" or "Critical");
        Assert.DoesNotContain(_log.Lines, line => line.Contains("could not", StringComparison.Ordinal));

        async Task AcceptAsync(Worker driver, Guid asked)
        {
            var offer = (await _host.OffersAsync(asked)).Single(offer => offer.DriverId == driver.Account).Id;
            Assert.Equal(HttpStatusCode.OK, (await driver.User.PostOnceAsync($"/driver/offers/{offer}/accept", Guid.NewGuid(), new { })).Status);
        }
    }

    [Fact]
    public async Task The_acceptances_of_one_trip_go_one_after_the_other_and_nobody_waits_for_another_trip()
    {
        var trip = Guid.NewGuid();
        var (now, most) = (0, 0);

        await Task.WhenAll(Enumerable.Range(0, 10).Select(number => TurnsOf(number % 2 == 0 ? _host.Host : _other).InTurnAsync(
            trip,
            async () =>
            {
                most = Math.Max(most, Interlocked.Increment(ref now));
                await Task.Delay(10, Cancellation);
                return Interlocked.Decrement(ref now);
            },
            Cancellation)));
        Assert.Equal(1, most);

        Assert.True(await TurnsOf(_host.Host).InTurnAsync(
            trip, () => TurnsOf(_other).InTurnAsync(Guid.NewGuid(), () => Task.FromResult(true), Cancellation), Cancellation));
        await using var keys = await _store.ConnectAsync();
        Assert.False(await keys.GetDatabase().KeyExistsAsync($"dispatch:dispatch:acceptances:{trip:N}"));
    }

    [Fact]
    public async Task Whoever_gets_no_turn_in_two_seconds_goes_on_without_it_and_takes_it_from_nobody()
    {
        var trip = Guid.NewGuid();
        RedisKey key = $"dispatch:dispatch:acceptances:{trip:N}";
        await using var keys = await _store.ConnectAsync();
        var start = TimeProvider.System.GetTimestamp();

        await TurnsOf(_host.Host).InTurnAsync(
            trip,
            async () =>
            {
                var holder = await keys.GetDatabase().StringGetAsync(key);
                Assert.InRange((await keys.GetDatabase().KeyTimeToLiveAsync(key))!.Value, TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10));
                Assert.True(await TurnsOf(_other).InTurnAsync(trip, () => Task.FromResult(true), Cancellation));
                Assert.InRange(TimeProvider.System.GetElapsedTime(start), TripTurns.Patience, TimeSpan.FromSeconds(5));
                Assert.Equal(holder, await keys.GetDatabase().StringGetAsync(key));
                return true;
            },
            Cancellation);

        Assert.False(await keys.GetDatabase().KeyExistsAsync(key));
    }

    [Fact]
    public async Task Whoever_worked_longer_than_his_turn_leaves_the_one_of_the_next_alone()
    {
        var trip = Guid.NewGuid();
        RedisKey key = $"dispatch:dispatch:acceptances:{trip:N}";
        await using var keys = await _store.ConnectAsync();

        // His key ended, and somebody else has the turn now.
        await TurnsOf(_host.Host).InTurnAsync(trip, () => keys.GetDatabase().StringSetAsync(key, "the next one"), Cancellation);

        Assert.Equal("the next one", await keys.GetDatabase().StringGetAsync(key));
    }

    private static ITripTurns TurnsOf(TaxiHost host) => host.Services.GetRequiredService<ITripTurns>();

    /// <summary>The candidates of a trip in their order, as this server finds them.</summary>
    private async Task<IEnumerable<Guid>> FindAsync(Guid trip, TaxiHost host)
    {
        var search = (await _host.FindAsync(trip))!;
        IReadOnlyList<Candidate> found = [];
        await _host.CallAsync<Candidates>(async candidates => found = await candidates.FindAsync(search, radiusMetres: 2_000, Cancellation), host);
        return found.Select(candidate => candidate.Driver.DriverId);
    }
}
