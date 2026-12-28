using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Tracking.Application;

/// <summary>How the writer of the points works.</summary>
internal sealed class LocationWriterOptions
{
    /// <summary>Whether a group waits for the points of others. A server of the tests writes each batch at once.</summary>
    public bool Waits { get; set; } = true;
}

/// <summary>
/// Writes the points of all drivers in groups (F-07 BR-3, N-04). The first batch opens a group, and everything
/// that arrives within <c>cfg.tracking.write_batch_s</c> joins it. Whoever brought a batch waits for the write of its
/// group, so nobody hears that a point is safe before it is.
/// </summary>
/// <remarks>
/// One group is written after the other. While a write takes long, the next group grows, and at the bound of what
/// may wait the server says no at once. That is better than a memory that fills up while the database is away.
/// </remarks>
internal sealed partial class LocationWriter(
    IServiceScopeFactory scopes,
    ISettings settings,
    IOptions<LocationWriterOptions> options,
    IHostApplicationLifetime lifetime,
    TimeProvider clock,
    ILogger<LocationWriter> logger) : BackgroundService
{
    /// <summary>A group with so many points is written at once.</summary>
    internal const int MostInGroup = 5_000;

    /// <summary>So many points wait for a write at most.</summary>
    internal const int MostWaiting = 50_000;

    private readonly Lock _lock = new();
    private readonly Channel<Group> _groups = Channel.CreateUnbounded<Group>(new() { SingleReader = true });
    private Group? _open;
    private int _waiting;
    private bool _hasEnded;

    /// <summary>So many points wait for a write now.</summary>
    internal int Waiting
    {
        get
        {
            lock (_lock)
            {
                return _waiting;
            }
        }
    }

    /// <summary>
    /// Stores the points that are not known yet. It fails with <c>common.temporarily_unavailable</c> when their group
    /// could not be written, and then none of them is stored.
    /// </summary>
    /// <returns>The points that were new.</returns>
    public async Task<IReadOnlyList<LocationPing>> WriteAsync(IReadOnlyCollection<LocationPing> pings)
    {
        var written = await Join(pings).Written.Task;
        return [.. pings.Where(written.Contains)];
    }

    /// <summary>Writes what waits before the server ends. The paths are closed by then, so nothing comes any more.</summary>
    public override Task StopAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _hasEnded = true;
            _open = null;
        }

        _groups.Writer.TryComplete();
        return base.StopAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The requests of a server that stops wait for their groups, so no group waits for points any more.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lifetime.ApplicationStopping);
        await foreach (var group in _groups.Reader.ReadAllAsync(CancellationToken.None))
        {
            try
            {
                await WaitForOthersAsync(group, stop.Token);
                Close(group);
                group.Written.SetResult(await StoreAsync(group.Pings));
            }
#pragma warning disable CA1031 // Whoever waits hears of the failure, and the next group is written all the same.
            catch (Exception failure)
#pragma warning restore CA1031
            {
                Close(group);
                LogNotWritten(logger, group.Pings.Count, failure);
                group.Written.SetException(new AppException(CommonErrors.TemporarilyUnavailable));
            }

            lock (_lock)
            {
                _waiting -= group.Pings.Count;
            }
        }
    }

    private Group Join(IReadOnlyCollection<LocationPing> pings)
    {
        lock (_lock)
        {
            if (_hasEnded || _waiting + pings.Count > MostWaiting)
            {
                throw new AppException(CommonErrors.TemporarilyUnavailable);
            }

            if (_open is null || _open.Pings.Count + pings.Count > MostInGroup)
            {
                _open?.IsFull.TrySetResult();
                _open = new(clock.GetUtcNow());
                _groups.Writer.TryWrite(_open);
            }

            var group = _open;
            _waiting += pings.Count;
            group.Pings.AddRange(pings);
            if (group.Pings.Count == MostInGroup)
            {
                _open = null;
                group.IsFull.SetResult();
            }

            return group;
        }
    }

    /// <summary>After it nothing joins the group.</summary>
    private void Close(Group group)
    {
        lock (_lock)
        {
            if (_open == group)
            {
                _open = null;
            }
        }
    }

    /// <summary>Until the time of the group is over, it is full, or the server stops. A group that waited for the write before it has waited already.</summary>
    private async Task WaitForOthersAsync(Group group, CancellationToken stop)
    {
        if (!options.Value.Waits || stop.IsCancellationRequested)
        {
            return;
        }

        var longest = TimeSpan.FromSeconds(await settings.GetAsync(TrackingSettings.WriteSeconds, CancellationToken.None));
        // Not longer, also when somebody sets the clock of the server back.
        var rest = TimeSpan.FromTicks(Math.Min(longest.Ticks, (group.OpenedAt + longest - clock.GetUtcNow()).Ticks));
        if (rest <= TimeSpan.Zero)
        {
            return;
        }

        using var enough = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await Task.WhenAny(group.IsFull.Task, Task.Delay(rest, clock, enough.Token));
        await enough.CancelAsync();
    }

    /// <summary>Of two points with one key the first one counts, so that each new point is new for one batch alone.</summary>
    private async Task<IReadOnlySet<LocationPing>> StoreAsync(IReadOnlyCollection<LocationPing> pings)
    {
        var points = new Dictionary<PingKey, LocationPing>();
        foreach (var ping in pings)
        {
            points.TryAdd(PingKey.Of(ping), ping);
        }

        await using var scope = scopes.CreateAsyncScope();
        var added = await scope.ServiceProvider.GetRequiredService<ILocationStore>().AddAsync(points.Values, CancellationToken.None);
        return added.Select(key => points[key]).ToHashSet();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "{Points} points could not be written. The apps send them again")]
    private static partial void LogNotWritten(ILogger logger, int points, Exception failure);

    /// <summary>What is written together.</summary>
    private sealed class Group(DateTimeOffset openedAt)
    {
        public DateTimeOffset OpenedAt { get; } = openedAt;

        public List<LocationPing> Pings { get; } = [];

        public TaskCompletionSource IsFull { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The points of the group that were new.</summary>
        public TaskCompletionSource<IReadOnlySet<LocationPing>> Written { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
