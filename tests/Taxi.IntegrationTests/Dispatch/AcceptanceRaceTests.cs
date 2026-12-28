using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Store;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>
/// AC-18-m: two to five drivers accept one trip at the same moment, and one of them gets it (N-07). They ask two servers,
/// and several races run side by side, so that both servers and the database are busy with others too.
/// </summary>
public sealed class AcceptanceRaceTests(DispatchServer fixture, TestStore store, ITestOutputHelper output)
    : IClassFixture<DispatchServer>, IClassFixture<TestStore>
{
    private const int Lanes = 8;
    private const int MostDrivers = 5;
    private const string Lost = "409 dispatch.offer_no_longer_open";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(1000, true)]
    [InlineData(100, false)]
    public async Task One_driver_wins_each_trip(int races, bool withStore)
    {
        await using var host = await SearchHost.StartAsync(fixture, configure: withStore ? store.AddTo : null);
        await using var other = host.StartAnother();
        if (withStore)
        {
            await StoreSettings.UntilItIsThereAsync(host.Host);
            await StoreSettings.UntilItIsThereAsync(other);
        }

        var lanes = new List<Worker[]>();
        for (var lane = 0; lane < Lanes; lane++)
        {
            lanes.Add(await Task.WhenAll(Enumerable.Range(0, MostDrivers).Select(number => JoinAsync(host, number % 2 == 0 ? host.Host : other))));
        }

        var time = Stopwatch.StartNew();
        var number = -1;
        var winners = (await Task.WhenAll(lanes.Select(async (drivers, lane) =>
        {
            // The first and the last driver of a race change places, so that nobody is always the first to ask.
            var won = new Dictionary<Guid, Guid>();
            for (var race = Interlocked.Increment(ref number); race < races; race = Interlocked.Increment(ref number))
            {
                var asked = drivers.Skip(race % 2).Take(2 + (race / Lanes % (MostDrivers - 1 - (race % 2)))).ToArray();
                var (trip, winner) = await RunAsync(host, race % 3 == 0 ? [.. asked.Reverse()] : asked);
                won.Add(trip, winner);
            }

            return won;
        }))).SelectMany(won => won).ToDictionary();
        time.Stop();

        output.WriteLine($"{races} races in {time.Elapsed.TotalSeconds:F1} s, {(withStore ? "with" : "without")} the store");
        Assert.Equal(races, winners.Count);
        await AssertOneStoryAsync(host, winners);
        // Everybody won sometimes, or the test would show one order only.
        Assert.True(winners.Values.Distinct().Count() > Lanes, "The same driver of a lane won each time.");
    }

    /// <summary>
    /// An app that got no answer sends its acceptance again, and both can arrive at one moment. Without the store no lock
    /// keeps them apart, so one of them may find that its driver holds a trip already: this one.
    /// </summary>
    [Fact]
    public async Task An_acceptance_that_comes_five_times_at_one_moment_gets_one_answer()
    {
        await using var host = await SearchHost.StartAsync(fixture);
        var driver = await JoinAsync(host, host.Host);
        for (var turn = 0; turn < 100; turn++)
        {
            var (trip, offers) = await OfferAsync(host, driver);
            var key = Guid.NewGuid();

            var answers = await AtOnceAsync(5, _ => driver.User.PostOnceAsync($"/driver/offers/{offers[0].Id}/accept", key, new { }));

            Assert.All(answers, answer => Assert.Equal($$"""{"tripId":"{{trip}}"}""", answer.Text));
            Assert.Equal("1 Accepted", await host.TellAsync(trip, driver));
            await CompleteAsync(host, trip, driver);
        }

        // Nobody told him in between that he had lost it.
        Assert.Empty(await host.MessagesAsync(driver));
    }

    /// <summary>One race. The winner is free again after it.</summary>
    private static async Task<(Guid Trip, Guid Winner)> RunAsync(SearchHost host, Worker[] drivers)
    {
        var (trip, offers) = await OfferAsync(host, drivers);

        var answers = await AtOnceAsync(drivers.Length, index =>
            drivers[index].User.PostOnceAsync($"/driver/offers/{offers[index].Id}/accept", Guid.NewGuid(), new { }));

        var winner = Assert.Single(Enumerable.Range(0, answers.Length), index => answers[index].Text == $$"""{"tripId":"{{trip}}"}""");
        Assert.All(answers.Where((_, index) => index != winner), answer => Assert.Equal(Lost, AppUser.Short(answer)));
        await CompleteAsync(host, trip, drivers[winner]);
        return (trip, drivers[winner].Account);
    }

    /// <summary>A trip that searches, with an open offer for each of these drivers.</summary>
    private static async Task<(Guid Trip, TripOffer[] Offers)> OfferAsync(SearchHost host, params Worker[] drivers)
    {
        var trip = await host.RequestAsync();
        var search = Search.Begin((await host.FindAsync(trip))!, SearchRows.Terms, host.Now);
        var offers = drivers.Select(driver => SearchRows.Offer(search, host.Now, driver.Account, driver.Vehicle)).ToArray();
        await host.CallAsync<ISearchStore>(async rows =>
        {
            rows.Add(search);
            Array.ForEach(offers, rows.Add);
            await rows.SaveAsync(Cancellation);
        });
        return (trip, offers);
    }

    /// <summary>Asks so many times at one moment: everybody is ready before the first one asks.</summary>
    private static async Task<Answer[]> AtOnceAsync(int count, Func<int, Task<Answer>> ask)
    {
        using var start = new Barrier(count);
        return await Task.WhenAll(Enumerable.Range(0, count).Select(index => Task.Factory.StartNew(
            () =>
            {
                start.SignalAndWait(Cancellation);
                return ask(index);
            },
            Cancellation, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()));
    }

    /// <summary>The database lets nobody hold two trips, so his next one needs the end of this one.</summary>
    private static async Task CompleteAsync(SearchHost host, Guid trip, Worker driver) =>
        Assert.Equal([driver.Account], await host.Trips.QueryAsync<Guid>(
            $"UPDATE trips.trips SET state = 'Completed' WHERE id = '{trip}' AND state = 'Accepted' RETURNING driver_id"));

    /// <summary>The trip, its offers and its search are those of the one who got the answer.</summary>
    private static async Task AssertOneStoryAsync(SearchHost host, Dictionary<Guid, Guid> winners)
    {
        await host.CallAsync<DispatchDbContext>(async context =>
        {
            var searches = await context.Searches.AsNoTracking().Where(search => winners.Keys.Contains(search.TripId)).ToListAsync(Cancellation);
            var offers = (await context.TripOffers.AsNoTracking().Where(offer => winners.Keys.Contains(offer.TripId)).ToListAsync(Cancellation))
                .ToLookup(offer => offer.TripId);
            Assert.Equal(winners.Count, searches.Count);
            Assert.All(searches, search => Assert.Equal(SearchEnd.Accepted, search.Outcome));
            Assert.All(winners, pair =>
            {
                Assert.InRange(offers[pair.Key].Count(), 2, MostDrivers);
                Assert.Equal(pair.Value, Assert.Single(offers[pair.Key], offer => offer.Result == OfferResult.Accepted).DriverId);
                Assert.All(offers[pair.Key].Where(offer => offer.DriverId != pair.Value), offer => Assert.Equal(OfferResult.Withdrawn, offer.Result));
            });
        });
        // One step of a driver for each trip, and one event that tells it.
        var told = await host.Trips.QueryAsync<string>("SELECT ordering_key FROM trips.outbox_events WHERE type = 'trips.trip.accepted.v1'");
        Assert.Equal(winners.Keys.Select(trip => trip.ToString()).Order(), told.Order());
    }

    private static async Task<Worker> JoinAsync(SearchHost host, TaxiHost server)
    {
        var driver = await host.AddAsync(100, host.Vehicle, signsIn: true);
        driver.User.Host = server;
        return driver;
    }
}
