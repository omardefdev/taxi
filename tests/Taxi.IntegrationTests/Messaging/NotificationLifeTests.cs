using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>The removal of old notifications (AC-19-g), and restarts, two servers and a silent channel (AC-19-r).</summary>
public sealed class NotificationLifeTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Guid _account;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture);
        _rider = await _host.RiderAsync();
        _account = await _host.AccountOfAsync(_rider);
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // The removal

    [Fact]
    public async Task A_notification_goes_after_the_days_of_the_setting_and_takes_its_unread_one_along()
    {
        // Two days lie between the two, and nobody has read one of them.
        var old = Assert.Single(await _host.FillAsync(_account, AccountKind.Rider, 1));
        var first = _host.Now;
        _host.Clock.Advance(TimeSpan.FromDays(2));
        var young = Assert.Single(await _host.FillAsync(_account, AccountKind.Rider, 1));

        await RemoveAtAsync(first.AddDays(90));
        await _rider.SignInAsync();
        Assert.Equal(($"{young} {old}", 2), await ListAsync());
        await RemoveAtAsync(first.AddDays(90).AddMilliseconds(1));
        Assert.Equal(($"{young}", 1), await ListAsync());

        // A shorter setting counts in the next round.
        await _host.FillAsync(_account, AccountKind.Rider, 1);
        await _host.SetAsync("cfg.messaging.inbox_days", "7");
        await RemoveAtAsync(_host.Now);
        Assert.Equal(1, (await ListAsync()).Unread);
        Assert.Single(await _host.RowsAsync(_account));
    }

    [Fact]
    public async Task The_row_of_an_offer_goes_after_a_day()
    {
        var driver = await _host.DriverAsync();
        await _host.Search.SearchAsync(_account);
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();
        var row = await _host.RowAsync(driver.Account);

        await RemoveAtAsync(row.CreatedAt.AddDays(1));
        Assert.Single(await _host.RowsAsync(driver.Account));
        await RemoveAtAsync(row.CreatedAt.AddDays(1).AddMilliseconds(1));
        Assert.Empty(await _host.RowsAsync(driver.Account));
    }

    // Restarts

    [Fact]
    public async Task A_new_server_hands_over_what_was_due_in_between_and_drops_what_had_its_end()
    {
        await _host.AcceptedTripAsync(_rider, await _host.DriverAsync());
        var accepted = await _host.RowAsync(_account);
        _host.Clock.Advance(TimeSpan.FromMinutes(59.5));
        var other = await _host.RiderAsync();
        await NoticeHost.BringTokenAsync(other, "phone-b");
        await _host.AcceptedTripAsync(other, await _host.DriverAsync());
        // The first one had an hour, and nobody ran a round in it.
        _host.Clock.Advance(accepted.PushEndsAt!.Value - _host.Now);

        await using var restarted = _host.Search.StartAnother();
        await _host.RoundAsync(restarted);

        Assert.Equal(["phone-b"], _host.Pushes.Tokens);
        Assert.Equal(PushState.Failed, (await _host.RowAsync(_account)).PushState);
        await _rider.SignInAsync();
        Assert.Single(await NoticeHost.TextsAsync(_rider));
    }

    /// <summary>The first server gets the answer of the push service, and stops before it can note it.</summary>
    [Fact]
    public async Task A_server_that_stops_before_its_note_costs_one_more_push_with_the_same_name()
    {
        await _host.AcceptedTripAsync(_rider, await _host.DriverAsync());
        using var stop = new CancellationTokenSource();
        _host.Pushes.Meanwhile = stop.CancelAsync;
        _host.Clock.Advance(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _host.Search.CallAsync<NotificationRound>(round => round.RunAsync(stop.Token)));
        _host.Pushes.Meanwhile = null;

        await using var next = _host.Search.StartAnother();
        _host.Clock.Advance(NotificationRound.Lease - TimeSpan.FromSeconds(1));
        await _host.RoundAsync(next);
        Assert.Single(_host.Pushes.Got);
        for (var round = 0; round < 5; round++)
        {
            _host.Clock.Advance(TimeSpan.FromMinutes(1));
            await _host.RoundAsync(next);
        }

        Assert.Equal(2, _host.Pushes.Got.Count);
        Assert.Single(_host.Pushes.Got.Select(got => (got.Push.Name, got.Push.NotificationId)).Distinct());
        Assert.Equal(PushState.Taken, (await _host.RowAsync(_account)).PushState);
    }

    [Fact]
    public async Task Two_servers_at_one_moment_hand_each_push_over_once()
    {
        const int Rounds = 100;
        const int Each = 3;
        await using var other = _host.Search.StartAnother();
        for (var round = 0; round < Rounds; round++)
        {
            await _host.InTablesAsync(context =>
            {
                context.Notifications.AddRange(Enumerable.Range(0, Each).Select(_ => new Notification
                {
                    Id = Guid.CreateVersion7(_host.Now),
                    AccountKind = AccountKind.Rider,
                    AccountId = _account,
                    Kind = NotificationKinds.DriverArrived.Key,
                    EventId = Guid.NewGuid(),
                    IsListed = true,
                    TextArabic = "خبر",
                    TextEnglish = "news",
                    OccurredAt = _host.Now,
                    CreatedAt = _host.Now,
                    PushEndsAt = _host.Now.AddHours(1),
                }.WaitForPush(_host.Now)));
                return context.SaveChangesAsync(Cancellation);
            });

            await Task.WhenAll(_host.RoundAsync(), _host.RoundAsync(other));

            Assert.Equal((round + 1) * Each, _host.Pushes.Got.Count);
        }

        Assert.Equal(Rounds * Each, _host.Pushes.Got.Select(got => got.Push.NotificationId).Distinct().Count());
        Assert.All(await _host.RowsAsync(_account), row => Assert.Equal((PushState.Taken, 1), (row.PushState, row.Tries)));
    }

    // The channel

    [Fact]
    public async Task A_channel_that_carries_nothing_keeps_its_message_and_the_push_goes()
    {
        await using var silent = await NoticeHost.StartAsync(fixture, configure: builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IChannelCarrier>();
            services.AddSingleton<IChannelCarrier, LostCarrier>();
        }));
        var rider = await silent.RiderAsync();
        await NoticeHost.BringTokenAsync(rider, "phone-c");
        await silent.AcceptedTripAsync(rider, await silent.DriverAsync());

        await silent.RoundAfterAsync(5);

        Assert.Equal(["phone-c"], silent.Pushes.Tokens);
        Assert.Single(await silent.MessagesAsync("NotificationCreated"));
        Assert.NotEqual([0L], await silent.Trips.QueryAsync<long>(
            "SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL AND body ->> 'type' = 'NotificationCreated'"));
    }

    private async Task RemoveAtAsync(DateTimeOffset moment)
    {
        _host.Clock.Advance(moment - _host.Now);
        await _host.Search.CallAsync<NotificationRemoval>(removal => removal.RunAsync(Cancellation));
    }

    /// <summary>What the rider sees: the notifications, the newest first, and how many are unread.</summary>
    private async Task<(string Ids, int Unread)> ListAsync()
    {
        var list = await NoticeHost.ListAsync(_rider);
        return (string.Join(' ', list.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())), list.GetProperty("unreadCount").GetInt32());
    }

    /// <summary>The channel between the servers is away.</summary>
    private sealed class LostCarrier : IChannelCarrier
    {
        public event Action? Lost
        {
            add { }
            remove { }
        }

        public int? Turn => null;

        public Task<bool> CarryAsync(Func<Task> send) => Task.FromResult(false);
    }
}
