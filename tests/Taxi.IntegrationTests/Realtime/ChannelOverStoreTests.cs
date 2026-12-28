using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared.Realtime;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>AC-17-s: the channel over the fast store, with two servers and one store.</summary>
public sealed class ChannelOverStoreTests(ChannelServers servers, TestStore store)
    : IClassFixture<ChannelServers>, IClassFixture<TestStore>
{
    public static readonly TheoryData<string> Hubs = ChannelServers.Hubs;

    [Theory]
    [MemberData(nameof(Hubs))]
    public async Task What_one_server_delivers_reaches_the_connections_of_both(string hub)
    {
        await using var sends = servers.Start(hub, store.Container, store.Prefix, delivers: true);
        await using var other = servers.Start(hub, store.Container, store.Prefix);
        var (user, stranger) = (await servers.UserOfAsync(hub), await servers.UserOfAsync(hub));
        await using var here = await user.ConnectAsync(sends);
        await using var there = await user.ConnectAsync(other);
        await using var ofStranger = await stranger.ConnectAsync(other);

        // One that is stored with a change, and one that is sent at once.
        await ChannelServers.StoreAsync(other, user.Receiver, "stored");
        await there.WaitForAsync("stored");
        await here.WaitForAsync("stored");
        await RealtimeServer.SendNowAsync(sends, user.Receiver, new ProbeNews("at once"));
        await there.WaitForAsync("at once");
        await here.WaitForAsync("at once");

        Assert.Equal(["stored", "at once"], here.Notes);
        Assert.Equal(["stored", "at once"], there.Notes);
        Assert.Equal(
            here.Events.Select(message => message.GetProperty("eventId").GetGuid()),
            there.Events.Select(message => message.GetProperty("eventId").GetGuid()));
        if (hub != RealtimeRoutes.Admin)
        {
            Assert.Empty(ofStranger.Events);
        }

        // The first event is one for each connection, and says nothing but its name.
        var opened = here.All[0];
        Assert.Equal(("ChannelOpened", 1, "{}", 0L), (
            opened.GetProperty("type").GetString(), opened.GetProperty("version").GetInt32(),
            opened.GetProperty("data").GetRawText(), opened.GetProperty("sequence").GetInt64()));
        Assert.Equal((3, 3), (here.All.Count, there.All.Count));
        Assert.NotEqual(opened.GetProperty("eventId").GetGuid(), there.All[0].GetProperty("eventId").GetGuid());
    }

    [Fact]
    public async Task Whoever_comes_while_the_channel_opens_waits_until_it_is_open()
    {
        var opens = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var host = servers.Apps.Start(builder =>
        {
            store.Container.AddTo(builder, store.Prefix);
            builder.UseSetting(ChannelOverStore.Setting, "true");
            builder.ConfigureServices(services => services.PostConfigure<RedisOptions>(options =>
            {
                var open = options.ConnectionFactory!;
                options.ConnectionFactory = async log => SlowConnection.Of(await open(log), opens);
            }));
        });
        await StoreSettings.UntilItIsThereAsync(host);
        var user = await servers.UserOfAsync(RealtimeRoutes.Rider);

        var first = SendAsync();
        await opens.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        var others = Enumerable.Range(0, 5).Select(_ => SendAsync());

        Assert.All(await Task.WhenAll([first, .. others]), Assert.Null);

        Task<Exception?> SendAsync() => Task.Run(async () => await Record.ExceptionAsync(
            () => RealtimeServer.SendNowAsync(host, user.Receiver, new ProbeNews("early"))));
    }

    [Fact]
    public async Task Two_environments_with_one_store_do_not_hear_each_other()
    {
        await using var one = servers.Start(RealtimeRoutes.Rider, store.Container, store.Prefix);
        await using var other = servers.Start(RealtimeRoutes.Rider, store.Container, store.Prefix + "-other");
        var user = await servers.UserOfAsync(RealtimeRoutes.Rider);
        await using var here = await user.ConnectAsync(one);
        await using var there = await user.ConnectAsync(other);

        await RealtimeServer.SendNowAsync(one, user.Receiver, new ProbeNews("of one"));
        await RealtimeServer.SendNowAsync(other, user.Receiver, new ProbeNews("of the other"));
        await here.WaitForAsync("of one");
        await there.WaitForAsync("of the other");

        Assert.Equal(["of one"], here.Notes);
        Assert.Equal(["of the other"], there.Notes);
    }

    [Theory]
    [InlineData(RealtimeRoutes.Rider)]
    [InlineData(RealtimeRoutes.Driver)]
    public async Task A_session_that_ends_on_one_server_closes_its_connection_on_the_other(string hub)
    {
        await using var ends = servers.Start(hub, store.Container, store.Prefix, delivers: true);
        await using var holds = servers.Start(hub, store.Container, store.Prefix);
        var person = await (hub == RealtimeRoutes.Rider ? servers.Apps.Rider() : await servers.Apps.DriverAsync()).EnterAsync();
        await using var channel = await ChannelClient.OfAsync(person, host: holds);
        var other = await servers.UserOfAsync(hub);
        await using var ofOther = await other.ConnectAsync(holds);

        person.Host = ends;
        await person.SignOutAsync();
        // The time of D-136.
        servers.Apps.Clock.Advance(TimeSpan.FromSeconds(30));

        await channel.WaitForCloseAsync();
        await RealtimeServer.SendNowAsync(ends, other.Receiver, new ProbeNews("still open"));
        await ofOther.WaitForAsync("still open");
    }

    [Theory]
    [InlineData(RealtimeRoutes.Rider, "stops")]
    [InlineData(RealtimeRoutes.Driver, "hangs")]
    [InlineData(RealtimeRoutes.Admin, "stops")]
    public async Task While_the_store_is_away_no_connection_is_open_and_no_stored_message_is_lost(string hub, string how)
    {
        var waits = $"waits-{Guid.NewGuid()}";
        await using var own = await StoreContainer.StartAsync();
        var (log, ofOther) = (new CapturedLog(), new CapturedLog());
        await using var one = servers.Start(hub, own, "away", delivers: true, log, TimeSpan.FromSeconds(2));
        await using var other = servers.Start(hub, own, "away", log: ofOther, patience: TimeSpan.FromSeconds(2));
        var user = await servers.UserOfAsync(hub);
        await using var here = await user.ConnectAsync(one);
        await using var there = await user.ConnectAsync(other);
        await RealtimeServer.SendNowAsync(one, user.Receiver, new ProbeNews("before"));
        await there.WaitForAsync("before");

        await (how == "stops" ? own.StopAsync() : own.HangAsync());

        await here.WaitForCloseAsync();
        await there.WaitForCloseAsync();
        foreach (var host in (TaxiHost[])[one, other])
        {
            Assert.Equal(503, await user.AskAsync(host));
            Assert.EndsWith("status code: 503", (await Assert.ThrowsAsync<InvalidOperationException>(() => user.ConnectAsync(host))).Message, StringComparison.Ordinal);
        }

        // One that is sent at once is lost, and is no failure of the sender. A stored one waits.
        await RealtimeServer.SendNowAsync(one, user.Receiver, new ProbeNews("lost"));
        await ChannelServers.StoreAsync(one, user.Receiver, waits);
        await EventHost.WaitUntilAsync(async () => await StoredAsync(hub, waits, "attempts = 0 AND handled_at IS NULL AND next_attempt_at > occurred_at") == 1);

        await (how == "stops" ? own.StartAgainAsync() : own.GoOnAsync());
        await StoreSettings.UntilItIsThereAsync(one);
        await StoreSettings.UntilItIsThereAsync(other);

        // The same servers take connections again.
        await using var again = await user.ConnectAsync(one);
        await using var further = await user.ConnectAsync(other);
        user.Clock.Advance(TimeSpan.FromSeconds(5));
        await again.WaitForAsync(waits);
        await further.WaitForAsync(waits);
        Assert.Equal([waits], again.Notes);
        Assert.Equal([waits], further.Notes);
        // A client can have the message before its sender has written that it went out.
        await EventHost.WaitUntilAsync(async () => await StoredAsync(hub, waits, "handled_at IS NOT NULL") == 1);
        Assert.Equal(1, await StoredAsync(hub, waits, "attempts = 0"));
        foreach (var written in (CapturedLog[])[log, ofOther])
        {
            Assert.Equal(["Warning The fast store is away", "Information The fast store is back"], Said(written));
        }
    }

    [Theory]
    [InlineData("stops")]
    [InlineData("hangs")]
    public async Task A_server_ends_well_while_its_store_is_away(string how)
    {
        await using var own = await StoreContainer.StartAsync();
        var log = new CapturedLog();
        var host = servers.Start(RealtimeRoutes.Rider, own, "ends", log: log, patience: TimeSpan.FromSeconds(2));
        var user = await servers.UserOfAsync(RealtimeRoutes.Rider);
        await using (var channel = await user.ConnectAsync(host))
        {
            await (how == "stops" ? own.StopAsync() : own.HangAsync());
            await channel.WaitForCloseAsync();
        }

        // It waits for no answer. The grace of a container ends after thirty seconds.
        await host.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);

        Assert.Equal(["Warning The fast store is away"], Said(log));
    }

    [Fact]
    public async Task A_server_without_a_store_cannot_be_told_to_use_one()
    {
        await using var host = servers.Apps.Start(builder => builder.UseSetting(ChannelOverStore.Setting, "true"));

        Assert.StartsWith(
            "Realtime:OverStore needs ConnectionStrings:Store.",
            Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<IRealtimeSender>()).Message, StringComparison.Ordinal);
    }

    /// <summary>Everything that a person has to look at, and what the base says of the store.</summary>
    private static IEnumerable<string> Said(CapturedLog log) =>
        from entry in log.Entries
        let level = entry.GetProperty("level").GetString()
        let message = entry.GetProperty("message").GetString()!
        where level is "Warning" or "Error" or "Critical" || message.StartsWith("The fast store", StringComparison.Ordinal)
        // The error comes first, because the text of a failed test is cut off.
        let error = entry.TryGetProperty("exception", out var thrown) ? thrown.GetString()!.Split('\n')[0] + " " : ""
        select $"{level} {error}{message.Split(" (")[0]}";

    private async Task<long> StoredAsync(string hub, string note, string condition)
    {
        var sql = $"SELECT count(*) FROM messaging.outbox_events WHERE body::text LIKE '%{note}%' AND {condition}";
        return Assert.Single(await (hub == RealtimeRoutes.Admin ? servers.Staff.QueryAsync<long>(sql) : servers.Apps.QueryAsync<long>(sql)));
    }

    /// <summary>The connection of a server that needs half a second for its part with the messages, and says when that begins.</summary>
    public class SlowConnection : DispatchProxy
    {
        private IConnectionMultiplexer _real = null!;
        private TaskCompletionSource _begins = null!;

        internal static IConnectionMultiplexer Of(IConnectionMultiplexer real, TaskCompletionSource begins)
        {
            var slow = Create<IConnectionMultiplexer, SlowConnection>();
            (((SlowConnection)slow)._real, ((SlowConnection)slow)._begins) = (real, begins);
            return slow;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == nameof(IConnectionMultiplexer.GetSubscriber))
            {
                _begins.TrySetResult();
                Thread.Sleep(500);
            }

            return targetMethod.Invoke(_real, args);
        }
    }
}
