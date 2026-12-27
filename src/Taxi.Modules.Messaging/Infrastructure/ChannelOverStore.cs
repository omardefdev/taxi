using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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

    // The name that the package gives its log. The base says once that the store is away, and that is enough.
    private const string LogOfThePackage = "Microsoft.AspNetCore.SignalR.StackExchangeRedis";

    public static void AddChannelOverStore(this ISignalRServerBuilder hubs)
    {
        hubs.AddStackExchangeRedis();
        hubs.Services.AddOptions<RedisOptions>().Configure<FastStore>(
            (options, store) => options.ConnectionFactory = _ => Task.FromResult(store.ConnectionOfTheChannel()));
        hubs.Services.AddLogging(logging => logging.AddFilter(LogOfThePackage, LogLevel.None));
        hubs.Services.AddSingleton<IChannelCarrier, StoreCarrier>();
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
