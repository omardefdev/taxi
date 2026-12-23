using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taxi.Persistence.Events;

/// <summary>
/// The one background service that delivers the events of every module with an outbox. Several
/// instances of the server can run it on one database.
/// </summary>
internal sealed partial class EventDispatcher(
    IServiceScopeFactory scopes,
    IEnumerable<ModuleContext> contexts,
    EventDelivery delivery,
    EventSignal signal,
    IOptions<EventOptions> options,
    TimeProvider clock,
    ILogger<EventDispatcher> logger) : BackgroundService
{
    private List<(Type ContextType, string Schema)> _modules = [];

    /// <summary>
    /// Asks for the contexts before the server takes its first request. Without a connection
    /// string, or with a wrong model, the server does not start.
    /// </summary>
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _modules = ModulesWithEvents();
        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var loops = new List<Task>();
        foreach (var (contextType, schema) in _modules)
        {
            // The first worker also looks without a signal. The others wait until there is work.
            loops.AddRange(Enumerable.Range(0, options.Value.Workers).Select(number => Task.Run(
                () => WorkAsync(contextType, schema, number == 0 ? options.Value.PollInterval : Timeout.InfiniteTimeSpan, stoppingToken),
                stoppingToken)));
            loops.Add(Task.Run(() => CleanAsync(contextType, schema, stoppingToken), stoppingToken));
        }

        return Task.WhenAll(loops);
    }

    private List<(Type ContextType, string Schema)> ModulesWithEvents()
    {
        using var scope = scopes.CreateScope();
        return
        [
            .. from registered in contexts
               let context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(registered.ContextType)
               where context.HasEvents()
               select (registered.ContextType, context.Schema),
        ];
    }

    private async Task WorkAsync(Type contextType, string schema, TimeSpan longestWait, CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            if (!await TryAsync(schema, () => delivery.HandleNextAsync(contextType, stopping), stopping))
            {
                await signal.WaitAsync(schema, longestWait, stopping);
            }
        }
    }

    private async Task CleanAsync(Type contextType, string schema, CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            await TryAsync(schema, () => RemoveOldRowsAsync(contextType, stopping), stopping);
            await Task.Delay(options.Value.CleaningInterval, clock, stopping);
        }
    }

    private async Task<bool> RemoveOldRowsAsync(Type contextType, CancellationToken stopping)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(contextType);
        var now = clock.GetUtcNow();
        var handledBefore = now - options.Value.KeepHandled;
        var receivedBefore = now - options.Value.KeepInbox;
        await context.Set<OutboxEvent>().Where(stored => stored.HandledAt < handledBefore).ExecuteDeleteAsync(stopping);
        if (context.HasInbox())
        {
            await context.Set<InboxEvent>().Where(received => received.HandledAt < receivedBefore).ExecuteDeleteAsync(stopping);
        }

        return true;
    }

    /// <summary>Runs one step. A failure outside of a handler is one of the database: wait, then go on.</summary>
    private async Task<bool> TryAsync(string schema, Func<Task<bool>> step, CancellationToken stopping)
    {
        try
        {
            return await step();
        }
#pragma warning disable CA1031 // A worker never ends while the server runs.
        catch (Exception failure) when (!stopping.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogInterrupted(logger, schema, failure);
            await Task.Delay(options.Value.DatabasePause, clock, stopping);
            return true;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The delivery of the events of {Schema} was interrupted")]
    private static partial void LogInterrupted(ILogger logger, string schema, Exception failure);
}
