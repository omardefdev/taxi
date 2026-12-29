using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Taxi.Persistence;

/// <summary>Applies the pending migrations of every module that registered a context.</summary>
public sealed partial class DatabaseMigrator(
    IServiceScopeFactory scopes,
    IEnumerable<ModuleContext> contexts,
    ILogger<DatabaseMigrator> logger)
{
    /// <summary>Counts what the database lacks, of all modules together. It changes nothing.</summary>
    public async Task<int> CountPendingAsync(CancellationToken cancellationToken)
    {
        var pending = 0;
        foreach (var registered in contexts)
        {
            await using var scope = scopes.CreateAsyncScope();
            var context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(registered.ContextType);
            pending += (await context.Database.GetPendingMigrationsAsync(cancellationToken)).Count();
        }

        return pending;
    }

    /// <summary>One module after the other. A run without pending migrations changes nothing.</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        foreach (var registered in contexts)
        {
            await using var scope = scopes.CreateAsyncScope();
            var context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(registered.ContextType);
            // Without the table, EF Core writes an error into the log before it creates it.
            await context.GetService<IHistoryRepository>().CreateIfNotExistsAsync(cancellationToken);
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).Count();
            await context.Database.MigrateAsync(cancellationToken);
            LogMigrated(logger, context.Schema, pending);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Schema {Schema}: {Count} migrations applied")]
    private static partial void LogMigrated(ILogger logger, string schema, int count);
}
