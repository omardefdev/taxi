using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Tracking.Application;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>How often a server looks whether the next months have their partitions.</summary>
internal sealed class MonthWatchOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);
}

/// <summary>Runs the round again and again, as long as the server runs.</summary>
internal sealed partial class MonthWatch(
    IServiceScopeFactory scopes, IOptions<MonthWatchOptions> options, TimeProvider clock, ILogger<MonthWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Interval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<MonthsAhead>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // A point of a month without a partition is stored all the same, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The next months of the points could not get their partitions")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
