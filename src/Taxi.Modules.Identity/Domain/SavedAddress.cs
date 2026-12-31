using Taxi.Shared.Primitives;

namespace Taxi.Modules.Identity.Domain;

/// <summary>What a saved address is for its rider (F-03 BR-8).</summary>
internal enum AddressType
{
    /// <summary>A rider has one at most.</summary>
    Home,

    /// <summary>A rider has one at most.</summary>
    Work,

    Other,
}

/// <summary>
/// A point that a rider keeps (F-03.2). It tells where a person lives, so it is no record: a record would write the place
/// into every log line that names it. The database removes it when its account is deleted.
/// </summary>
internal sealed class SavedAddress
{
    /// <summary>The most characters of a description.</summary>
    public const int LongestDescription = 100;

    public Guid RiderId { get; init; }

    /// <summary>The app made it. It belongs to its rider, and another rider may have the same one.</summary>
    public Guid Id { get; init; }

    public AddressType Type { get; private set; }

    public required GeoPoint Place { get; set; }

    /// <summary>The rider's own word for the address. It may be empty.</summary>
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset ChangedAt { get; private set; }

    public static SavedAddress Create(Guid riderId, Guid id, AddressType type, GeoPoint place, string description, DateTimeOffset now) => new()
    {
        RiderId = riderId,
        Id = id,
        Type = type,
        Place = place,
        Description = description,
        CreatedAt = now,
        ChangedAt = now,
    };

    /// <summary>Whether a rider has one address of a type at most.</summary>
    public static bool IsOnce(AddressType type) => type is AddressType.Home or AddressType.Work;

    /// <summary>The order in which a rider sees them: the home, the work, then the others, the newest first.</summary>
    public static IEnumerable<SavedAddress> InOrder(IEnumerable<SavedAddress> addresses) => addresses
        .OrderBy(address => address.Type)
        .ThenByDescending(address => address.CreatedAt)
        .ThenByDescending(address => address.Id);

    /// <summary>Takes what is given, and leaves the rest. The same change a second time changes nothing.</summary>
    public void Change(AddressType? type, GeoPoint? place, string? description, DateTimeOffset now)
    {
        var (newType, newPlace, newDescription) = (type ?? Type, place ?? Place, description ?? Description);
        if (newType != Type || newPlace != Place || newDescription != Description)
        {
            (Type, Place, Description, ChangedAt) = (newType, newPlace, newDescription, now);
        }
    }
}
