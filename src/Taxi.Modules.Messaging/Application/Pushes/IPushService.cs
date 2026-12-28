using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Application.Pushes;

/// <summary>Who brings a push to a phone (PLAN-19 section 3.10). One is chosen at the start of the server.</summary>
internal interface IPushService
{
    /// <summary>Whether there is one. A server without a push service works, and sends no push.</summary>
    bool IsThere { get; }

    /// <summary>
    /// Hands one push over for one phone. It never throws because of the service: each of its answers is one of the results.
    /// </summary>
    Task<PushAnswer> HandOverAsync(PushMessage push, PushAddress address, CancellationToken cancellationToken);
}

/// <summary>What a push service says (PLAN-19 section 3.8).</summary>
internal enum PushResult
{
    /// <summary>It took the push.</summary>
    Taken,

    /// <summary>The app is gone from this phone, or belongs to another project.</summary>
    Gone,

    /// <summary>It is busy, or gives no answer. A later try can work.</summary>
    Busy,

    /// <summary>It refuses our key or the message. Another try would end in the same way.</summary>
    Refused,
}

/// <param name="Result">What the service says.</param>
/// <param name="Pause">With <see cref="PushResult.Busy"/>: the shortest pause that the service asks for, or null.</param>
internal readonly record struct PushAnswer(PushResult Result, TimeSpan? Pause = null);

/// <summary>
/// One push. It names no person and holds no phone number, no place and no code: it passes through a service outside
/// Syria, and a locked phone shows it to everybody. It is no record, because its text says what a person does.
/// </summary>
internal sealed class PushMessage
{
    /// <summary>The channel of Android for everything but an offer. PLAN-26 and PLAN-28 make both in the apps.</summary>
    public const string Messages = "messages";

    /// <summary>The channel of Android for an offer, which hurries.</summary>
    public const string Offers = "offers";

    public required Guid NotificationId { get; init; }

    /// <summary>The key of the kind. An app that does not know it shows the text.</summary>
    public required string Kind { get; init; }

    /// <summary>For which app it is. No push holds it.</summary>
    public required AccountKind Reader { get; init; }

    /// <summary>In the language of the account.</summary>
    public required string Text { get; init; }

    /// <summary>The trip that a tap opens, or null.</summary>
    public required Guid? TripId { get; init; }

    /// <summary>The offer that a tap opens, or null.</summary>
    public required Guid? OfferId { get; init; }

    /// <summary>After this moment nobody delivers it. For an offer it is the deadline.</summary>
    public required DateTimeOffset EndsAt { get; init; }

    public string Channel => OfferId is null ? Messages : Offers;

    /// <summary>
    /// Its name on the phone. A newer push with the same name takes the place of the older one, so the same push twice is
    /// one, and a trip has one push at a time.
    /// </summary>
    public string Name => OfferId is { } offer ? $"offer-{offer}" : TripId is { } trip ? $"trip-{trip}" : Kind;
}
