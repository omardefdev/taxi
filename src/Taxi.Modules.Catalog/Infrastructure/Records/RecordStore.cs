using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the records of one kind in their table, and runs every change of the catalog one after the other.</summary>
/// <typeparam name="TStored">
/// The record. It has another name than in the interface, because the tool of ARCH-4 tells two type
/// parameters apart by their name alone, and would see the interface use this class.
/// </typeparam>
internal abstract class RecordStore<TStored>(CatalogDbContext context) : IRecordStore<TStored>
    where TStored : CatalogRecord
{
    /// <summary>
    /// The one lock of the catalog. A rule can join two tables, and a row that does not exist yet cannot be
    /// locked, so all changes share it. It ends with its transaction. Readers never wait.
    /// </summary>
    internal const string Lock = "SELECT pg_advisory_xact_lock(hashtextextended('catalog.records', 0))";

    protected CatalogDbContext Context { get; } = context;

    /// <summary>The rows, only to read.</summary>
    protected IQueryable<TStored> Rows => Context.Set<TStored>().AsNoTracking();

    public async Task<T> ChangeAsync<T>(Func<Task<T>> step, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(cancellationToken);
            await Context.Database.ExecuteSqlRawAsync(Lock, cancellationToken);
            var result = await step();
            await Context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            // A refused change must not be saved by the next one, and a page that shows the refusal reads again.
            Context.ChangeTracker.Clear();
        }
    }

    public virtual Task<TStored?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Context.Set<TStored>().SingleOrDefaultAsync(record => record.Id == id, cancellationToken);

    public void Add(TStored record) => Context.Add(record);

    public void Remove(TStored record) => Context.Remove(record);

    /// <summary>The order of a list that staff look through. Between two records of one moment the identifier decides.</summary>
    protected static IQueryable<TStored> NewestFirst(IQueryable<TStored> records) =>
        records.OrderByDescending(record => record.CreatedAt).ThenByDescending(record => record.Id);

    /// <summary>One page of a question.</summary>
    /// <param name="matching">The records that match, in the order of the list.</param>
    /// <param name="page">The wanted page.</param>
    /// <param name="read">Makes the rows of the page from its records.</param>
    /// <param name="cancellationToken">Ends the question.</param>
    protected Task<ListPage<TRow>> ReadAsync<TRow>(
        IQueryable<TStored> matching, PageRequest page, Func<IQueryable<TStored>, IQueryable<TRow>> read, CancellationToken cancellationToken) =>
        ListPages.ReadAsync<TRow>(
            page,
            () => matching.CountAsync(cancellationToken),
            () => Rows.AnyAsync(cancellationToken),
            async (skipped, taken) => await read(matching.Skip(skipped).Take(taken)).ToListAsync(cancellationToken));
}
