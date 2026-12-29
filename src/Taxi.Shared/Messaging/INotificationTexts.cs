using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Messaging;

/// <summary>
/// The texts of the notifications, which staff change on a page of the panel (PLAN-19 section 3.14). Each method needs
/// <c>perm.messaging.template.manage</c>, and each change writes an entry into the audit log. The code knows the kinds:
/// nobody adds one or takes one away.
/// </summary>
public interface INotificationTexts
{
    /// <summary>Every kind, in the order of docs/spec/07-notifications.md.</summary>
    Task<IReadOnlyList<NotificationTextView>> ListAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>One kind. <c>common.not_found</c> when the code does not know it.</summary>
    Task<NotificationTextView> GetAsync(Actor actor, string kind, CancellationToken cancellationToken);

    /// <summary>
    /// Changes both texts of a kind. The next notification has them, and one that exists keeps its own. A text that is
    /// the default is stored as none, so a later default counts for it. Fails with <c>common.version_conflict</c> when
    /// somebody changed the kind since it was read.
    /// </summary>
    Task ChangeAsync(Actor actor, string kind, NotificationTextForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Goes back to the default of both texts.</summary>
    Task ResetAsync(Actor actor, string kind, long rowVersion, CancellationToken cancellationToken);
}

/// <summary>Who reads a notification.</summary>
public enum NotificationReader
{
    /// <summary>Whoever holds the phone with this number. He may have no account yet.</summary>
    NumberOwner,

    Rider,

    Driver,

    /// <summary>Staff with <c>perm.dispatch.trip.assign</c>.</summary>
    DispatchStaff,
}

/// <summary>The ways of a kind, in their order.</summary>
[Flags]
public enum NotificationWays
{
    None = 0,

    /// <summary>The realtime channel.</summary>
    Channel = 1,

    /// <summary>A push on the phone.</summary>
    Push = 2,

    /// <summary>An SMS at once, for a code alone.</summary>
    Sms = 4,
}

/// <summary>What a person writes as the two texts of a kind.</summary>
public sealed class NotificationTextForm
{
    /// <summary>The most characters of a text as it is written, with its braces and brackets.</summary>
    public const int Longest = 200;

    public string? Arabic { get; init; }

    public string? English { get; init; }
}

/// <summary>One kind with its texts, for the page of staff.</summary>
public sealed class NotificationTextView
{
    /// <summary>The key of the kind, for example <c>ntf.trip_accepted_rider</c>.</summary>
    public required string Kind { get; init; }

    /// <summary>What begins it, as a sentence.</summary>
    public required LocalizedText Event { get; init; }

    public required NotificationReader Reader { get; init; }

    public required NotificationWays Ways { get; init; }

    /// <summary>Whether it stands in the list of its person.</summary>
    public required bool IsListed { get; init; }

    public required IReadOnlyList<NotificationValue> Values { get; init; }

    public required TextOfKind Arabic { get; init; }

    public required TextOfKind English { get; init; }

    /// <summary>The version for the next change. 0 while nobody changed the kind.</summary>
    public required long RowVersion { get; init; }

    /// <summary>Whether staff wrote one of the two texts.</summary>
    public bool IsChanged => Arabic.IsOfStaff || English.IsOfStaff;

    /// <summary>Whether a text of staff does not count any more.</summary>
    public bool IsPassedOver => Arabic.PassedOver is not null || English.PassedOver is not null;

    public TextOfKind In(Language language) => language == Language.English ? English : Arabic;
}

/// <summary>A value that a text can hold.</summary>
/// <param name="Name">What stands in the braces.</param>
/// <param name="CanBeMissing">Whether the server may not know it. Then it stands inside square brackets, or not at all.</param>
/// <param name="Example">An example.</param>
public sealed record NotificationValue(string Name, bool CanBeMissing, LocalizedText Example);

/// <summary>One text of a kind, and how it looks with the examples of its values.</summary>
public sealed class TextOfKind
{
    /// <summary>What staff wrote, or the default.</summary>
    public required string Written { get; init; }

    public required string Default { get; init; }

    /// <summary>What counts: what staff wrote, or the default when that is refused.</summary>
    public required string Counting { get; init; }

    public required bool IsOfStaff { get; init; }

    /// <summary>Why the text of staff does not count any more, or null. A new version of the system can do that.</summary>
    public required FieldError? PassedOver { get; init; }

    public required string Example { get; init; }

    /// <summary>The example as a push, which names nobody, or null for a kind without one.</summary>
    public required string? ExampleOfPush { get; init; }

    /// <summary>How many SMS the example needs.</summary>
    public required int Sms { get; init; }
}
