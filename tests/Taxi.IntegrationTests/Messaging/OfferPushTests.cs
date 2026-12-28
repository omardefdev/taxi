using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Modules.Messaging.Domain;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-j and AC-19-k: the push of an offer, and the one for a driver who fell silent (PLAN-19 sections 3.7 and 3.12).</summary>
public sealed class OfferPushTests(DispatchServer fixture, ITestOutputHelper output) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Current = "/driver/offers/current";

    private NoticeHost _host = null!;
    private Worker _driver = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture);
        _driver = await _host.DriverAsync();
        await NoticeHost.BringTokenAsync(_driver.User, "phone-of-driver");
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // An offer

    [Fact]
    public async Task An_offer_whose_card_was_read_gets_no_push()
    {
        await OfferAsync();
        await _host.RoundAfterAsync(2);
        Assert.Contains("\"secondsLeft\":13", (await _driver.User.AskAsync(Current)).Text, StringComparison.Ordinal);

        await _host.RoundAfterAsync(3);
        await _host.RoundAfterAsync(5);

        Assert.Empty(_host.Pushes.Got);
        await AssertEndedAsync(PushState.Received);
    }

    /// <summary>F-06/AC-4 at the server.</summary>
    [Fact]
    public async Task An_offer_that_nobody_read_goes_out_with_the_time_that_is_left()
    {
        var trip = await OfferAsync();
        var offer = Assert.Single(await _host.Search.OffersAsync(trip));

        await _host.RoundAfterAsync(4.9);
        Assert.Empty(_host.Pushes.Got);
        await _host.RoundAfterAsync(0.1);
        await _host.RoundAfterAsync(5);

        var (push, _) = Assert.Single(_host.Pushes.Got);
        Assert.Equal(offer.Deadline, push.EndsAt);
        Assert.Equal(offer.SentAt.AddSeconds(15), push.EndsAt);
        Assert.Equal("رحلة جديدة على بعد 4 دقائق.", push.Text);
        Assert.Equal(
            (AccountKind.Driver, (Guid?)null, offer.Id, "offers", $"offer-{offer.Id}"),
            (push.Reader, push.TripId, push.OfferId!.Value, push.Channel, push.Name));
        await AssertEndedAsync(PushState.Taken);
        // It stands in no list, and the channel has its card and no second message.
        Assert.Empty(await NoticeHost.TextsAsync(_driver.User));
        Assert.Empty(await _host.MessagesAsync("NotificationCreated"));
    }

    [Theory]
    [InlineData("another driver")]
    [InlineData("the rider")]
    [InlineData("staff")]
    [InlineData("his no")]
    public async Task An_offer_that_ended_before_its_push_says_nothing(string end)
    {
        var rider = Guid.NewGuid();
        var trip = await OfferAsync(rider);
        _host.Clock.Advance(TimeSpan.FromSeconds(3));
        switch (end)
        {
            case "another driver":
                await _host.Trips.AcceptAsync(trip, Guid.NewGuid(), _host.Search.Vehicle);
                await _host.DeliverAsync();
                break;
            case "the rider":
                await _host.CancelAsync(trip, TripActor.Rider(rider), CancellationReason.RiderChangedMind);
                break;
            case "staff":
                await _host.CancelAsync(trip, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminDuplicate);
                break;
            default:
                var offer = Assert.Single(await _host.Search.OffersAsync(trip)).Id;
                Assert.Equal(HttpStatusCode.NoContent, (await _driver.User.PostAsync($"/driver/offers/{offer}/reject", new { })).Status);
                break;
        }

        await _host.RoundAfterAsync(2);
        await _host.RoundAfterAsync(5);

        Assert.DoesNotContain(_host.Pushes.Got, got => got.Push.Kind == "ntf.offer_new_driver");
        await AssertEndedAsync(PushState.Failed);
    }

    [Fact]
    public async Task A_delay_that_is_longer_than_the_offer_lets_no_push_out()
    {
        await _host.SetAsync("cfg.messaging.push_delay_s", "20");
        await OfferAsync();

        for (var second = 0; second < 25; second++)
        {
            await _host.RoundAfterAsync(1);
        }

        Assert.Empty(_host.Pushes.Got);
        await AssertEndedAsync(PushState.Failed);
    }

    [Fact]
    public async Task By_the_straight_line_the_push_has_no_minutes()
    {
        _host.Trips.Catalog.Maps.Routes.Reply = PlayedMapService.Break();
        await OfferAsync();

        await _host.RoundAfterAsync(5);

        Assert.Equal("رحلة جديدة.", Assert.Single(_host.Pushes.Got).Push.Text);
    }

    [Fact]
    public async Task A_question_about_the_offer_that_fails_is_asked_again_while_the_offer_waits()
    {
        await OfferAsync();
        _host.Faults.Throw("standing");
        await _host.RoundAfterAsync(5);
        Assert.Empty(_host.Pushes.Got);
        _host.Faults.Before.Clear();

        await _host.RoundAfterAsync(2);

        Assert.Equal(8, (Assert.Single(_host.Pushes.Got).Push.EndsAt - _host.Now).TotalSeconds);
    }

    /// <summary>The deadline runs since the offer was sent, so a late event leaves less to wait for.</summary>
    [Fact]
    public async Task The_wait_of_an_offer_counts_from_its_sending_also_when_its_event_comes_late()
    {
        await _host.Search.SearchAsync();
        await _host.Search.RoundAsync();
        _host.Clock.Advance(TimeSpan.FromSeconds(3));
        await _host.DeliverAsync();

        await _host.RoundAfterAsync(1.9);
        Assert.Empty(_host.Pushes.Got);
        await _host.RoundAfterAsync(0.1);
        Assert.Single(_host.Pushes.Got);
    }

    // The note that a card was read

    [Fact]
    public async Task Only_the_first_reading_is_noted_and_the_offer_does_not_change()
    {
        var trip = await OfferAsync();
        var before = Assert.Single(await _host.Search.OffersAsync(trip));
        var at = _host.Now;
        await _driver.User.AskAsync(Current);
        _host.PassSecond();
        await _driver.User.AskAsync(Current);

        Assert.Equal([$"{before.Id} True"], await _host.Trips.QueryAsync<string>(
            $"SELECT offer_id || ' ' || CASE WHEN received_at = '{at:O}' THEN 'True' ELSE 'False' END FROM dispatch.offer_receipts WHERE offer_id = '{before.Id}'"));
        Assert.Equal(before.RowVersion, Assert.Single(await _host.Search.OffersAsync(trip)).RowVersion);
        // A later reading is no failure, so it leaves no warning behind.
        await _host.Search.CallAsync<ISearchStore>(
            store => store.NoteReceiptAsync(new() { OfferId = before.Id, ReceivedAt = _host.Now }, Cancellation));
    }

    [Fact]
    public async Task A_note_that_cannot_be_written_keeps_no_card_back()
    {
        await OfferAsync();
        await _host.Trips.QueryAsync<int>("ALTER TABLE dispatch.offer_receipts RENAME TO offer_receipts_away");
        try
        {
            Assert.Contains("\"secondsLeft\":15", (await _driver.User.AskAsync(Current)).Text, StringComparison.Ordinal);
        }
        finally
        {
            await _host.Trips.QueryAsync<int>("ALTER TABLE dispatch.offer_receipts_away RENAME TO offer_receipts");
        }
    }

    /// <summary>
    /// Each driver reads his card at the moment at which he accepts. Every acceptance gets the answer that it gets without
    /// a reading. Half of the 1,000 runs have none, so that both times stand beside each other.
    /// </summary>
    [Fact]
    public async Task A_thousand_acceptances_beside_a_reading_of_the_card_all_work()
    {
        const int Lanes = 8;
        var drivers = new List<Worker>();
        for (var lane = 0; lane < Lanes; lane++)
        {
            drivers.Add(await _host.DriverAsync());
        }

        var times = new Dictionary<bool, List<double>> { [false] = [], [true] = [] };
        var number = -1;
        await Task.WhenAll(drivers.Select(async driver =>
        {
            for (var run = Interlocked.Increment(ref number); run < 2000; run = Interlocked.Increment(ref number))
            {
                var reads = run % 2 == 0;
                var (trip, offer) = await OpenOfferAsync(driver);
                // Every second time the reading is on its way first.
                var early = reads && run % 4 == 0 ? driver.User.AskAsync(Current) : null;
                var watch = Stopwatch.StartNew();
                var accepting = driver.User.PostOnceAsync($"/driver/offers/{offer}/accept", Guid.NewGuid(), new { });
                var reading = early ?? (reads ? driver.User.AskAsync(Current) : null);
                var answer = await accepting;
                watch.Stop();
                Assert.Equal($$"""{"tripId":"{{trip}}"}""", answer.Text);
                if (reading is not null)
                {
                    Assert.Equal(HttpStatusCode.OK, (await reading).Status);
                }

                lock (times)
                {
                    times[reads].Add(watch.Elapsed.TotalMilliseconds);
                }

                Assert.Single(await _host.Trips.QueryAsync<int>(
                    $"UPDATE trips.trips SET state = 'Completed' WHERE id = '{trip}' AND driver_id = '{driver.Account}' RETURNING 1"));
            }
        }));

        foreach (var (reads, all) in times)
        {
            all.Sort();
            output.WriteLine($"{all.Count} acceptances {(reads ? "with" : "without")} a reading: median {all[all.Count / 2]:F1} ms, 99 of 100 below {all[all.Count * 99 / 100]:F1} ms, together {all.Sum() / 1000:F1} s");
        }

        Assert.Equal([1000, 1000], times.Values.Select(all => all.Count));
    }

    // A driver who fell silent

    /// <summary>F-06/AC-6.</summary>
    [Fact]
    public async Task A_driver_who_falls_silent_has_it_in_his_list_and_gets_his_push_at_once()
    {
        var signal = _host.Host.Services.GetRequiredService<NotificationSignal>();
        await PresenceAsync();
        await SilentAsync(60);
        Assert.Empty(await _host.RowsAsync(_driver.Account));
        Assert.False(await signal.WaitAsync(TimeSpan.Zero, Cancellation));
        await SilentAsync(1);

        // His push is due at once, so it calls the round and does not wait for its next look.
        Assert.True(await signal.WaitAsync(TimeSpan.Zero, Cancellation));
        await _host.RoundAsync();
        var (push, _) = Assert.Single(_host.Pushes.Got);
        Assert.Equal(
            ("ntf.driver_offline_driver", AccountKind.Driver, (Guid?)null, (Guid?)null, "messages", "ntf.driver_offline_driver"),
            (push.Kind, push.Reader, push.TripId, push.OfferId, push.Channel, push.Name));
        var list = await NoticeHost.ListAsync(_driver.User);
        Assert.Equal((1, 1), (list.GetProperty("items").GetArrayLength(), list.GetProperty("unreadCount").GetInt32()));
        Assert.Empty(await _host.MessagesAsync("NotificationCreated"));

        // He comes back, and falls silent again.
        await _host.Search.SendAsync(_driver);
        await PresenceAsync();
        await SilentAsync(61);
        await _host.RoundAsync();

        Assert.Equal(2, _host.Pushes.Got.Count);
        Assert.Equal("driver_offline_driver, driver_offline_driver", await _host.KindsAsync(_driver.Account));
    }

    /// <summary>A trip searches, and the driver has its offer.</summary>
    private async Task<Guid> OfferAsync(Guid? rider = null)
    {
        var trip = await _host.Search.SearchAsync(rider);
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();
        Assert.Equal([_driver.Account], await _host.Search.AskedAsync(trip));
        return trip;
    }

    /// <summary>A trip that searches with an open offer for a driver, made without a round.</summary>
    private async Task<(Guid Trip, Guid Offer)> OpenOfferAsync(Worker driver)
    {
        var trip = await _host.Search.RequestAsync();
        var search = Search.Begin((await _host.Search.FindAsync(trip))!, SearchRows.Terms, _host.Now);
        var offer = SearchRows.Offer(search, _host.Now, driver.Account, driver.Vehicle);
        await _host.Search.CallAsync<ISearchStore>(async rows =>
        {
            rows.Add(search);
            rows.Add(offer);
            await rows.SaveAsync(Cancellation);
        });
        return (trip, offer.Id);
    }

    private async Task PresenceAsync()
    {
        await _host.Search.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        await _host.DeliverAsync();
    }

    private async Task SilentAsync(double seconds)
    {
        _host.Clock.Advance(TimeSpan.FromSeconds(seconds));
        await PresenceAsync();
    }

    private async Task AssertEndedAsync(PushState state)
    {
        var row = Assert.Single(await _host.RowsAsync(_driver.Account), row => row.OfferId is not null);
        Assert.Equal((state, null, false), (row.PushState, row.DueAt, row.IsListed));
    }
}
