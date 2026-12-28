using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Persistence.Store;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>
/// The channel goes over the fast store, so that a message that one server delivers reaches the connections of
/// all (Q-85). Its names in the store begin with the prefix of the environment.
/// </summary>
internal static class ChannelOverStore
{
    /// <summary>Whether the channel of this server goes over the store. A server without a store says no.</summary>
    public const string Setting = "Realtime:OverStore";

    public static void AddChannelOverStore(this ISignalRServerBuilder hubs)
    {
        hubs.AddStackExchangeRedis();
        hubs.Services.AddOptions<RedisOptions>().Configure<FastStore>(
            (options, store) => options.ConnectionFactory = _ => Task.FromResult(store.ConnectionOfTheChannel()));
        hubs.Services.AddSingleton(typeof(HubLifetimeManager<>), typeof(HubOverStore<>));
        hubs.Services.AddSingleton<IChannelCarrier, StoreCarrier>();
    }
}

/// <summary>
/// The way of the package, for a store that may be away. It writes no log, because the base says once that the store
/// is away and once that it is back. A connection that cannot join while the store fails closes, and that is no error.
/// At its end it asks the store for nothing: one that gives no answer would hold up the stop of the server, and the
/// base closes the one connection anyway.
/// The package opens its way at the first use, and calls it open a moment before it is. So the first use is alone, and
/// the others wait for it.
/// </summary>
internal sealed class HubOverStore<THub>(
    FastStore store, IOptions<RedisOptions> options, IHubProtocolResolver protocols, IOptions<HubOptions> ofAll, IOptions<HubOptions<THub>> ofThis)
    : RedisHubLifetimeManager<THub>(NullLogger<RedisHubLifetimeManager<THub>>.Instance, options, protocols, ofAll, ofThis), IDisposable
    where THub : Hub
{
    private readonly SemaphoreSlim _first = new(1);
    private volatile bool _isOpen;

    public override async Task OnConnectedAsync(HubConnectionContext connection)
    {
        if (!await store.TryAsync(() => UseAsync(() => base.OnConnectedAsync(connection))))
        {
            connection.Abort();
        }
    }

    // What the store still knows of the connection ends with its own.
    public override Task OnDisconnectedAsync(HubConnectionContext connection) =>
        store.TryAsync(() => base.OnDisconnectedAsync(connection));

    // The hub asks after its groups whether anything was lost, and closes the connection then.
    public override Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) =>
        store.TryAsync(() => UseAsync(() => base.AddToGroupAsync(connectionId, groupName, cancellationToken)));

    // The carrier asks the base already.
    public override Task SendGroupAsync(string groupName, string methodName, object?[] args, CancellationToken cancellationToken = default) =>
        UseAsync(() => base.SendGroupAsync(groupName, methodName, args, cancellationToken));

    void IDisposable.Dispose() => _first.Dispose();

    private async Task UseAsync(Func<Task> use)
    {
        if (!_isOpen)
        {
            await _first.WaitAsync();
            try
            {
                if (!_isOpen)
                {
                    await use();
                    _isOpen = true;
                    return;
                }
            }
            finally
            {
                _first.Release();
            }
        }

        await use();
    }
}

/// <summary>Asks the base whether the store is there. The hubs use the same connection.</summary>
internal sealed class StoreCarrier : IChannelCarrier
{
    private const string Done = "";

    private readonly FastStore _store;

    public StoreCarrier(FastStore store)
    {
        _store = store.IsNamed ? store : throw new InvalidOperationException(
            $"{ChannelOverStore.Setting} needs ConnectionStrings:{FastStore.ConnectionName}. See docs/dev/README.md.");
        _store.Lost += () => Lost?.Invoke();
    }

    /// <inheritdoc />
    public event Action? Lost;

    /// <inheritdoc />
    public int? Turn => _store.Turn;

    /// <inheritdoc />
    public async Task<bool> CarryAsync(Func<Task> send) => await _store.AskAsync(async _ =>
    {
        await send();
        return Done;
    }) is not null;
}
