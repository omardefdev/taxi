using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using StackExchange.Redis.KeyspaceIsolation;

namespace Taxi.Persistence.Store;

/// <summary>
/// The one place that opens the connections to the fast store (PLAN-17 section 3.1). The <c>Infrastructure</c>
/// of a module asks it, and gets nothing while the store is away. Nothing in the store is the only copy, so
/// whoever gets nothing goes on with what the tables say.
/// </summary>
public sealed partial class FastStore : IAsyncDisposable
{
    /// <summary>The name of the connection string: <c>ConnectionStrings:Store</c>.</summary>
    public const string ConnectionName = "Store";

    /// <summary>The first part of every key and of every channel. Two environments never have the same one.</summary>
    public const string PrefixSetting = "Store:Prefix";

    // The look writes it. It ends by itself, so a server that is gone leaves nothing.
    private const string LookKey = "look";

    private static readonly TimeSpan LookLives = TimeSpan.FromMinutes(1);

    // As long as the readiness waits for the database.
    private static readonly TimeSpan ReadinessPatience = TimeSpan.FromSeconds(3);

    private readonly Lock _lock = new();
    private readonly TimeProvider _clock;
    private readonly ILogger<FastStore> _logger;
    private readonly TimeSpan _patience;
    private readonly string _prefix = "";
    private readonly ConfigurationOptions? _options;

    private Task<ConnectionMultiplexer>? _connecting;
    private IDatabase? _keys;
    private bool? _isThere;
    private DateTimeOffset _since;
    private volatile bool _isClosing;

    // It grows with each loss and each return. An answer to a question of before says nothing about now.
    private int _turn;

    internal FastStore(IConfiguration configuration, IOptions<FastStoreOptions> options, TimeProvider clock, ILogger<FastStore> logger)
    {
        _clock = clock;
        _logger = logger;
        _patience = options.Value.Patience;
        var connection = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connection))
        {
            return;
        }

        _prefix = configuration[PrefixSetting] is { Length: > 0 } prefix
            ? prefix + ":"
            : throw new InvalidOperationException($"The setting {PrefixSetting} is missing. See docs/dev/README.md.");
        _options = Read(connection);
    }

    /// <summary>Whether the settings of this server name a store.</summary>
    public bool IsNamed => _options is not null;

    /// <summary>Whether the store answered when somebody asked it the last time. It is false before the server has started.</summary>
    public bool IsThere
    {
        get
        {
            lock (_lock)
            {
                return _isThere is true;
            }
        }
    }

    /// <summary>Raised when the store goes away. Whoever listens does something short.</summary>
    public event Action? Lost;

    /// <summary>Nothing while the store is away. After each loss it is another number.</summary>
    public int? Turn
    {
        get
        {
            lock (_lock)
            {
                return _isThere is true ? _turn : null;
            }
        }
    }

    /// <summary>
    /// Since when this server finds the store there without a break, or nothing while it is away. What was written
    /// before that moment may be missing in the store: it was away then, or it started again with nothing.
    /// </summary>
    public DateTimeOffset? ThereSince
    {
        get
        {
            lock (_lock)
            {
                return _isThere is true ? _since : null;
            }
        }
    }

    /// <summary>
    /// The connection for the messages of the realtime channel, while the store is there. It is the one that every
    /// question uses, so the channel is never open without what <see cref="IsThere"/> says.
    /// </summary>
    public IConnectionMultiplexer ConnectionOfTheChannel()
    {
        lock (_lock)
        {
            return _isThere is true && _connecting is { IsCompletedSuccessfully: true }
                ? _connecting.Result
                : throw new RedisException("The fast store is away.");
        }
    }

    /// <summary>
    /// Asks the store, or writes into it. Returns nothing when the store is away, takes no write, or gives no
    /// answer in time. After one such answer the next questions do not wait, until the store is back.
    /// </summary>
    /// <param name="question">Gets the keys of this server. It never sees the first part of a key.</param>
    /// <typeparam name="T">What the store answers.</typeparam>
    public async Task<T?> AskAsync<T>(Func<IDatabase, Task<T>> question)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(question);
        if (Current() is not var (keys, turn))
        {
            return null;
        }

        try
        {
            return await question(keys).WaitAsync(_patience, _clock);
        }
        catch (Exception failure) when (IsOfTheStore(failure))
        {
            Change(isThere: false, turn, ReasonOf(failure));
            return null;
        }
    }

    /// <summary>
    /// For a library that uses the store by itself. Unlike a question the work begins also while the store is away,
    /// because the library may have something of its own to clear up. Returns false when the store failed it or gave
    /// no answer in time, and then the store counts as away.
    /// </summary>
    public async Task<bool> TryAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        var turn = Turn;
        try
        {
            await work().WaitAsync(_patience, _clock);
            return true;
        }
        catch (Exception failure) when (IsOfTheStore(failure))
        {
            if (turn is not null)
            {
                Change(isThere: false, turn.Value, ReasonOf(failure));
            }

            return false;
        }
    }

    /// <summary>True when the server names no store, or when the store takes what the server gives it, within three seconds.</summary>
    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken) =>
        !IsNamed || await LookAsync(ReadinessPatience, cancellationToken);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Task<ConnectionMultiplexer>? connecting;
        lock (_lock)
        {
            _isClosing = true;
            connecting = _connecting;
        }

        if (connecting is not null)
        {
            try
            {
                await (await connecting).DisposeAsync();
            }
            catch (RedisException)
            {
                // It never came to a connection, so there is nothing to close.
            }
        }
    }

    /// <summary>Looks whether the store is there, and opens the connections when it is the first look.</summary>
    internal async Task<bool> LookAsync(TimeSpan patience, CancellationToken cancellationToken)
    {
        int turn;
        lock (_lock)
        {
            turn = _turn;
        }

        try
        {
            await TryBothConnectionsAsync().WaitAsync(patience, _clock, cancellationToken);
            Change(isThere: true, turn);
            return true;
        }
        catch (Exception failure) when (IsOfTheStore(failure) && !cancellationToken.IsCancellationRequested)
        {
            Change(isThere: false, turn, ReasonOf(failure));
            return false;
        }
    }

    private async Task TryBothConnectionsAsync()
    {
        var connection = await ConnectionAsync();
        // A write, because a store that is full still answers every question.
        await connection.GetDatabase().WithKeyPrefix(_prefix).StringSetAsync(LookKey, "1", LookLives);
        // The messages of the channel come over a connection of their own.
        await connection.GetSubscriber().PingAsync();
    }

    private Task<ConnectionMultiplexer> ConnectionAsync()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_isClosing, this);
            if (_connecting is null or { IsFaulted: true })
            {
                _connecting = ConnectAsync(_options!);
            }

            return _connecting;
        }
    }

    private async Task<ConnectionMultiplexer> ConnectAsync(ConfigurationOptions options)
    {
        var connection = await ConnectionMultiplexer.ConnectAsync(options);
        // Who asked for nothing learns of a loss all the same, and at once.
        connection.ConnectionFailed += (_, lost) => Lose(lost.FailureType.ToString());
        // The connection for the messages stands a moment after the other one, and the first look needs both.
        while (!_isClosing && connection.IsConnected && !connection.GetSubscriber().IsConnected())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), _clock);
        }

        lock (_lock)
        {
            _keys = connection.GetDatabase().WithKeyPrefix(_prefix);
        }

        return connection;
    }

    private (IDatabase Keys, int Turn)? Current()
    {
        lock (_lock)
        {
            return _isThere is true && _keys is not null ? (_keys, _turn) : null;
        }
    }

    private void Lose(string reason)
    {
        // Before the first look the connection may still try, and the look says how that ended.
        if (Turn is { } turn)
        {
            Change(isThere: false, turn, reason);
        }
    }

    /// <summary>One warning when the store goes away and one line when it is back, and nothing for a question in between.</summary>
    private void Change(bool isThere, int turn, string reason = "")
    {
        lock (_lock)
        {
            if (_isClosing || turn != _turn || _isThere == isThere)
            {
                return;
            }

            var isFirst = _isThere is null;
            (_isThere, _since) = (isThere, _clock.GetUtcNow());
            _turn++;
            if (!isThere)
            {
                LogAway(_logger, reason);
            }
            else if (!isFirst)
            {
                LogBack(_logger);
            }
        }

        if (!isThere)
        {
            Lost?.Invoke();
        }
    }

    /// <summary>What this server wants of the client, whatever the setting says.</summary>
    private ConfigurationOptions Read(string connection)
    {
        ConfigurationOptions options;
        try
        {
            options = ConfigurationOptions.Parse(connection);
        }
        catch (Exception failure) when (failure is ArgumentException or FormatException)
        {
            // The client names the part that it does not understand, and that could be a part of the password.
            throw new InvalidOperationException($"The setting ConnectionStrings:{ConnectionName} is no address of a store. See docs/dev/README.md.");
        }

        // A server starts without its store, and the client goes on trying.
        options.AbortOnConnectFail = false;
        options.ConnectRetry = 1;
        options.ConnectTimeout = (int)_patience.TotalMilliseconds;
        options.ReconnectRetryPolicy = new LinearRetry(1000);
        // Nothing waits in a queue for a store that is away.
        options.BacklogPolicy = BacklogPolicy.FailFast;
        // The wait of this class ends first.
        options.AsyncTimeout = (int)(_patience + TimeSpan.FromSeconds(1)).TotalMilliseconds;
        options.ChannelPrefix = RedisChannel.Literal(_prefix);
        // Both are for several stores that stand for one another. This one stands alone.
        options.ConfigurationChannel = "";
        options.TieBreaker = "";
        // A key names a driver, and the text of a failure would name the key.
        options.IncludeDetailInExceptions = false;
        return options;
    }

    // The client throws the last two when a server stops while somebody still asks.
    private static bool IsOfTheStore(Exception failure) =>
        failure is RedisException or TimeoutException or OperationCanceledException or ObjectDisposedException;

    /// <summary>One or two words, and never the text of the store: it can repeat what somebody wrote.</summary>
    private static string ReasonOf(Exception failure) => failure switch
    {
        RedisConnectionException lost => lost.FailureType.ToString(),
        RedisServerException refused => refused.Message.Split(' ')[0],
        TimeoutException => "NoAnswerInTime",
        _ => failure.GetType().Name,
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "The fast store is away ({Reason}). The server works from its tables")]
    private static partial void LogAway(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "The fast store is back")]
    private static partial void LogBack(ILogger logger);
}
