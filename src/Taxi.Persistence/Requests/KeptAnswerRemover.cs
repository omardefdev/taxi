using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taxi.Persistence.Requests;

/// <summary>How often a server deletes old answers.</summary>
internal sealed class KeptAnswerRemovalOptions
{
    /// <summary>A server of the tests sets it to infinite and runs a round itself.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>Deletes old answers again and again, as long as the server runs.</summary>
internal sealed partial class KeptAnswerRemover(
    IServiceScopeFactory scopes, IOptions<KeptAnswerRemovalOptions> options, TimeProvider clock, ILogger<KeptAnswerRemover> logger)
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
                await scope.ServiceProvider.GetRequiredService<KeptAnswerRemoval>().RunAsync(stoppingToken);
            }
#pragma warning disable CA1031 // An answer that stays a minute longer harms nobody, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogNotRemoved(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The old answers could not be deleted")]
    private static partial void LogNotRemoved(ILogger logger, Exception failure);
}
