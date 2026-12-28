using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-i and AC-19-l: the second step of a notification (PLAN-19 section 3.4), with a push service that the test plays.</summary>
public sealed class NotificationPushTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Flag = "cfg.feature.push";

    private readonly CapturedLog _log = new();
    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Worker _driver = null!;
    private Guid _account;

    private PlayedPushes Pushes => _host.Pushes;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture, configure: _log.AddWithSettingsTo);
        _rider = await _host.RiderAsync();
        _account = await _host.AccountOfAsync(_rider);
        _driver = await _host.DriverAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // When a push goes

    [Fact]
    public async Task An_app_that_reads_its_list_in_time_gets_no_push()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(4);
        Assert.Single(await NoticeHost.TextsAsync(_rider));
        await _host.RoundAfterAsync(1);
        await _host.RoundAfterAsync(60);

        Assert.Empty(Pushes.Got);
        await AssertStateAsync(PushState.Received, tries: 0);
    }

    /// <summary>F-12/AC-2 and F-12/AC-4 at the server.</summary>
    [Theory]
    [InlineData("ar", "قبِل السائق رحلتك، ويصل خلال 4 دقائق.")]
    [InlineData("en", "Your driver accepted your trip and arrives in 4 minutes.")]
    public async Task What_nobody_reads_goes_out_once_in_the_language_of_the_account(string language, string text)
    {
        var rider = await _host.RiderAsync(language);
        // The phone asks in the other language now, and the account keeps its own.
        rider.Language = language == "ar" ? "en" : "ar";
        await NoticeHost.BringTokenAsync(rider, "phone-" + language);
        var trip = await _host.AcceptedTripAsync(rider, _driver);
        var (account, begun) = (await _host.AccountOfAsync(rider), _host.Now);

        await _host.RoundAfterAsync(4.9);
        Assert.Empty(Pushes.Got);
        await _host.RoundAfterAsync(0.1);
        await _host.RoundAfterAsync(60);

        var (push, address) = Assert.Single(Pushes.Got);
        var row = await _host.RowAsync(account);
        Assert.Equal("phone-" + language, address.Token);
        Assert.Equal(text, push.Text);
        Assert.Equal(
            (row.Id, "ntf.trip_accepted_rider", AccountKind.Rider, trip, (Guid?)null, begun.AddHours(1), "messages", $"trip-{trip}"),
            (push.NotificationId, push.Kind, push.Reader, push.TripId!.Value, push.OfferId, push.EndsAt, push.Channel, push.Name));
        Assert.Equal((PushState.Taken, null, 1), (row.PushState, row.DueAt, row.Tries));
        Assert.Single(await NoticeHost.TextsAsync(rider));
        // Reading it afterwards does not take back that a push service took it.
        Assert.Equal(PushState.Taken, (await _host.RowAsync(account)).PushState);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Each_phone_gets_a_push_and_none_does_when_one_of_them_has_read(bool oneReads)
    {
        var second = await _rider.OnAnotherDevice().EnterAsync();
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await NoticeHost.BringTokenAsync(second, "phone-b");
        await _host.AcceptedTripAsync(_rider, _driver);
        if (oneReads)
        {
            await NoticeHost.ListAsync(second);
        }

        await _host.RoundAfterAsync(5);

        Assert.Equal(oneReads ? [] : ["phone-a", "phone-b"], Pushes.Tokens.Order(StringComparer.Ordinal));
        await AssertStateAsync(oneReads ? PushState.Received : PushState.Taken, tries: oneReads ? 0 : 1);
    }

    [Fact]
    public async Task A_phone_without_a_session_or_without_a_push_token_gets_none()
    {
        var second = await _rider.OnAnotherDevice().EnterAsync();
        await NoticeHost.BringTokenAsync(second, "signed-out");
        await second.SignOutAsync();
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(5);

        Assert.Empty(Pushes.Got);
        await AssertStateAsync(PushState.Impossible, tries: 1);
        Assert.Single(await NoticeHost.TextsAsync(_rider));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Nothing_goes_out_while_the_flag_is_off(bool beforeTheEvent)
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        if (beforeTheEvent)
        {
            await _host.SetAsync(Flag, "off");
        }

        await _host.AcceptedTripAsync(_rider, _driver);
        await _host.SetAsync(Flag, "off");
        await _host.RoundAfterAsync(5);
        await _host.SetAsync(Flag, "on");
        await _host.RoundAfterAsync(5);

        Assert.Empty(Pushes.Got);
        await AssertStateAsync(PushState.Impossible, tries: 0);
        Assert.Single(await NoticeHost.TextsAsync(_rider));
    }

    [Fact]
    public async Task A_server_without_a_push_service_keeps_the_list()
    {
        Pushes.IsThere = false;
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(5);

        Assert.Empty(Pushes.Got);
        await AssertStateAsync(PushState.Impossible, tries: 0);
        Assert.Single(await NoticeHost.TextsAsync(_rider));
    }

    [Fact]
    public async Task The_start_of_a_ride_never_becomes_a_push()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.MoveAsync(trip, TripState.Completed, _driver);

        await _host.RoundAfterAsync(5);

        Assert.Equal(
            ["ntf.driver_arrived_rider", "ntf.trip_accepted_rider", "ntf.trip_completed_rider", "ntf.trip_ended_rider"],
            Pushes.Got.Select(got => got.Push.Kind).Order(StringComparer.Ordinal));
        var started = Assert.Single(await _host.RowsAsync(_account), row => row.Kind == "ntf.trip_started_rider");
        Assert.Equal((null, null, null), (started.PushState, started.DueAt, started.PushEndsAt));
        // A trip has one push on the phone at a time.
        Assert.Equal([$"trip-{trip}"], Pushes.Got.Select(got => got.Push.Name).Distinct());
    }

    /// <summary>The apps hear of it with its row, and not with the step of the trip.</summary>
    [Fact]
    public async Task The_wait_begins_when_the_apps_hear_of_it_also_when_its_event_comes_late()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);
        _host.PassSecond();
        await _host.Trips.MoveAsync(trip, TripState.Arrived, _driver.Account);
        _host.Clock.Advance(TimeSpan.FromSeconds(4));
        await _host.DeliverAsync();

        await _host.RoundAfterAsync(4.9);
        Assert.Single(Pushes.Got);
        await _host.RoundAfterAsync(0.1);
        Assert.Equal(2, Pushes.Got.Count);
    }

    [Fact]
    public async Task A_changed_delay_counts_for_the_next_notification()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.SetAsync("cfg.messaging.push_delay_s", "10");
        await _host.MoveAsync(trip, TripState.Arrived, _driver);

        Assert.Equal([5, 10], (await _host.RowsAsync(_account)).Select(row => (row.DueAt!.Value - row.CreatedAt).TotalSeconds));
        await _host.RoundAfterAsync(4);
        Assert.Equal("ntf.trip_accepted_rider", Assert.Single(Pushes.Got).Push.Kind);
        await _host.RoundAfterAsync(6);
        Assert.Equal(2, Pushes.Got.Count);
    }

    // What the service says

    [Fact]
    public async Task A_busy_service_is_asked_again_with_growing_pauses_until_the_end_of_the_push()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        Pushes.Answer = _ => new(PushResult.Busy);
        await _host.AcceptedTripAsync(_rider, _driver);
        var end = (await _host.RowAsync(_account)).PushEndsAt!.Value;
        await _host.RoundAfterAsync(5);

        var pauses = new List<double>();
        while ((await _host.RowAsync(_account)).DueAt is { } due)
        {
            var pause = (due - _host.Now).TotalSeconds;
            pauses.Add(pause);
            var asked = Pushes.Got.Count;
            await _host.RoundAfterAsync(pause - 0.5);
            Assert.Equal(asked, Pushes.Got.Count);
            await _host.RoundAfterAsync(0.5);
            Assert.Equal(asked + 1, Pushes.Got.Count);
            Assert.True(_host.Now < end);
        }

        double[] least = [10, 20, 40, 80, 160, 300];
        Assert.All(least.Zip(pauses), pair => Assert.InRange(pair.Second, pair.First, pair.First * 1.25));
        Assert.All(pauses.Skip(least.Length), pause => Assert.InRange(pause, 300, 375));
        // A next one would come after the end.
        Assert.True(_host.Now.AddSeconds(375) >= end);
        await AssertStateAsync(PushState.Failed, tries: pauses.Count + 1);
        await _host.RoundAfterAsync(3600);
        Assert.Equal(pauses.Count + 1, Pushes.Got.Count);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000", 10)]
    [InlineData("00000000-0000-0000-0000-000000000033", 10.5)]
    [InlineData("00000000-0000-0000-0000-0000000000ff", 12.5)]
    public void Two_notifications_of_one_moment_do_not_come_back_together(string id, double seconds) =>
        Assert.Equal(seconds, NotificationSteps.PauseAfter(new() { Id = Guid.Parse(id) }).TotalSeconds);

    [Fact]
    public async Task A_service_that_names_a_pause_gets_it()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        Pushes.Answer = _ => new(PushResult.Busy, TimeSpan.FromSeconds(90));
        await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);

        Assert.Equal(_host.Now.AddSeconds(90), (await _host.RowAsync(_account)).DueAt);
        Pushes.Answer = _ => new(PushResult.Busy, TimeSpan.FromHours(2));
        await _host.RoundAfterAsync(90);

        await AssertStateAsync(PushState.Failed, tries: 2);
    }

    [Fact]
    public async Task A_push_token_that_is_gone_is_forgotten_and_the_other_phone_gets_its_push()
    {
        var second = await _rider.OnAnotherDevice().EnterAsync();
        await NoticeHost.BringTokenAsync(_rider, "gone");
        await NoticeHost.BringTokenAsync(second, "phone-b");
        Pushes.Answer = token => new(token == "gone" ? PushResult.Gone : PushResult.Taken);
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);

        Assert.Equal(["gone", "phone-b"], Pushes.Tokens.Order(StringComparer.Ordinal));
        await AssertStateAsync(PushState.Taken, tries: 1);
        await _host.MoveAsync(trip, TripState.Arrived, _driver);
        await _host.RoundAfterAsync(5);
        Assert.Equal(["gone", "phone-b", "phone-b"], Pushes.Tokens.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task When_every_phone_is_gone_no_push_is_possible()
    {
        await NoticeHost.BringTokenAsync(_rider, "gone");
        Pushes.Answer = _ => new(PushResult.Gone);
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(5);

        await AssertStateAsync(PushState.Impossible, tries: 1);
        Assert.Equal([0L], await _host.Trips.QueryAsync<long>("SELECT count(*) FROM identity.push_tokens"));
    }

    [Fact]
    public async Task Only_the_phone_whose_service_was_busy_is_tried_again()
    {
        var second = await _rider.OnAnotherDevice().EnterAsync();
        await NoticeHost.BringTokenAsync(_rider, "busy");
        await NoticeHost.BringTokenAsync(second, "phone-b");
        Pushes.Answer = token => new(token == "busy" ? PushResult.Busy : PushResult.Taken);
        await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);
        var row = await _host.RowAsync(_account);
        Assert.Equal(PushState.Taken, row.PushState);
        Assert.NotNull(row.DueAt);

        Pushes.Answer = _ => new(PushResult.Taken);
        await _host.RoundAfterAsync(13);

        Assert.Equal(["busy", "busy", "phone-b"], Pushes.Tokens.Order(StringComparer.Ordinal));
        await AssertStateAsync(PushState.Taken, tries: 2);
    }

    [Fact]
    public async Task A_refused_push_is_not_tried_again()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        Pushes.Answer = _ => new(PushResult.Refused);
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(5);
        await _host.RoundAfterAsync(60);

        Assert.Single(Pushes.Got);
        await AssertStateAsync(PushState.Failed, tries: 1);
        // The push token is good, and the next push may pass.
        Assert.Equal([1L], await _host.Trips.QueryAsync<long>("SELECT count(*) FROM identity.push_tokens"));
    }

    // An app that is faster than the service

    [Fact]
    public async Task An_app_that_reads_between_two_tries_ends_them()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        Pushes.Answer = _ => new(PushResult.Busy);
        await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);

        await NoticeHost.ListAsync(_rider);
        await _host.RoundAfterAsync(60);

        Assert.Single(Pushes.Got);
        await AssertStateAsync(PushState.Received, tries: 1);
    }

    [Theory]
    [InlineData(true, nameof(PushState.Taken))]
    [InlineData(false, nameof(PushState.Received))]
    public async Task An_app_that_reads_while_the_service_is_asked_loses_nothing(bool isTaken, string state)
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        Pushes.Answer = _ => new(isTaken ? PushResult.Taken : PushResult.Busy);
        Pushes.Meanwhile = () => NoticeHost.ListAsync(_rider);
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(5);
        await _host.RoundAfterAsync(60);

        Assert.Single(Pushes.Got);
        await AssertStateAsync(Enum.Parse<PushState>(state), tries: 1);
        Assert.NotNull((await _host.RowAsync(_account)).ReceivedAt);
    }

    // What fails around it

    [Theory]
    [InlineData("contact")]
    [InlineData("tokens")]
    public async Task A_question_that_fails_is_asked_again_soon(string question)
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await _host.AcceptedTripAsync(_rider, _driver);
        _host.Faults.Throw(question);
        await _host.RoundAfterAsync(5);
        Assert.Equal(_host.Now + NotificationSteps.SoonAgain, (await _host.RowAsync(_account)).DueAt);

        _host.Faults.Before.Clear();
        await _host.RoundAfterAsync(2);

        Assert.Single(Pushes.Got);
        await AssertStateAsync(PushState.Taken, tries: 1);
    }

    [Fact]
    public async Task One_notification_that_cannot_go_on_holds_back_no_other_one()
    {
        var other = await _host.RiderAsync();
        await NoticeHost.BringTokenAsync(_rider, "breaks");
        await NoticeHost.BringTokenAsync(other, "works");
        await _host.AcceptedTripAsync(_rider, _driver);
        await _host.AcceptedTripAsync(other, await _host.DriverAsync());
        Pushes.Answer = token => token == "breaks"
            ? throw new InvalidOperationException("The secret of a played failure")
            : new(PushResult.Taken);

        await _host.RoundAfterAsync(5);
        await AssertStateAsync(PushState.Waiting, tries: 0, isDue: true);
        Assert.Contains("works", Pushes.Tokens);
        Assert.Contains(_log.Lines, line => line.Contains("could not go on (InvalidOperationException)", StringComparison.Ordinal));
        Assert.DoesNotContain(_log.Lines, line => line.Contains("The secret of a played failure", StringComparison.Ordinal));

        // It belongs to this server for a minute, and then it is due again.
        Pushes.Answer = _ => new(PushResult.Taken);
        await _host.RoundAfterAsync(59);
        await AssertStateAsync(PushState.Waiting, tries: 0, isDue: true);
        await _host.RoundAfterAsync(1);
        await AssertStateAsync(PushState.Taken, tries: 1);
    }

    [Fact]
    public async Task A_push_whose_hour_is_over_is_not_tried()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await _host.AcceptedTripAsync(_rider, _driver);

        await _host.RoundAfterAsync(3600);

        Assert.Empty(Pushes.Got);
        await AssertStateAsync(PushState.Failed, tries: 0);
    }

    private async Task AssertStateAsync(PushState state, int tries, bool isDue = false)
    {
        var row = await _host.RowAsync(_account);
        Assert.Equal((state, tries, isDue), (row.PushState, row.Tries, row.DueAt is not null));
    }
}
