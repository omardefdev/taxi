using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the saved addresses in <c>identity.saved_addresses</c>.</summary>
internal sealed class SavedAddressStore(IdentityDbContext context) : ISavedAddressStore
{
    public async Task<IReadOnlyList<SavedAddress>> ListAsync(Guid riderId, CancellationToken cancellationToken) =>
        await context.SavedAddresses.Where(address => address.RiderId == riderId).ToListAsync(cancellationToken);

    public void Add(SavedAddress address) => context.SavedAddresses.Add(address);

    public void Remove(SavedAddress address) => context.SavedAddresses.Remove(address);
}
