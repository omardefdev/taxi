using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-d and AC-18-e: how a search begins, and how the rounds of one server and of two lead it (PLAN-18 sections 3.1 and 3.2).</summary>
public sealed class SearchTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private readonly CapturedLog _log = new();
    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture, configure: _log.AddWithSettingsTo);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_event_of_a_trip_begins_one_search()
    {
        var start = _host.Now;
        var trip = await _host.RequestAsync();
        await _host.AdvanceAsync(3);
        await _host.DeliverAsync();

        var search = Assert.Single(await _host.SearchesOfAsync(trip));
        Assert.Equal(
            (2, DispatchMode.Broadcast, start, start.AddSeconds(180), true),
            (search.TripVersion, search.Mode, search.StartedAt, search.EndsAt, search.IsRunning));

        // It comes once more: the inbox knows it. And when the inbox forgot it, the search itself is there.
        await ComesAgainAsync();
        await _host.Trips.QueryAsync<int>("DELETE FROM dispatch.inbox_events RETURNING 1");
        await ComesAgainAsync();
        Assert.Equal(search.Id, Assert.Single(await _host.SearchesOfAsync(trip)).Id);

        async Task ComesAgainAsync()
        {
            await _host.Trips.QueryAsync<int>(
                $"UPDATE trips.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[] WHERE ordering_key = '{trip}' RETURNING 1");
            await _host.DeliverAsync();
            Assert.Equal([0L], await _host.Trips.QueryAsync<long>("SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL"));
        }
    }

    [Fact]
    public async Task A_trip_that_was_cancelled_before_its_event_gets_no_search()
    {
        var trip = await _host.RequestAsync();
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());

        await _host.DeliverAsync();

        Assert.Empty(await _host.SearchesOfAsync(trip));
    }

    [Fact]
    public async Task A_trip_that_a_driver_gave_back_searches_from_zero_with_the_values_of_that_moment()
    {
        var driver = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        // Nobody is there who may get it, so the radius grows.
        _host.FallSilent(driver);
        await _host.AdvanceAsync(61);
        await _host.RoundAsync();
        Assert.Equal(8_000, (await _host.SearchOfAsync(trip)).RadiusMetres);
        await _host.Trips.SetAsync("cfg.dispatch.search_timeout_s", "120");

        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, driver.Account, _host.Vehicle));
        await _host.AdvanceAsync(30);
        await _host.Trips.GiveBackAsync(trip, driver.Account);
        await _host.DeliverAsync();

        var searches = await _host.SearchesOfAsync(trip);
        Assert.Equal(
            [(2, SearchEnd.Accepted, 180, 8_000), (4, null, 120, 2_000)],
            searches.Select(search => (search.TripVersion, search.Outcome, search.SearchSeconds, search.RadiusMetres)));
        Assert.Equal(_host.Now, searches[1].StartedAt);
    }

    /// <summary>Both begin with the word that the trip was given back, when the word of the acceptance never came.</summary>
    [Fact]
    public async Task A_search_that_nobody_ended_is_over_when_the_trip_searches_again()
    {
        var driver = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, driver.Account, _host.Vehicle));
        await _host.Trips.QueryAsync<int>($"UPDATE trips.outbox_events SET parked_at = now() WHERE ordering_key = '{trip}' AND handled_at IS NULL RETURNING 1");
        await _host.Trips.GiveBackAsync(trip, driver.Account);

        await _host.DeliverAsync();

        Assert.Equal([SearchEnd.Accepted, null], (await _host.SearchesOfAsync(trip)).Select(search => search.Outcome));
    }

    [Fact]
    public async Task The_search_of_before_sends_nothing_when_the_trip_searches_again()
    {
        var first = await _host.DriverAsync(100);
        var trip = await _host.SearchAsync();
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, first.Account, _host.Vehicle));
        await _host.Trips.GiveBackAsync(trip, first.Account);
        var second = await _host.DriverAsync(200);

        // No event came yet, so the search of before still runs.
        await _host.RoundAsync();
        Assert.Empty(await _host.OffersAsync(trip));

        await _host.DeliverAsync();
        await _host.RoundAsync();
        var offer = Assert.Single(await _host.OffersAsync(trip));
        Assert.Equal((second.Account, (await _host.SearchOfAsync(trip)).Id), (offer.DriverId, offer.SearchId));
    }

    [Fact]
    public async Task A_trip_that_was_given_back_twice_before_its_events_came_has_one_search()
    {
        var trip = await _host.RequestAsync();
        foreach (var metres in (int[])[100, 200])
        {
            var driver = await _host.DriverAsync(metres);
            Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, driver.Account, _host.Vehicle));
            await _host.Trips.GiveBackAsync(trip, driver.Account);
        }

        await _host.DeliverAsync();

        Assert.Equal([(6L, true)], (await _host.SearchesOfAsync(trip)).Select(search => ((long)search.TripVersion, search.IsRunning)));
        Assert.Equal([0L], await _host.Trips.QueryAsync<long>("SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL"));
    }

    [Fact]
    public async Task A_round_writes_nothing_for_a_search_that_changed_while_it_asked()
    {
        _host.Mode = DispatchMode.Sequential;
        var (first, second) = (await _host.DriverAsync(100), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        // Another round is faster, and its driver says no before this one goes on with the same driver.
        _host.WhileAsking = async () =>
        {
            await _host.RoundAsync();
            var offer = Assert.Single(await _host.OffersAsync(trip));
            await _host.CallAsync<Modules.Dispatch.Application.OfferAnswers>(
                answers => answers.RejectAsync(offer.DriverId, offer.Id, Cancellation));
        };

        await _host.RoundAsync();

        Assert.Equal(["1 Rejected", "2 Open"], (await _host.TellAsync(trip, first, second)).Split(", ").Order());
    }

    [Fact]
    public async Task What_staff_change_during_a_search_counts_for_the_next_one()
    {
        var rider = await _host.Trips.RiderAsync();
        var first = await _host.Trips.SearchAsync(rider);
        await _host.DeliverAsync();

        await _host.Trips.CallAsync<IServiceTypes>(types => types.ChangeAsync(
            Actor.System, _host.Trips.Type, CatalogCalls.TypeForm("اقتصادي", "Economy", mode: DispatchMode.Manual), 1, Cancellation));
        foreach (var (key, value) in new[]
            {
                ("initial_radius_km", "3"), ("offer_timeout_s", "20"), ("broadcast_size", "6"), ("search_timeout_s", "200"),
                ("radius_widenings", "1"), ("radius_factor", "3"), ("manual_search_timeout_s", "700"),
            })
        {
            await _host.Trips.SetAsync($"cfg.dispatch.{key}", value);
        }

        await _host.RoundAsync();
        Assert.Equal((DispatchMode.Sequential, new SearchTerms(2, 15, 5, 180, 2, 2, 600)), TermsOf(await _host.SearchOfAsync(first)));
        await _host.Trips.MoveAsync(first, TripState.Cancelled, Guid.NewGuid());

        var second = await _host.Trips.SearchAsync(rider);
        await _host.DeliverAsync();
        Assert.Equal((DispatchMode.Manual, new SearchTerms(3, 20, 6, 200, 1, 3, 700)), TermsOf(await _host.SearchOfAsync(second)));

        static (DispatchMode, SearchTerms) TermsOf(Search search) => (search.Mode, new(
            search.InitialRadiusKm, search.OfferSeconds, search.BroadcastSize, search.SearchSeconds, search.RadiusWidenings, search.RadiusFactor,
            search.ManualSearchSeconds));
    }

    /// <summary>C-02/AC-9.</summary>
    [Fact]
    public async Task A_new_server_goes_on_with_a_search_and_ends_it_at_its_original_time()
    {
        var trip = await _host.SearchAsync();
        await _host.GoOnAsync(80);
        var end = (await _host.SearchOfAsync(trip)).EndsAt;
        Assert.Equal(TimeSpan.FromSeconds(100), end - _host.Now);

        await using var other = _host.StartAnother();
        var driver = await _host.DriverAsync(100);
        await _host.AdvanceAsync(5);
        await _host.RoundAsync(other);
        Assert.Equal([driver.Account], await _host.AskedAsync(trip));

        _host.FallSilent(driver);
        await _host.AdvanceAsync(94.999);
        await _host.RoundAsync(other);
        Assert.Equal(TripState.Searching, await StateAsync(trip));
        await _host.AdvanceAsync(0.001);
        await _host.RoundAsync(other);
        Assert.Equal((TripState.NoDriverFound, SearchEnd.NoDriverFound), (await StateAsync(trip), (await _host.SearchOfAsync(trip)).Outcome));
    }

    [Fact]
    public async Task Two_servers_make_one_set_of_offers()
    {
        const int Count = 100;
        await using var other = _host.StartAnother();
        for (var number = 0; number < 7; number++)
        {
            await _host.DriverAsync(100 * (number + 1));
        }

        var expected = (List<string>)[.. Enumerable.Range(1, 5).Select(rank => $"{rank} {rank * 10}")];
        for (var turn = 0; turn < Count; turn++)
        {
            // The events of the trips alone: nobody here hears what the dispatch tells of its offers.
            var trip = await _host.RequestAsync();
            await _host.DeliverAsync(ModuleNamesOfTrips);

            await Task.WhenAll(_host.RoundAsync(), _host.RoundAsync(other));

            var offers = await _host.OffersAsync(trip);
            Assert.Equal(expected, offers.Select(offer => $"{offer.Rank} {offer.ArrivalSeconds}"));
            await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
            await _host.DeliverAsync(ModuleNamesOfTrips);
        }

        Assert.DoesNotContain(_log.Lines, line => line.Contains("could not go on", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_search_that_fails_stops_no_other_one_and_is_tried_again()
    {
        var driver = await _host.DriverAsync(100);
        var broken = await _host.SearchAsync();
        var whole = await _host.SearchAsync();
        _host.Hooks.BeforeFind = trip => trip == broken ? throw new TimeoutException($"No answer for {trip}") : Task.CompletedTask;

        await _host.RoundAsync();

        Assert.Equal([driver.Account], await _host.AskedAsync(whole));
        Assert.Empty(await _host.OffersAsync(broken));
        // One warning that says what kind of failure it was, and nothing of the trip.
        var warning = Assert.Single(_log.Entries, entry => entry.GetProperty("level").GetString() == "Warning"
            && entry.GetProperty("message").GetString()!.Contains("search", StringComparison.Ordinal));
        Assert.Equal(
            "A search for a driver could not go on (TimeoutException). The next round tries it again", warning.GetProperty("message").GetString());
        Assert.DoesNotContain(broken.ToString(), warning.GetRawText(), StringComparison.Ordinal);

        _host.Hooks.BeforeFind = null;
        await _host.Trips.MoveAsync(whole, TripState.Cancelled, Guid.NewGuid());
        await _host.DeliverAsync();
        await _host.RoundAsync();
        Assert.Equal([driver.Account], await _host.AskedAsync(broken));
    }

    [Fact]
    public async Task A_server_sends_the_first_offer_when_the_search_begins_and_the_next_one_after_a_rejection()
    {
        // It never looks by itself, so nothing but the signal can call it.
        await using var server = _host.StartAnother(builder => builder.ConfigureServices(services => services.Configure<SearchWatchOptions>(
            watch => (watch.IsOn, watch.Interval) = (true, Timeout.InfiniteTimeSpan))));
        _host.Mode = DispatchMode.Sequential;
        var (first, second) = (await _host.DriverAsync(100), await _host.DriverAsync(200));
        var trip = await _host.RequestAsync();

        await SearchHost.DeliverInAsync(server);
        await EventHost.WaitUntilAsync(async () => (await _host.AskedAsync(trip)).SequenceEqual([first.Account]));

        await _host.CallAsync<Modules.Dispatch.Application.OfferAnswers>(
            async answers => await answers.RejectAsync(first.Account, (await _host.OffersAsync(trip))[0].Id, Cancellation), server);
        await EventHost.WaitUntilAsync(async () => (await _host.AskedAsync(trip)).SequenceEqual([second.Account]));

        // The real ones look every second too.
        Assert.Equal((true, TimeSpan.FromSeconds(1)), (new SearchWatchOptions().IsOn, new SearchWatchOptions().Interval));
    }

    private static readonly string[] ModuleNamesOfTrips = [Shared.ModuleNames.Trips];

    private async Task<TripState> StateAsync(Guid trip) => (await Trips.TripRows.ReadAsync(_host.Host, trip)).State;
}
