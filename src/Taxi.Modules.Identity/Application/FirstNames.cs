using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>Answers with the first names of accounts, as they are now. The whole name does not leave this module.</summary>
internal sealed class FirstNames(IAccountStore store) : IFirstNames
{
    public async Task<IReadOnlyDictionary<Guid, string>> FindAsync(
        AccountKind kind, IReadOnlyCollection<Guid> accounts, CancellationToken cancellationToken) =>
        (await store.FindNamesAsync(kind, accounts, cancellationToken))
            .ToDictionary(account => account.Key, account => FirstName.Of(account.Value));
}
