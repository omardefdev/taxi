using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>Finds an account by its number.</summary>
internal sealed class AccountSearch(IAccountStore accounts, ISettings settings) : IAccountSearch
{
    public async Task<Guid?> FindAsync(AccountKind kind, string? phone, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var number = TypedInput.Phone(phone, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        validation.ThrowIfAny();
        return await accounts.FindAsync(kind, number!, cancellationToken);
    }
}
