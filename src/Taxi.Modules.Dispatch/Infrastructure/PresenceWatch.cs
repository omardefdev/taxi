using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Dispatch.Application;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>How often a server looks for drivers who fell silent.</summary>
internal sealed class PresenceWatchOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(5);
}

/// <summary>Runs the round again and again, as long as the server runs.</summary>
internal sealed partial class PresenceWatch(
    IServiceScopeFactory scopes, IOptions<PresenceWatchOptions> options, TimeProvider clock, ILogger<PresenceWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Interval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<PresenceRound>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // The round reads everything again, so the next one finds the same drivers.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The drivers who fell silent could not be looked for")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
