using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Taxi.Persistence.Store;

/// <summary>
/// Opens the connections to the fast store at the start of a server, and looks at the store again and again. A
/// command of the server starts no watch, so it opens no connection. A store that is away stops no start.
/// </summary>
internal sealed class FastStoreWatch(
    FastStore store, IOptions<FastStoreOptions> options, IHostEnvironment environment, TimeProvider clock) : BackgroundService
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (store.IsNamed)
        {
            // The first request finds a server that knows whether its store is there.
            await store.LookAsync(options.Value.Patience, cancellationToken);
            await base.StartAsync(cancellationToken);
        }
        else if (environment.IsProduction() || environment.IsStaging())
        {
            throw new InvalidOperationException(
                $"The setting ConnectionStrings:{FastStore.ConnectionName} is missing. See docs/dev/README.md.");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Pause, clock, stoppingToken);
            await store.LookAsync(options.Value.Patience, stoppingToken);
        }
    }
}
