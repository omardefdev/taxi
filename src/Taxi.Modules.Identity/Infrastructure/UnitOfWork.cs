using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>One transaction of PostgreSQL per step.</summary>
internal sealed class UnitOfWork(IdentityDbContext context) : IUnitOfWork
{
    public async Task<T> RunAsync<T>(PhoneNumber? phone, Func<Task<Outcome<T>>> step, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (phone is not null)
        {
            // A number without a row has nothing that could be locked. This lock ends with the transaction.
            var name = "identity.phone " + phone.Value;
            await context.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({name}, 0))", cancellationToken);
        }

        var outcome = await step();
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return outcome.Value;
    }
}
