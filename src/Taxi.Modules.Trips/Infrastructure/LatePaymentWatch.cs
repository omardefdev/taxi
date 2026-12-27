using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Trips.Application;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>How often a server looks for payments that nobody confirmed.</summary>
internal sealed class LatePaymentOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>Runs the round again and again, as long as the server runs.</summary>
internal sealed partial class LatePaymentWatch(
    IServiceScopeFactory scopes, IOptions<LatePaymentOptions> options, TimeProvider clock, ILogger<LatePaymentWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.Interval, clock, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<LatePayments>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // The round reads everything from the database, so the next one finds the same trips.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The payments that nobody confirmed could not be looked for")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
