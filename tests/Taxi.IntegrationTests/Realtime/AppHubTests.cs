using System.Reflection;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Api.Realtime;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Realtime;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>RiderHub and DriverHub: who may connect, and how long a connection lives (AC-08-c, AC-08-d).</summary>
public sealed class AppHubTests(RealtimeServer server) : IClassFixture<RealtimeServer>
{
    private const string Ended = "401 identity.session_expired";

    // More than the server may need after the end of a session (PLAN-08 section 3.3).
    private static readonly TimeSpan HalfAMinute = TimeSpan.FromSeconds(30);

    private IdentityServer Apps => server.Apps;

    // Who may connect

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task The_right_caller_connects_and_receives(string app)
    {
        var user = await UserAsync(app);

        await using var channel = await ChannelClient.OfAsync(user);

        await AssertAliveAsync(user, channel);
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task Without_a_session_nobody_connects(string app)
    {
        var user = await UserAsync(app);
        var path = PathOf(app);
        Assert.Equal(Ended, await RefusalAsync(path, null));
        Assert.Equal(Ended, await RefusalAsync(path, "nonsense"));
        Assert.Equal(Ended, await RefusalAsync(path, user.RefreshToken));
        // The token has one place, and the address is not it.
        Assert.Equal(Ended, await RefusalAsync($"{path}?access_token={user.AccessToken}", null));

        await user.SignOutAsync();

        Assert.Equal(Ended, await RefusalAsync(path, user.AccessToken));
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task An_access_token_opens_a_connection_only_until_it_ends(string app)
    {
        var user = await UserAsync(app);

        Apps.Clock.Advance(TimeSpan.FromMinutes(16));

        Assert.Equal(Ended, await RefusalAsync(PathOf(app), user.AccessToken));
        await user.RefreshAsync();
        await using var channel = await ChannelClient.OfAsync(user);
        await AssertAliveAsync(user, channel);
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task A_blocked_account_does_not_connect(string app)
    {
        var user = await UserAsync(app);

        await Apps.BlockAsync(user);

        Assert.Equal("403 identity.account_blocked", await RefusalAsync(PathOf(app), user.AccessToken));
    }

    [Fact]
    public async Task A_rider_who_is_still_registering_does_not_connect()
    {
        var rider = Apps.Rider();
        await rider.SignInAsync();

        Assert.Equal("403 identity.consent_required", await RefusalAsync(RealtimeRoutes.Rider, rider.AccessToken));
    }

    [Fact]
    public async Task The_hub_of_the_other_app_does_not_exist()
    {
        var (rider, driver) = (await UserAsync("rider"), await UserAsync("driver"));

        Assert.Equal("404 common.not_found", await RefusalAsync(RealtimeRoutes.Driver, rider.AccessToken));
        Assert.Equal("404 common.not_found", await RefusalAsync(RealtimeRoutes.Rider, driver.AccessToken));
    }

    // What a hub accepts

    [Fact]
    public async Task A_hub_is_one_address_and_only_a_WebSocket_opens_it()
    {
        var rider = await UserAsync("rider");
        using var client = Apps.Host.CreateClient();
        (string, string) token = ("Authorization", "Bearer " + rider.AccessToken);

        Assert.Equal("404 common.not_found", AppUser.Short(await client.SendAsync(HttpMethod.Post, "/hubs/rider/negotiate", null, token)));
        Assert.Equal("405 common.method_not_allowed", AppUser.Short(await client.SendAsync(HttpMethod.Post, "/hubs/rider", null, token)));
        Assert.Equal("404 common.not_found", AppUser.Short(await client.AskAsync("/hubs/other", token)));
        // The other ways of SignalR: a stream of events, and an answer that waits.
        Assert.InRange((int)(await client.AskAsync("/hubs/rider", token, ("Accept", "text/event-stream"))).Status, 400, 404);
        Assert.InRange((int)(await client.AskAsync("/hubs/rider", token)).Status, 400, 404);
    }

    [Fact]
    public async Task No_hub_has_a_method_that_a_client_calls()
    {
        var hubs = typeof(ChannelHub).Assembly.GetTypes().Where(type => type.IsAssignableTo(typeof(Hub)) && !type.IsAbstract).ToList();
        Assert.Equal(["AdminHub", "DriverHub", "RiderHub"], hubs.Select(hub => hub.Name).Order(StringComparer.Ordinal));
        Assert.All(
            hubs.SelectMany(hub => hub.GetMethods(BindingFlags.Instance | BindingFlags.Public)),
            method => Assert.Contains(method.GetBaseDefinition().DeclaringType, new[] { typeof(Hub), typeof(object) }));

        var rider = await UserAsync("rider");
        await using var channel = await ChannelClient.OfAsync(rider);
        await Assert.ThrowsAsync<HubException>(() => channel.Connection.InvokeAsync(nameof(Hub.OnConnectedAsync), TestContext.Current.CancellationToken));
        await AssertAliveAsync(rider, channel);
    }

    [Fact]
    public async Task A_client_that_sends_more_than_a_sign_of_life_loses_its_connection()
    {
        await using var channel = await ChannelClient.OfAsync(await UserAsync("rider"));

        await channel.Connection.SendAsync("Anything", new string('a', RealtimeTimes.LargestClientMessage), TestContext.Current.CancellationToken);

        await channel.WaitForCloseAsync();
    }

    [Fact]
    public void Both_sides_notice_a_dead_connection_without_a_message()
    {
        var options = Apps.Host.Services.GetRequiredService<IOptions<HubOptions>>().Value;

        // Two signs of life can be lost before a side gives up, and both sides give up within half a minute.
        Assert.True(options.KeepAliveInterval * 3 <= options.ClientTimeoutInterval);
        Assert.True(options.ClientTimeoutInterval <= HalfAMinute);
    }

    // The life of a connection

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task A_connection_outlives_its_access_token(string app)
    {
        var user = await UserAsync(app);
        await using var channel = await ChannelClient.OfAsync(user);

        Apps.Clock.Advance(TimeSpan.FromDays(2));

        Assert.Equal(Ended, await user.TryAsync($"/{app}/caller"));
        await AssertAliveAsync(user, channel);
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task A_sign_out_closes_every_connection_of_its_session_at_once(string app)
    {
        var user = await UserAsync(app);
        var other = await UserAsync(app);
        await using var first = await ChannelClient.OfAsync(user);
        await using var second = await ChannelClient.OfAsync(user);
        await using var ofOther = await ChannelClient.OfAsync(other);

        await user.SignOutAsync();

        // Without a move of the clock: this server learned of the end.
        await first.WaitForCloseAsync();
        await second.WaitForCloseAsync();
        await AssertAliveAsync(other, ofOther);
    }

    /// <summary>F-12 BR-8.</summary>
    [Fact]
    public async Task The_deletion_of_an_account_closes_every_connection_of_every_session()
    {
        var user = await UserAsync("rider");
        var other = await UserAsync("rider");
        var tablet = await user.OnAnotherDevice().EnterAsync();
        await using var first = await ChannelClient.OfAsync(user);
        await using var second = await ChannelClient.OfAsync(tablet);
        await using var ofOther = await ChannelClient.OfAsync(other);

        await user.DeleteAccountAsync();

        await first.WaitForCloseAsync();
        await second.WaitForCloseAsync();
        Assert.Equal(Ended, await RefusalAsync(PathOf("rider"), tablet.AccessToken));
        await AssertAliveAsync(other, ofOther);
    }

    [Fact]
    public async Task The_sign_in_of_a_driver_on_another_phone_closes_the_connection_of_the_first()
    {
        var driver = await UserAsync("driver");
        await using var first = await ChannelClient.OfAsync(driver);

        var secondPhone = driver.OnAnotherDevice();
        await secondPhone.SignInAsync();

        await first.WaitForCloseAsync();
        await using var second = await ChannelClient.OfAsync(secondPhone);
        await AssertAliveAsync(secondPhone, second);
    }

    [Fact]
    public async Task A_rider_with_two_phones_receives_on_both()
    {
        var rider = await UserAsync("rider");
        var tablet = rider.OnAnotherDevice();
        await tablet.SignInAsync();
        await using var first = await ChannelClient.OfAsync(rider);
        await using var second = await ChannelClient.OfAsync(tablet);

        await RealtimeServer.SendNowAsync(Apps.Host, await ReceiverOfAsync(rider), new ProbeNews("both"));

        await first.WaitForAsync("both");
        await second.WaitForAsync("both");
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task A_block_closes_the_connection(string app)
    {
        var user = await UserAsync(app);
        await using var channel = await ChannelClient.OfAsync(user);

        await Apps.BlockAsync(user);

        await channel.WaitForCloseAsync();
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task An_end_that_another_server_saw_closes_the_connection_within_half_a_minute(string app)
    {
        var user = await UserAsync(app);
        var other = await UserAsync(app);
        await using var channel = await ChannelClient.OfAsync(user);
        await using var ofOther = await ChannelClient.OfAsync(other);

        // Only the row says it. No event comes to this server.
        Assert.Single(await Apps.QueryAsync<Guid>(
            $"UPDATE identity.sessions SET ended_at = now(), end_reason = 'SignedOut' WHERE account_id = '{await Apps.AccountOfAsync(user)}' RETURNING id"));
        await AssertAliveAsync(user, channel);

        Apps.Clock.Advance(HalfAMinute);

        await channel.WaitForCloseAsync();
        await AssertAliveAsync(other, ofOther);
    }

    [Fact]
    public async Task A_session_that_nobody_renews_takes_its_connection_with_it()
    {
        var rider = await UserAsync("rider");
        await using var channel = await ChannelClient.OfAsync(rider);

        Apps.Clock.Advance(TimeSpan.FromDays(29));
        await AssertAliveAsync(rider, channel);

        Apps.Clock.Advance(TimeSpan.FromDays(1) + HalfAMinute);
        await channel.WaitForCloseAsync();
    }

    [Fact]
    public async Task One_connection_more_than_the_limit_closes_the_oldest()
    {
        var rider = await UserAsync("rider");
        var other = await UserAsync("rider");
        await using var ofOther = await ChannelClient.OfAsync(other);
        await using var oldest = await ChannelClient.OfAsync(rider);
        var rest = new List<ChannelClient>();
        for (var number = 1; number < RealtimeTimes.ConnectionsOfApp; number++)
        {
            rest.Add(await ChannelClient.OfAsync(rider));
        }

        await AssertAliveAsync(rider, oldest);

        rest.Add(await ChannelClient.OfAsync(rider));

        await oldest.WaitForCloseAsync();
        foreach (var channel in rest)
        {
            await AssertAliveAsync(rider, channel);
            await channel.DisposeAsync();
        }

        await AssertAliveAsync(other, ofOther);
    }

    [Fact]
    public async Task A_connection_that_closed_does_not_count()
    {
        var rider = await UserAsync("rider");
        await using var oldest = await ChannelClient.OfAsync(rider);
        for (var number = 0; number < RealtimeTimes.ConnectionsOfApp * 2; number++)
        {
            await using var passing = await ChannelClient.OfAsync(rider);
            await AssertAliveAsync(rider, passing);
            await passing.Connection.StopAsync(TestContext.Current.CancellationToken);
            await Events.EventHost.WaitUntilAsync(() => CountOf(rider) == 1);
        }

        await AssertAliveAsync(rider, oldest);
    }

    private static string PathOf(string app) => app == "rider" ? RealtimeRoutes.Rider : RealtimeRoutes.Driver;

    private async Task<AppUser> UserAsync(string app) =>
        await (app == "rider" ? Apps.Rider() : await Apps.DriverAsync()).EnterAsync();

    private int CountOf(AppUser user)
    {
        var session = Guid.Parse(System.Text.Json.JsonDocument.Parse(
            System.Buffers.Text.Base64Url.DecodeFromChars(user.AccessToken.Split('.')[1])).RootElement.GetProperty("sid").GetString()!);
        return Apps.Host.Services.GetRequiredService<OpenConnections>().Of(RealtimeHubs.BothApps).TryGetValue(session, out var open) ? open.Count : 0;
    }

    private async Task<RealtimeReceiver> ReceiverOfAsync(AppUser user)
    {
        var account = await Apps.AccountOfAsync(user);
        return user.IsRider ? RealtimeReceiver.Rider(account) : RealtimeReceiver.Driver(account);
    }

    /// <summary>A connection is alive when a message comes through it.</summary>
    private async Task AssertAliveAsync(AppUser user, ChannelClient channel)
    {
        var note = Guid.NewGuid().ToString();
        await RealtimeServer.SendNowAsync(Apps.Host, await ReceiverOfAsync(user), new ProbeNews(note));
        await channel.WaitForAsync(note);
        Assert.True(channel.IsOpen);
    }

    /// <summary>The answer to a caller who may not connect: the same with a WebSocket and without one.</summary>
    private async Task<string> RefusalAsync(string path, string? token)
    {
        using var client = Apps.Host.CreateClient();
        var answer = await client.AskAsync(path, token is null ? [] : [("Authorization", "Bearer " + token)]);
        Assert.Equal("application/problem+json", answer.MediaType?.MediaType);

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var channel = await ChannelClient.ConnectAsync(Apps.Host, path, request =>
            {
                if (token is not null)
                {
                    request.Headers.Authorization = "Bearer " + token;
                }
            });
        });
        Assert.EndsWith($"status code: {(int)answer.Status}", refusal.Message, StringComparison.Ordinal);
        return AppUser.Short(answer);
    }
}
