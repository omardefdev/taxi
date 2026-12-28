using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>Tells the module Messaging how it reaches the person of an account.</summary>
internal sealed class AccountContacts(IAccountStore accounts, IPushTokenStore tokens, TimeProvider clock) : IAccountContacts
{
    public Task<AccountContact?> FindAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
        accounts.FindContactAsync(kind, accountId, cancellationToken);

    public Task<IReadOnlyList<PushAddress>> ListPushAddressesAsync(
        AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
        tokens.ListLiveAsync(kind, accountId, clock.GetUtcNow(), cancellationToken);

    public Task ForgetAsync(PushAddress address, CancellationToken cancellationToken) => tokens.ForgetAsync(address, cancellationToken);
}
