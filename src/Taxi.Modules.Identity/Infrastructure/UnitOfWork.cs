using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>One transaction of PostgreSQL per step.</summary>
internal sealed class UnitOfWork(IdentityDbContext context) : IUnitOfWork
{
    public async Task<T> RunAsync<T>(Turn? turn, Func<Task<Outcome<T>>> step, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (turn is not null)
        {
            // This lock ends with the transaction.
            var name = turn.Name;
            await context.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({name}, 0))", cancellationToken);
        }

        var outcome = await step();
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return outcome.Value;
    }
}
