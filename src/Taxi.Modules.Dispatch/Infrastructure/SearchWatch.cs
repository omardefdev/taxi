using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>How a server looks for searches that are due.</summary>
internal sealed class SearchWatchOptions
{
    /// <summary>A server of the tests switches it off, and the test runs a round itself.</summary>
    public bool IsOn { get; set; } = true;

    /// <summary>So long a server waits between two looks when nothing calls it.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);
}

/// <summary>Calls the round of this server at once, without waiting for its next look.</summary>
internal sealed class SearchSignal : IDisposable
{
    private readonly SemaphoreSlim _signal = new(0);

    public void Give()
    {
        lock (_signal)
        {
            // One is enough: a round finds every search that is due.
            if (_signal.CurrentCount == 0)
            {
                _signal.Release();
            }
        }
    }

    /// <summary>Returns after a signal, or when the time is over.</summary>
    public Task WaitAsync(TimeSpan longest, CancellationToken cancellationToken) => _signal.WaitAsync(longest, cancellationToken);

    public void Dispose() => _signal.Dispose();
}

/// <summary>Gives the signal when a search is stored that is due now: it began, or a slot of it became free.</summary>
internal sealed class SearchSignalInterceptor(SearchSignal signal, TimeProvider clock) : IDbTransactionInterceptor
{
    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        // The save has accepted the changes by now, so what the context knows is what is stored.
        if (eventData.Context is { } context
            && context.ChangeTracker.Entries<Search>().Any(
                entry => entry.State == EntityState.Unchanged && entry.Entity.IsRunning && entry.Entity.DueAt <= clock.GetUtcNow()))
        {
            signal.Give();
        }

        return Task.CompletedTask;
    }
}

/// <summary>Runs the round of the searches again and again, as long as the server runs.</summary>
internal sealed partial class SearchWatch(
    IServiceScopeFactory scopes, SearchSignal signal, IOptions<SearchWatchOptions> options, ILogger<SearchWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (options.Value.IsOn && !stoppingToken.IsCancellationRequested)
        {
            await signal.WaitAsync(options.Value.Interval, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<SearchRound>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // Every wait of a search is a moment in the database, so the next look finds the same ones.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The searches that are due could not be read ({Failure})")]
    private static partial void LogFailed(ILogger logger, string failure);
}
