using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Identity.Application;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// The rows that a new database lacks: the number key, and outside of production the sample texts of the documents. A
/// second call changes nothing, and two servers at one moment write each of them once.
/// </summary>
internal sealed class FirstRows(SampleDocuments documents, SampleRules samples, INumberKeys keys)
{
    public async Task WriteAsync(CancellationToken cancellationToken)
    {
        if (samples.AreWritten)
        {
            await documents.WriteAsync(cancellationToken);
        }

        // When it cannot be read, the log says so already, and another try would not change that.
        await keys.FindAsync(cancellationToken);
    }
}

/// <summary>How a server writes its first rows.</summary>
internal sealed class FirstRowOptions
{
    public bool IsOn { get; set; } = true;

    /// <summary>The pause before the next try, for example while the database is away.</summary>
    public TimeSpan Pause { get; set; } = TimeSpan.FromSeconds(10);
}

/// <summary>Writes the first rows at the start of a server. The server does not wait for it, and it goes on until it is done.</summary>
internal sealed partial class FirstRowWriter(
    IServiceScopeFactory scopes, IOptions<FirstRowOptions> options, TimeProvider clock, ILogger<FirstRowWriter> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (options.Value.IsOn && !await TryAsync(stoppingToken))
        {
            await Task.Delay(options.Value.Pause, clock, stoppingToken);
        }
    }

    private async Task<bool> TryAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FirstRows>().WriteAsync(stoppingToken);
            return true;
        }
#pragma warning disable CA1031 // The server runs without these rows, and tries again.
        catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogNotWritten(logger, failure.GetType().Name);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The first rows of the module Identity are not written yet ({Failure}). It is tried again")]
    private static partial void LogNotWritten(ILogger logger, string failure);
}
