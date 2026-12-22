using Taxi.Persistence;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Host;

/// <summary>What the host does beside serving requests.</summary>
internal static partial class HostCommands
{
    /// <summary>Applies the pending migrations of all modules and ends.</summary>
    public const string Migrate = "migrate";

    /// <summary>
    /// Creates the account of a driver from a phone number and a name, and ends. It serves the time
    /// before the panel, so <c>Production</c> refuses it.
    /// </summary>
    public const string AddDriver = "add-driver";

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
            LogMigrationFailed(app.Logger, failure);
            return 1;
        }
    }

    /// <summary>Returns the exit code of the process: 0 when the driver can sign in.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, the phone number, and the name in one or more words.</param>
    public static async Task<int> AddDriverAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{AddDriver} is refused in Production. Staff create a driver in the panel.");
        }

        var words = arguments.Skip(1).TakeWhile(word => !word.StartsWith("--", StringComparison.Ordinal)).ToList();
        if (words.Count < 2)
        {
            return await RefuseAsync($"Usage: {AddDriver} <phone number> <name>");
        }

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            var id = await scope.ServiceProvider.GetRequiredService<IDriverAccounts>()
                .CreateAsync(words[0], string.Join(' ', words.Skip(1)), Language.Arabic, CancellationToken.None);
            await Console.Out.WriteLineAsync($"The driver {id} can sign in now.");
            return 0;
        }
        catch (AppException failure)
        {
            var fields = failure.Fields?.SelectMany(field => field.Value.Select(error => $" {field.Key}: {error.Message.English}")) ?? [];
            return await RefuseAsync($"{failure.Error.Title.English}.{string.Concat(fields)}");
        }
#pragma warning disable CA1031 // The process ends here, and the exit code tells the caller.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogDriverFailed(app.Logger, failure);
            return 1;
        }
    }

    private static async Task<int> RefuseAsync(string reason)
    {
        await Console.Error.WriteLineAsync(reason);
        return 1;
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "The migration failed")]
    private static partial void LogMigrationFailed(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Critical, Message = "The driver was not created")]
    private static partial void LogDriverFailed(ILogger logger, Exception failure);
}
