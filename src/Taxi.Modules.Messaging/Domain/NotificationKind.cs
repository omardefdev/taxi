using System.Collections.Frozen;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>
/// One kind of notification, as its row in docs/spec/07-notifications.md: who reads it, on which ways it goes,
/// its two texts and the values in them (PLAN-19 section 3.1).
/// </summary>
internal sealed class NotificationKind
{
    /// <summary>The key of the row, for example <c>ntf.trip_accepted_rider</c>.</summary>
    public required string Key { get; init; }

    public required NotificationReader Reader { get; init; }

    public required NotificationWays Ways { get; init; }

    /// <summary>Whether it stands in the list of its person.</summary>
    public required bool IsListed { get; init; }

    /// <summary>What begins it, as a sentence for staff.</summary>
    public required LocalizedText Event { get; init; }

    /// <summary>The texts that count while staff have written none.</summary>
    public required LocalizedText Default { get; init; }

    public IReadOnlyList<TextValue> Values { get; init; } = [];

    public bool GoesByPush => Ways.HasFlag(NotificationWays.Push);

    /// <summary>
    /// Whether <c>cfg.messaging.sms_events</c> may name it for an SMS as the third step (PLAN-19 section 3.12).
    /// A code goes out by SMS at once, and has no third step.
    /// </summary>
    public bool MayFollowBySms => IsListed && GoesByPush;

    /// <summary>For the examples on the page of the texts.</summary>
    public IReadOnlyDictionary<string, LocalizedText> ExampleValues => _examples ??= Take(value => value.Example);

    /// <summary>For the number of SMS that a text needs at most.</summary>
    public IReadOnlyDictionary<string, LocalizedText> LongestValues => _longest ??= Take(value => value.Longest);

    /// <summary>The values without those that say who somebody is, for a push.</summary>
    public IReadOnlyDictionary<string, LocalizedText> WithoutPerson(IReadOnlyDictionary<string, LocalizedText> values) =>
        values.Where(value => !Values.Any(known => known.NamesPerson && known.Name == value.Key)).ToDictionary(StringComparer.Ordinal);

    private FrozenDictionary<string, LocalizedText>? _examples;
    private FrozenDictionary<string, LocalizedText>? _longest;

    private FrozenDictionary<string, LocalizedText> Take(Func<TextValue, LocalizedText> read) =>
        Values.ToFrozenDictionary(value => value.Name, read, StringComparer.Ordinal);
}

/// <summary>A value that the server fills into a text.</summary>
/// <param name="Name">What stands in the braces.</param>
/// <param name="CanBeMissing">Whether the server may not know it. Then it stands inside square brackets, or not at all.</param>
/// <param name="NamesPerson">Whether it says who somebody is. No push holds it (PLAN-19 section 3.8).</param>
/// <param name="Example">What the page of the texts shows in its place.</param>
/// <param name="Longest">The longest one that the server fills in.</param>
internal sealed record TextValue(string Name, bool CanBeMissing, bool NamesPerson, LocalizedText Example, LocalizedText Longest);
