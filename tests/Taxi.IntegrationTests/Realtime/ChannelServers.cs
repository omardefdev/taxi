using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Persistence.Events;
using Taxi.Shared.Panel;
using Taxi.Shared.Realtime;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>
/// The accounts of the tests with several servers. No server of this fixture handles an event, so the test
/// decides which of its own servers delivers a message.
/// </summary>
public sealed class ChannelServers(PostgresServer postgres) : IAsyncLifetime
{
    /// <summary>One address of a hub for each of the three.</summary>
    public static readonly TheoryData<string> Hubs = [RealtimeRoutes.Rider, RealtimeRoutes.Driver, RealtimeRoutes.Admin];

    internal IdentityServer Apps { get; } = new(postgres) { Always = AddWhatAllHave, Clock = { MovesPeriods = true } };

    internal StaffServer Staff { get; } = new(postgres, AddWhatAllHave) { Clock = { MovesPeriods = true } };

    public async ValueTask InitializeAsync() =>
        await Task.WhenAll(Apps.InitializeAsync().AsTask(), Staff.InitializeAsync().AsTask());

    public async ValueTask DisposeAsync()
    {
        await Apps.DisposeAsync();
        await Staff.DisposeAsync();
    }

    /// <summary>A server whose channel goes over a store.</summary>
    /// <param name="path">The hub that the test uses. The panel has accounts of its own.</param>
    /// <param name="store">The store.</param>
    /// <param name="prefix">The environment of the server.</param>
    /// <param name="delivers">Whether it handles the events.</param>
    /// <param name="log">What it writes into its log, or null.</param>
    /// <param name="patience">How long it waits for the store, or null for the time of the tests.</param>
    internal TaxiHost Start(
        string path, StoreContainer store, string prefix, bool delivers = false, CapturedLog? log = null, TimeSpan? patience = null)
    {
        return path == RealtimeRoutes.Admin ? Staff.Start(Configure) : Apps.Start(Configure);

        void Configure(IWebHostBuilder builder)
        {
            store.AddTo(builder, prefix, patience);
            builder.UseSetting(ChannelOverStore.Setting, "true");
            log?.AddWithSettingsTo(builder);
            if (delivers)
            {
                builder.ConfigureServices(services => services.Configure<EventOptions>(events => events.Workers = 2));
            }
        }
    }

    /// <summary>Somebody who may connect to a hub.</summary>
    internal async Task<ChannelUser> UserOfAsync(string path)
    {
        if (path == RealtimeRoutes.Admin)
        {
            var session = (await Staff.SignInAsync(await Staff.JoinAsync("Auditor")))!.Value;
            return new(
                RealtimeReceiver.StaffWith(Permissions.Support.AuditView),
                Staff.Clock,
                host => ChannelClient.OfAsync(host, Browser.Of(host, session)),
                async host => (int)(await Browser.Of(host, session).GetAsync(PanelRoutes.Hub)).Status);
        }

        var user = await (path == RealtimeRoutes.Rider ? Apps.Rider() : await Apps.DriverAsync()).EnterAsync();
        var account = await Apps.AccountOfAsync(user);
        return new(
            path == RealtimeRoutes.Rider ? RealtimeReceiver.Rider(account) : RealtimeReceiver.Driver(account),
            Apps.Clock,
            host => ChannelClient.OfAsync(user, host: host),
            async host =>
            {
                using var client = host.CreateClient();
                return (int)(await client.AskAsync(path, [("Authorization", "Bearer " + user.AccessToken)])).Status;
            });
    }

    /// <summary>Stores a message. A server that delivers brings it to the channel.</summary>
    internal static async Task StoreAsync(TaxiHost host, RealtimeReceiver receiver, string note)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IChannelTest>().SendAsync(receiver, note, TestContext.Current.CancellationToken);
    }

    private static void AddWhatAllHave(IWebHostBuilder builder)
    {
        RealtimeServer.AddEvents(builder);
        builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery));
    }
}

/// <summary>Somebody who may connect to one of the hubs.</summary>
/// <param name="Receiver">What a message for this person names.</param>
/// <param name="Clock">The clock of the servers that know this person.</param>
/// <param name="ConnectAsync">Opens a connection to a server.</param>
/// <param name="AskAsync">What the address of the hub answers to a request that wants no WebSocket.</param>
internal sealed record ChannelUser(
    RealtimeReceiver Receiver, TestClock Clock, Func<TaxiHost, Task<ChannelClient>> ConnectAsync, Func<TaxiHost, Task<int>> AskAsync);
