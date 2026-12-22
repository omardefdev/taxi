using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

internal enum StaffState
{
    Active,

    /// <summary>The account cannot sign in. It is never deleted, so the audit log keeps its owner (F-17 BR-9).</summary>
    Disabled,
}

/// <summary>
/// The account of a staff member, as other staff manage it. How its owner signs in is in
/// <see cref="StaffCredentials"/>, so an attempt to sign in does not change the version of this record.
/// </summary>
internal sealed class StaffAccount : IRowVersioned
{
    public Guid Id { get; init; }

    public required string UserName { get; init; }

    /// <summary>The user name in the form in which it is compared.</summary>
    public required string UserNameKey { get; init; }

    public required string Name { get; set; }

    public Language Language { get; private set; }

    public StaffState State { get; private set; }

    public List<StaffRole> Roles { get; } = [];

    public DateTimeOffset CreatedAt { get; init; }

    public long RowVersion { get; private set; }

    public bool IsAdministrator => Roles.Exists(role => role.HoldsEverything);

    public static StaffAccount Create(StaffUserName userName, PersonName name, Language language, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        UserName = userName.Value,
        UserNameKey = userName.Key,
        Name = name.Value,
        Language = language,
        State = StaffState.Active,
        CreatedAt = now,
    };

    public void Speak(Language language) => Language = language;

    public void Disable() => State = StaffState.Disabled;

    public void Enable() => State = StaffState.Active;
}
