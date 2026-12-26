using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>How a server practises the search after its start.</summary>
internal sealed class SearchPracticeOptions
{
    /// <summary>At most so many tries, each with every question until one has no answer in time. A server of the tests sets it to none.</summary>
    public int Tries { get; set; } = 60;

    /// <summary>The time between two tries. The search service can start after the server, and takes minutes on a busy host.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(5);
}

/// <summary>
/// Asks the search service after the start of the server, until every question of the practice has its
/// answer in time. The first questions of each kind load and compile code, here and in the service, and on
/// a busy host that takes most of the two seconds that a search may wait. So the first person who searches
/// would get no places of the map (D-328).
/// </summary>
internal sealed partial class SearchPractice(
    IServiceProvider services, IOptions<SearchPracticeOptions> options, TimeProvider clock, ILogger<SearchPractice> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Not in the constructor: a server without an important setting names that one first.
            var search = new SearchService(services.GetRequiredService<MapServices>());
            for (var number = 1; number <= options.Value.Tries; number++)
            {
                if (await search.PractiseAsync(stoppingToken))
                {
                    LogReady(logger, number);
                    return;
                }

                await Task.Delay(options.Value.Interval, clock, stoppingToken);
            }

            if (options.Value.Tries > 0)
            {
                LogNotReady(logger, options.Value.Tries);
            }
        }
#pragma warning disable CA1031 // It is practice. Whatever it is, the server goes on without it.
        catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogEnded(logger, failure);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The search answers in time, at try {Number} after the start")]
    private static partial void LogReady(ILogger logger, int number);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The search gave no answer in time after the start, in {Tries} tries")]
    private static partial void LogNotReady(ILogger logger, int tries);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The practice of the search ended")]
    private static partial void LogEnded(ILogger logger, Exception failure);
}
