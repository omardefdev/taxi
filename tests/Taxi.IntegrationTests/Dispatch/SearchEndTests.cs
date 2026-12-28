using System.Net;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-n: a search ends by what its trip says, and by nothing else (PLAN-18 section 3.9).</summary>
public sealed class SearchEndTests(DispatchServer fixture, ITestOutputHelper output) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string FiveWithdrawn = "1 Withdrawn, 2 Withdrawn, 3 Withdrawn, 4 Withdrawn, 5 Withdrawn";

    private readonly CapturedLog _log = new();
    private SearchHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture, configure: _log.AddWithSettingsTo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-05/AC-3 at the message.</summary>
    [Fact]
    public async Task An_acceptance_withdraws_the_offers_of_the_other_four_and_each_of_them_hears_it()
    {
        var drivers = await FiveAsync(signsIn: true);
        var trip = await AskedByFiveAsync();
        var offers = await _host.OffersAsync(trip);

        var answer = await drivers[2].User.PostOnceAsync($"/driver/offers/{offers[2].Id}/accept", Guid.NewGuid(), new { });

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal("1 Withdrawn, 2 Withdrawn, 3 Accepted, 4 Withdrawn, 5 Withdrawn", await _host.TellAsync(trip, drivers));
        foreach (var driver in drivers)
        {
            Assert.Equal(
                driver == drivers[2] ? ["OfferCreated"] : ["OfferCreated", "OfferWithdrawn Withdrawn"], await _host.MessagesAsync(driver));
            Assert.Equal("""{"offer":null}""", (await driver.User.AskAsync("/driver/offers/current")).Text);
        }

        // Who lost comes too late.
        Assert.Equal("409 dispatch.offer_no_longer_open", AppUser.Short(
            await drivers[0].User.PostOnceAsync($"/driver/offers/{offers[0].Id}/accept", Guid.NewGuid(), new { })));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cancellation_withdraws_every_offer_and_ends_the_search(bool byTheRider)
    {
        var drivers = await FiveAsync();
        var rider = await _host.Trips.RiderAsync();
        var trip = await AskedByFiveAsync(await _host.Trips.AccountOfAsync(rider));
        if (byTheRider)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await TripHost.StepAsync(rider, trip, "cancel", new { reason = "rider_changed_mind" })).Status);
        }
        else
        {
            await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        }

        // A round that comes before the event sends nothing and ends nothing, also after the time of the search.
        await DriverAsync(50);
        await _host.RoundAsync();
        Assert.Equal(5, (await _host.AskedAsync(trip)).Count);
        await _host.DeliverAsync();

        Assert.Equal(FiveWithdrawn, await _host.TellAsync(trip, drivers));
        Assert.Equal((SearchEnd.Cancelled, _host.Now), await EndOfAsync(trip));
        Assert.Equal(["OfferCreated", "OfferWithdrawn Withdrawn"], await _host.MessagesAsync(drivers[4]));
        await _host.AdvanceAsync(1);
        await _host.RoundAsync();
        Assert.Equal(5, (await _host.OffersAsync(trip)).Count);
    }

    [Fact]
    public async Task A_round_sends_and_ends_nothing_before_the_event_of_the_end_came()
    {
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        await _host.DriverAsync(100);
        foreach (var seconds in (int[])[5, 5, 200])
        {
            await _host.AdvanceAsync(seconds);
            await _host.RoundAsync();
        }

        Assert.Empty(await _host.OffersAsync(trip));
        Assert.True((await _host.SearchOfAsync(trip)).IsRunning);
        await _host.DeliverAsync();
        Assert.Equal((SearchEnd.Cancelled, _host.Now), await EndOfAsync(trip));
    }

    [Fact]
    public async Task A_server_that_stops_after_the_trip_ended_leaves_a_search_that_the_event_ends()
    {
        var driver = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync(since: 175);
        await _host.RoundAsync();
        _host.Hooks.AfterEnd = _ => throw new InvalidOperationException("The server stops here.");
        await _host.AdvanceAsync(5);
        await _host.RoundAsync();
        _host.Hooks.AfterEnd = null;
        Assert.Equal(TripState.NoDriverFound, (await TripRows.ReadAsync(_host.Host, trip)).State);
        Assert.True((await _host.SearchOfAsync(trip)).IsRunning);

        await _host.DeliverAsync();

        Assert.Equal((SearchEnd.NoDriverFound, _host.Now), await EndOfAsync(trip));
        Assert.Equal("1 Expired", await _host.TellAsync(trip, driver));
    }

    [Fact]
    public async Task When_the_end_of_the_time_and_an_acceptance_meet_the_search_says_what_the_trip_says()
    {
        const int Count = 100;
        var driver = await _host.DriverAsync(100, signsIn: true);
        var won = 0;
        for (var turn = 0; turn < Count; turn++)
        {
            var trip = await _host.RequestAsync(since: 179);
            await _host.DeliverAsync(ModuleNames.Trips);
            await _host.RoundAsync();
            var offer = Assert.Single(await _host.OffersAsync(trip));
            // The acceptance came in time. The round ends the time in the moment in which it asks the trip, sometimes a little earlier.
            Task? round = null;
            _host.Hooks.BeforeAccept = async _ =>
            {
                _host.Clock.Advance(TimeSpan.FromSeconds(1));
                round = _host.RoundAsync();
                await Task.Delay(turn % 20, TestContext.Current.CancellationToken);
            };

            var answer = await driver.User.PostOnceAsync($"/driver/offers/{offer.Id}/accept", Guid.NewGuid(), new { });
            await round!;
            await AssertOneStoryAsync();
            await _host.DeliverAsync(ModuleNames.Trips);
            await AssertOneStoryAsync();

            // He is free again for the next turn.
            _host.Hooks.BeforeAccept = null;
            await _host.Trips.QueryAsync<Guid>($"UPDATE trips.trips SET state = 'Completed' WHERE id = '{trip}' AND state = 'Accepted' RETURNING id");
            await _host.AdvanceAsync(1);

            async Task AssertOneStoryAsync()
            {
                var state = (await TripRows.ReadAsync(_host.Host, trip)).State;
                var result = Assert.Single(await _host.OffersAsync(trip)).Result;
                if (state == TripState.Accepted)
                {
                    Assert.Equal((HttpStatusCode.OK, OfferResult.Accepted, SearchEnd.Accepted), (answer.Status, result, (await EndOfAsync(trip)).Outcome));
                    won++;
                }
                else
                {
                    Assert.Equal(
                        (TripState.NoDriverFound, "409 dispatch.offer_no_longer_open", OfferResult.Expired, SearchEnd.NoDriverFound),
                        (state, AppUser.Short(answer), result, (await EndOfAsync(trip)).Outcome));
                }
            }
        }

        output.WriteLine($"The driver won {won / 2} of {Count}.");
        Assert.InRange(won / 2, 1, Count - 1);
        Assert.DoesNotContain(_log.Lines, line => line.Contains("could not go on", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(TripState.Accepted, "1 Accepted, 2 Withdrawn")]
    [InlineData(TripState.Cancelled, "1 Withdrawn, 2 Withdrawn")]
    [InlineData(TripState.NoDriverFound, "1 Expired, 2 Expired")]
    public async Task An_event_that_comes_twice_or_after_the_end_was_noted_changes_nothing(TripState state, string expected)
    {
        var (driver, other) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync(since: 170);
        await _host.RoundAsync();
        switch (state)
        {
            case TripState.Accepted:
                var offer = (await _host.OffersAsync(trip))[0].Id;
                Assert.Equal(HttpStatusCode.OK, (await driver.User.PostOnceAsync($"/driver/offers/{offer}/accept", Guid.NewGuid(), new { })).Status);
                break;
            case TripState.Cancelled:
                await _host.Trips.MoveAsync(trip, state, Guid.NewGuid());
                await _host.DeliverAsync();
                break;
            default:
                await _host.AdvanceAsync(10);
                await _host.RoundAsync();
                break;
        }

        var before = await StateAsync();
        await _host.AdvanceAsync(3);
        await _host.DeliverAsync();
        Assert.Equal(before, await StateAsync());
        await _host.RepeatEventsAsync(trip);
        await _host.RepeatEventsAsync(trip);

        Assert.Equal(before, await StateAsync());
        Assert.Equal(expected, await _host.TellAsync(trip, driver, other));

        async Task<string> StateAsync() => string.Join(
            " ",
            (await _host.SearchesOfAsync(trip)).Select(search => $"{search.RowVersion} {search.Outcome} {search.EndedAt:O}")
                .Concat((await _host.OffersAsync(trip)).Select(offer => $"{offer.RowVersion} {offer.Result} {offer.EndedAt:O}"))
                .Concat(await _host.MessagesAsync(driver)).Concat(await _host.MessagesAsync(other)));
    }

    /// <summary>Five drivers in the order in which a search asks them.</summary>
    private async Task<Worker[]> FiveAsync(bool signsIn = false)
    {
        var drivers = new List<Worker>();
        for (var number = 1; number <= 5; number++)
        {
            drivers.Add(await DriverAsync(100 * number, signsIn));
        }

        return [.. drivers];
    }

    private Task<Worker> DriverAsync(int metres, bool signsIn = false) => _host.DriverAsync(metres, signsIn: signsIn);

    private async Task<Guid> AskedByFiveAsync(Guid? rider = null)
    {
        var trip = await _host.SearchAsync(rider);
        await _host.RoundAsync();
        Assert.Equal(5, (await _host.AskedAsync(trip)).Count);
        return trip;
    }

    private async Task<(SearchEnd? Outcome, DateTimeOffset? At)> EndOfAsync(Guid trip) =>
        await _host.SearchOfAsync(trip) is var search ? (search.Outcome, search.EndedAt) : default;
}
