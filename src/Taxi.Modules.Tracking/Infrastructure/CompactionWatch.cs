using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Tracking.Application;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>How often a server looks whether points are due for the compaction.</summary>
internal sealed class CompactionWatchOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);
}

/// <summary>Runs the round again and again, as long as the server runs.</summary>
internal sealed partial class CompactionWatch(
    IServiceScopeFactory scopes, IOptions<CompactionWatchOptions> options, TimeProvider clock, ILogger<CompactionWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Interval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<Compaction>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // The raw points stay until they were compared, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The compaction of the points could not begin")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
