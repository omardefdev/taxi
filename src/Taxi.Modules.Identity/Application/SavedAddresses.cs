using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>Keeps the saved addresses. No log, no event and no audit entry has one.</summary>
internal interface ISavedAddressStore
{
    /// <summary>All addresses of a rider, in no order.</summary>
    Task<IReadOnlyList<SavedAddress>> ListAsync(Guid riderId, CancellationToken cancellationToken);

    void Add(SavedAddress address);

    void Remove(SavedAddress address);
}

/// <summary>What the caller wants of an address. What is null stays as it is. It is no record, because it has a place.</summary>
internal sealed class AddressWish
{
    public AddressType? Type { get; init; }

    public GeoPoint? Place { get; init; }

    public string? Description { get; init; }
}

/// <summary>
/// The saved addresses of a rider (F-03.2). Only their owner reaches them (BR-11), and an identifier of somebody else is
/// one that does not exist. Every change holds the row of the account, so the changes of one rider come one after the
/// other, and none comes after the deletion of the account.
/// </summary>
internal sealed class SavedAddresses(
    IUnitOfWork work, IAccountStore accounts, ISavedAddressStore addresses, ISettings settings, TimeProvider clock)
{
    public async Task<IReadOnlyList<SavedAddress>> ListAsync(Caller caller, CancellationToken cancellationToken) =>
        [.. SavedAddress.InOrder(await addresses.ListAsync(caller.AccountId, cancellationToken))];

    /// <summary>
    /// Keeps a new address. The app makes the identifier and sends the same one with every repeat, so an identifier that the
    /// rider has already changes nothing and answers with the address as it stands.
    /// </summary>
    public async Task<SavedAddress> SaveAsync(
        Caller caller, Guid id, AddressType type, GeoPoint place, string? description, CancellationToken cancellationToken)
    {
        var validation = new Validation().Require(id != Guid.Empty, "id", FieldError.Required);
        var words = Read(description, validation);
        validation.ThrowIfAny();
        var most = await settings.GetAsync(AddressSettings.Most, cancellationToken);
        return await ChangeAsync(
            caller,
            kept =>
            {
                if (kept.FirstOrDefault(address => address.Id == id) is { } known)
                {
                    return known;
                }

                RefuseSecond(type, kept);
                if (kept.Count >= most)
                {
                    throw IdentityErrors.AddressLimitOf(most);
                }

                var address = SavedAddress.Create(caller.AccountId, id, type, place, words ?? "", clock.GetUtcNow());
                addresses.Add(address);
                return address;
            },
            cancellationToken);
    }

    /// <summary>Changes what is given and leaves the rest. An address that changes keeps its identifier.</summary>
    public async Task<SavedAddress> ChangeAsync(Caller caller, Guid id, AddressWish wish, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var words = Read(wish.Description, validation);
        validation.ThrowIfAny();
        return await ChangeAsync(
            caller,
            kept =>
            {
                var address = Find(id, kept);
                if (wish.Type is { } type)
                {
                    RefuseSecond(type, kept.Where(other => other.Id != id));
                }

                address.Change(wish.Type, wish.Place, words, clock.GetUtcNow());
                return address;
            },
            cancellationToken);
    }

    public Task DeleteAsync(Caller caller, Guid id, CancellationToken cancellationToken) => ChangeAsync(
        caller,
        kept =>
        {
            var address = Find(id, kept);
            addresses.Remove(address);
            return address;
        },
        cancellationToken);

    private Task<SavedAddress> ChangeAsync(
        Caller caller, Func<IReadOnlyList<SavedAddress>, SavedAddress> change, CancellationToken cancellationToken) => work.RunAsync<SavedAddress>(
        null,
        async () =>
        {
            var rider = await accounts.LockRiderAsync(caller.AccountId, cancellationToken);
            // Another request can have deleted the account since this one was let in. Its session has ended with it.
            return rider.DeletedAt is null
                ? change(await addresses.ListAsync(rider.Id, cancellationToken))
                : throw new AppException(IdentityErrors.SessionExpired);
        },
        cancellationToken);

    private static SavedAddress Find(Guid id, IReadOnlyList<SavedAddress> kept) =>
        kept.FirstOrDefault(address => address.Id == id) ?? throw new AppException(CommonErrors.NotFound);

    /// <summary>A rider has one home and one work at most (BR-8).</summary>
    private static void RefuseSecond(AddressType type, IEnumerable<SavedAddress> others)
    {
        if (SavedAddress.IsOnce(type) && others.Any(address => address.Type == type))
        {
            throw new AppException(IdentityErrors.AddressTypeTaken);
        }
    }

    /// <summary>One line without spaces around it. A line break inside is refused, and no space takes its place. Null when nothing was given.</summary>
    private static string? Read(string? description, Validation validation)
    {
        if (description is null)
        {
            return null;
        }

        var line = PlaceName.Clean(description);
        validation.Require(PlaceName.IsPlainText(description.Trim()), "description", FieldError.Malformed)
            .Require(line.Length <= SavedAddress.LongestDescription, "description", FieldError.OutOfRange(0, SavedAddress.LongestDescription));
        return line;
    }
}
