using StackExchange.Redis;
using Taxi.Modules.Dispatch.Application;
using Taxi.Persistence.Store;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>
/// A key of the fast store for each trip that somebody accepts now. The store may be away or lose the key at any time, and
/// then two go at once.
/// </summary>
internal sealed class TripTurns(FastStore store, TimeProvider clock) : ITripTurns
{
    /// <summary>So long somebody waits for a turn.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);

    /// <summary>A server that stopped with a turn holds up nobody for longer.</summary>
    private static readonly TimeSpan Lives = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(20);

    /// <summary>Whoever took the key removes it, and not the one of somebody who came after its end.</summary>
    private const string Free =
        """
        if redis.call('GET', KEYS[1]) == ARGV[1] then
            return redis.call('DEL', KEYS[1])
        end
        return 0
        """;

    public async Task<T> InTurnAsync<T>(Guid tripId, Func<Task<T>> work, CancellationToken cancellationToken)
    {
        RedisKey key = $"dispatch:acceptances:{tripId:N}";
        RedisValue mine = Guid.NewGuid().ToString("N");
        var hasTurn = await TakeAsync(key, mine, cancellationToken);
        try
        {
            return await work();
        }
        finally
        {
            if (hasTurn)
            {
                await store.AskAsync(keys => keys.ScriptEvaluateAsync(Free, [key], [mine]));
            }
        }
    }

    private async Task<bool> TakeAsync(RedisKey key, RedisValue mine, CancellationToken cancellationToken)
    {
        var start = clock.GetTimestamp();
        while (true)
        {
            var taken = await store.AskAsync(async keys => (object)await keys.StringSetAsync(key, mine, Lives, When.NotExists));
            if (taken is null or true || clock.GetElapsedTime(start) >= Patience)
            {
                return taken is true;
            }

            await Task.Delay(Pause, clock, cancellationToken);
        }
    }
}
