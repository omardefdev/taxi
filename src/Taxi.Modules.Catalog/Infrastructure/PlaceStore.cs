using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>Keeps the places in the table <c>catalog.places</c>.</summary>
internal sealed class PlaceStore(CatalogDbContext context) : IPlaceStore
{
    public async Task<IReadOnlyList<Place>> ReadAsync(CancellationToken cancellationToken) =>
        await context.Places.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<T> ChangeAsync<T>(Func<PlaceTable, T> step, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // The limit counts all rows, and a new row could not be locked. A change is rare, so the others
        // wait for its end. Readers do not wait.
        await context.Database.ExecuteSqlRawAsync(
            "LOCK TABLE catalog.places IN SHARE ROW EXCLUSIVE MODE", cancellationToken);
        var table = new PlaceTable(await context.Places.ToListAsync(cancellationToken));
        var result = step(table);
        context.Places.AddRange(table.Added);
        context.Places.RemoveRange(table.Removed);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
