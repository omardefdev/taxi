using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Api.Realtime;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-17-s: nothing is lost between the opening of a connection and its groups, with the change of a real trip.</summary>
public sealed class ChannelJoinTests(DispatchServer server, TestStore store) : IClassFixture<DispatchServer>, IClassFixture<TestStore>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_change_while_a_connection_joins_is_in_the_state_that_its_client_reads_when_it_is_open()
    {
        var gate = new Gate();
        await using var host = await TripHost.StartAsync(server.Apps, builder =>
        {
            store.AddTo(builder);
            builder.UseSetting(ChannelOverStore.Setting, "true");
            builder.ConfigureServices(services => services.AddSingleton(gate).AddSingleton<HubLifetimeManager<RiderHub>, LateJoin>());
        });
        var rider = await host.RiderAsync();
        var driver = await host.AccountOfAsync(await host.DriverAsync());
        var trip = await host.SearchAsync(rider);
        await DeliveredAsync(host, trip);

        var opening = ChannelClient.OfAsync(rider);
        await gate.IsAsked.Task.WaitAsync(TimeSpan.FromSeconds(10), Cancellation);
        // The answer to the client is out already, and a driver takes the trip now.
        await host.AcceptAsync(trip, driver, await host.AddVehicleAsync());
        await DeliveredAsync(host, trip);
        await Task.Delay(TimeSpan.FromMilliseconds(300), Cancellation);
        Assert.False(opening.IsCompleted);

        gate.Opens.SetResult();
        await using var channel = await opening;

        Assert.Equal("Accepted", (await rider.AskAsync($"{TripHost.Address}/{trip}")).Json.GetProperty("state").GetString());
        // No message told it, and the next one comes.
        Assert.Empty(channel.Events);
        await host.MoveAsync(trip, TripState.Arrived, driver);
        // Its state, and since PLAN-19 the notification of it.
        await EventHost.WaitUntilAsync(() => channel.Events.Count == 2);
        Assert.Equal(["NotificationCreated", "TripStatusChanged"], channel.Events.Select(heard => heard.GetProperty("type").GetString()).Order());
        Assert.Equal("ChannelOpened", channel.All[0].GetProperty("type").GetString());
    }

    /// <summary>Every message of the trip was given to the channel, and then every notification that its events began.</summary>
    private static async Task DeliveredAsync(TripHost host, Guid trip)
    {
        await EventHost.WaitUntilAsync(async () =>
            await host.QueryAsync<bool>($"SELECT bool_and(handled_at IS NOT NULL) FROM trips.outbox_events WHERE ordering_key = '{trip}' OR ordering_key = 'trip {trip}'") is [true]);
        await EventHost.WaitUntilAsync(async () =>
            await host.QueryAsync<long>("SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL") is [0L]);
    }

    private sealed class Gate
    {
        public TaskCompletionSource IsAsked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Opens { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>The channel of a server whose store is slow with a group.</summary>
    private sealed class LateJoin(
        Gate gate,
        ILogger<RedisHubLifetimeManager<RiderHub>> logger,
        IOptions<RedisOptions> options,
        IHubProtocolResolver protocols,
        IOptions<HubOptions> all,
        IOptions<HubOptions<RiderHub>> own) : RedisHubLifetimeManager<RiderHub>(logger, options, protocols, all, own)
    {
        public override async Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            gate.IsAsked.TrySetResult();
            await gate.Opens.Task.WaitAsync(cancellationToken);
            await base.AddToGroupAsync(connectionId, groupName, cancellationToken);
        }
    }
}
