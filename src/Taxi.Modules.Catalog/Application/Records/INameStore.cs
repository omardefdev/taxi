using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Where the records of a kind with names are kept.</summary>
internal interface INameStore<TRecord> : IRecordStore<TRecord>
    where TRecord : NamedRecord
{
    /// <summary>Whether another record of the kind has one of the two names, each in its language.</summary>
    Task<bool> IsNameTakenAsync(TRecord record, CancellationToken cancellationToken);
}

/// <summary>The rule of the names.</summary>
internal static class NameRule
{
    /// <summary>Refuses a record when another one of its kind has its name.</summary>
    public static async Task RefuseTakenNameAsync<TRecord>(this INameStore<TRecord> store, TRecord record, CancellationToken cancellationToken)
        where TRecord : NamedRecord
    {
        if (await store.IsNameTakenAsync(record, cancellationToken))
        {
            throw new AppException(CatalogErrors.NameTaken);
        }
    }
}
