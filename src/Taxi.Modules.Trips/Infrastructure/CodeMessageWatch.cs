using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Trips.Application;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>How a server looks for codes whose SMS waits.</summary>
internal sealed class CodeMessageOptions
{
    /// <summary>A server of the tests switches it off, and the test runs a round itself.</summary>
    public bool IsOn { get; set; } = true;

    /// <summary>So long a server waits between two looks when nothing calls it. The codes of a server that stopped wait for it.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);
}

/// <summary>Looks for codes that wait again and again, as long as the server runs.</summary>
internal sealed partial class CodeMessageWatch(
    IServiceScopeFactory scopes, CodeMessages messages, CodeMessageSignal signal, IOptions<CodeMessageOptions> options, TimeProvider clock,
    ILogger<CodeMessageWatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var isClear = false;
        var places = new List<Task>();
        try
        {
            while (options.Value.IsOn && !stoppingToken.IsCancellationRequested)
            {
                await signal.WaitAsync(options.Value.Interval, stoppingToken);
                try
                {
                    if (!isClear)
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        await scope.ServiceProvider.GetRequiredService<ICodeMessageStore>().ClearAsync(clock.GetUtcNow(), stoppingToken);
                        isClear = true;
                    }

                    await messages.FillAsync(places, stoppingToken);
                }
#pragma warning disable CA1031 // What waits stands in the database, so the next look finds the same codes.
                catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
                {
                    LogFailed(logger, failure.GetType().Name);
                }
            }
        }
        finally
        {
            // What a provider has taken is noted before the server is gone.
            await Task.WhenAll(places).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The trip codes that wait for their SMS could not be read ({Failure})")]
    private static partial void LogFailed(ILogger logger, string failure);
}
