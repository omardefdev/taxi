using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>How a server looks for notifications that are due.</summary>
internal sealed class NotificationWatchOptions
{
    /// <summary>A server of the tests switches it off, and the test runs a round itself.</summary>
    public bool IsOn { get; set; } = true;

    /// <summary>So long a server waits between two looks when nothing calls it.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>So long it waits between two removals of what is too old.</summary>
    public TimeSpan RemovalInterval { get; set; } = TimeSpan.FromMinutes(10);
}

/// <summary>Calls the round of this server at once, without waiting for its next look.</summary>
internal sealed class NotificationSignal : IDisposable
{
    private readonly SemaphoreSlim _signal = new(0);

    public void Give()
    {
        lock (_signal)
        {
            // One is enough: a round finds everything that is due.
            if (_signal.CurrentCount == 0)
            {
                _signal.Release();
            }
        }
    }

    /// <summary>True after a signal, and false when the time is over.</summary>
    public Task<bool> WaitAsync(TimeSpan longest, CancellationToken cancellationToken) => _signal.WaitAsync(longest, cancellationToken);

    public void Dispose() => _signal.Dispose();
}

/// <summary>Gives the signal when a notification is stored whose push goes at once.</summary>
internal sealed class NotificationSignalInterceptor(NotificationSignal signal, TimeProvider clock) : IDbTransactionInterceptor
{
    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context
            && context.ChangeTracker.Entries<Notification>().Any(
                entry => entry.State == EntityState.Unchanged && entry.Entity.DueAt <= clock.GetUtcNow()))
        {
            signal.Give();
        }

        return Task.CompletedTask;
    }
}

/// <summary>Runs the round of the notifications again and again, as long as the server runs.</summary>
internal sealed partial class NotificationWatch(
    IServiceScopeFactory scopes, NotificationSignal signal, IOptions<NotificationWatchOptions> options, ILogger<NotificationWatch> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (options.Value.IsOn && !stoppingToken.IsCancellationRequested)
        {
            await signal.WaitAsync(options.Value.Interval, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationRound>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // Every wait is a moment in the database, so the next look finds the same ones.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The notifications that are due could not be read ({Failure})")]
    private static partial void LogFailed(ILogger logger, string failure);
}

/// <summary>Deletes old notifications again and again, as long as the server runs.</summary>
internal sealed partial class NotificationRemover(
    IServiceScopeFactory scopes, IOptions<NotificationWatchOptions> options, TimeProvider clock, ILogger<NotificationRemover> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.RemovalInterval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationRemoval>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // A notification that stays some minutes longer does no harm, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogNotRemoved(logger, failure.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The old notifications could not be deleted ({Failure})")]
    private static partial void LogNotRemoved(ILogger logger, string failure);
}
