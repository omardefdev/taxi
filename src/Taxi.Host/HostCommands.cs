using Taxi.Persistence;

namespace Taxi.Host;

/// <summary>What the host does beside serving requests.</summary>
internal static partial class HostCommands
{
    /// <summary>Applies the pending migrations of all modules and ends.</summary>
    public const string Migrate = "migrate";

    /// <summary>Returns the exit code of the process: 0 when every module is up to date.</summary>
    public static async Task<int> MigrateAsync(this WebApplication app)
    {
        try
        {
            await app.Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
            return 0;
        }
#pragma warning disable CA1031 // The process ends here, and the exit code tells the caller.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogFailed(app.Logger, failure);
            return 1;
        }
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "The migration failed")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
