using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Modules.Tracking.Infrastructure;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>What a test does after a step of a compaction: 1 the tracks are written, 2 the partition has left, 3 every point was found, 4 it is gone.</summary>
internal sealed class StepWatch
{
    /// <summary>The month whose steps the test sees.</summary>
    public PointMonth Month { get; set; }

    public Func<int, Task>? After { get; set; }

    /// <summary>The server dies after this step. It says nothing any more, not even that it failed.</summary>
    public int DiesAfter { get; set; }

    /// <summary>Registers the store that calls this watch.</summary>
    public void AddTo(IWebHostBuilder builder) => builder.ConfigureServices(services =>
    {
        services.AddScoped<CompactionStore>();
        services.AddScoped<ICompactionStore>(provider => new WatchedCompactionStore(provider.GetRequiredService<CompactionStore>(), this));
    });
}

/// <summary>The store of the server, with a test between its steps.</summary>
internal sealed class WatchedCompactionStore(ICompactionStore store, StepWatch watch) : ICompactionStore
{
    private bool _isDead;

    public Task<bool> TakeTurnAsync(CancellationToken cancellationToken) => Alive.TakeTurnAsync(cancellationToken);

    /// <summary>The connection of a dead server ends, and its turn with it.</summary>
    public Task GiveTurnBackAsync() => store.GiveTurnBackAsync();

    public Task CloseUnfinishedAsync(DateTimeOffset now, CancellationToken cancellationToken) => Alive.CloseUnfinishedAsync(now, cancellationToken);

    public Task<IReadOnlyList<DueMonth>> DueMonthsAsync(DateTimeOffset before, CancellationToken cancellationToken) => Alive.DueMonthsAsync(before, cancellationToken);

    public Task<IReadOnlyList<Guid>> DriversAsync(DueMonth month, CancellationToken cancellationToken) => Alive.DriversAsync(month, cancellationToken);

    public Task<IReadOnlyList<LocationPing>> PointsAsync(DueMonth month, Guid driverId, CancellationToken cancellationToken) =>
        Alive.PointsAsync(month, driverId, cancellationToken);

    public Task<IReadOnlyList<Guid>> DriversElsewhereAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        Alive.DriversElsewhereAsync(before, cancellationToken);

    public Task<IReadOnlyList<LocationPing>> PointsElsewhereAsync(Guid driverId, DateTimeOffset before, CancellationToken cancellationToken) =>
        Alive.PointsElsewhereAsync(driverId, before, cancellationToken);

    public Task<int> NextPartAsync(Guid driverId, CancellationToken cancellationToken) => Alive.NextPartAsync(driverId, cancellationToken);

    public Task<IReadOnlyList<LocationTrack>> TracksAsync(Guid driverId, PointMonth? month, int part, CancellationToken cancellationToken) =>
        Alive.TracksAsync(driverId, month, part, cancellationToken);

    public Task WriteAsync(IReadOnlyList<LocationTrack> tracks, CancellationToken cancellationToken) => Alive.WriteAsync(tracks, cancellationToken);

    public async Task LeaveAsync(PointMonth month, CancellationToken cancellationToken)
    {
        await CameToAsync(1, month);
        await Alive.LeaveAsync(month, cancellationToken);
        await CameToAsync(2, month);
    }

    public async Task RemoveAsync(PointMonth month, CompactionRun run, CancellationToken cancellationToken)
    {
        await CameToAsync(3, month);
        await Alive.RemoveAsync(month, run, cancellationToken);
        await CameToAsync(4, month);
    }

    public Task<int> RemoveElsewhereAsync(IReadOnlyList<LocationPing> pings, CancellationToken cancellationToken) =>
        Alive.RemoveElsewhereAsync(pings, cancellationToken);

    public Task<bool> InOneStepAsync(Func<Task<bool>> work, CancellationToken cancellationToken) => Alive.InOneStepAsync(work, cancellationToken);

    public Task BeginAsync(CompactionRun run, CancellationToken cancellationToken) => Alive.BeginAsync(run, cancellationToken);

    public Task EndAsync(CompactionRun run, CancellationToken cancellationToken) => Alive.EndAsync(run, cancellationToken);

    private ICompactionStore Alive => _isDead ? throw new ServerDiedException() : store;

    private async Task CameToAsync(int step, PointMonth month)
    {
        if (month != watch.Month)
        {
            return;
        }

        if (watch.After is { } after)
        {
            await after(step);
        }

        if (watch.DiesAfter == step)
        {
            _isDead = true;
            throw new ServerDiedException();
        }
    }
}

internal sealed class ServerDiedException() : Exception("The server of the test died here.");
