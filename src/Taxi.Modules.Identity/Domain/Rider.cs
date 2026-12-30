using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

internal enum RiderState
{
    /// <summary>The phone number is proved, and the registration is not done.</summary>
    Registering,

    Active,

    /// <summary>Staff stopped the rider from using the service. Whoever sets it also ends the sessions.</summary>
    Blocked,
}

/// <summary>
/// The account of a rider. The first correct code of a number in the rider app creates it. After its deletion the row
/// stays without the name and the number, because the trips and the financial records name it.
/// </summary>
internal sealed class Rider : IRowVersioned
{
    public Guid Id { get; init; }

    /// <summary>Null when the account is deleted, and only then.</summary>
    public required PhoneNumber? Phone { get; set; }

    /// <summary>Null until the rider has said it, and again when the account is deleted.</summary>
    public string? Name { get; private set; }

    public Language Language { get; private set; }

    public RiderState State { get; private set; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the rider deleted the account.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long RowVersion { get; private set; }

    public static Rider Create(PhoneNumber phone, Language language, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Phone = phone,
        Language = language,
        State = RiderState.Registering,
        CreatedAt = now,
    };

    /// <summary>Finishes the registration. Returns false, and changes nothing, when it was done before.</summary>
    public bool Register(PersonName name)
    {
        if (State != RiderState.Registering)
        {
            return false;
        }

        Name = name.Value;
        State = RiderState.Active;
        return true;
    }

    public void Rename(PersonName name) => Name = name.Value;

    public void Speak(Language language) => Language = language;

    /// <summary>
    /// Takes the name and the number away. The identifier, the language and the state stay. Whoever calls it also ends the
    /// sessions and removes the codes. There is no way back.
    /// </summary>
    public void Delete(DateTimeOffset now)
    {
        Name = null;
        Phone = null;
        DeletedAt = now;
    }
}
