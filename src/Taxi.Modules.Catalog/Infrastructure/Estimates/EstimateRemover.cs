using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Catalog.Application.Estimates;

namespace Taxi.Modules.Catalog.Infrastructure.Estimates;

/// <summary>How often a server deletes old estimates.</summary>
internal sealed class EstimateRemovalOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>Deletes old estimates again and again, as long as the server runs.</summary>
internal sealed partial class EstimateRemover(
    IServiceScopeFactory scopes, IOptions<EstimateRemovalOptions> options, TimeProvider clock, ILogger<EstimateRemover> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Interval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<EstimateRemoval>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // Nobody reads an estimate that is too old, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogNotRemoved(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The old estimates could not be deleted")]
    private static partial void LogNotRemoved(ILogger logger, Exception failure);
}
