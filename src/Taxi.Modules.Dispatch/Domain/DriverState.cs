using Taxi.Shared.Dispatch;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Dispatch.Domain;

/// <summary>What a round learned of the presence of a driver.</summary>
internal enum PresenceNews
{
    None,

    /// <summary>The driver is present, for the first time since he went online or again.</summary>
    Began,

    /// <summary>A driver whom a round saw present is silent.</summary>
    Ended,
}

/// <summary>
/// The wish of one driver to get offers (PLAN-17 section 3.10), and what the rounds saw of his presence. It is made
/// when he goes online for the first time.
/// </summary>
internal sealed class DriverState : IRowVersioned
{
    /// <summary>The account of the driver. It has one row.</summary>
    public required Guid DriverId { get; init; }

    public DriverWish Wish { get; private set; }

    /// <summary>The last change of the wish.</summary>
    public DateTimeOffset WishSince { get; private set; }

    /// <summary>The session that said last that the driver is online. Its end ends the wish.</summary>
    public Guid? SessionId { get; private set; }

    /// <summary>Why the driver goes offline when the trip leaves him, or null when nothing waits.</summary>
    public WishReason? OfflineAfterTrip { get; private set; }

    /// <summary>Whether a round saw the driver present since he went online.</summary>
    public bool WasPresent { get; private set; }

    /// <summary>When a round saw that his presence had ended, until it is back.</summary>
    public DateTimeOffset? PresenceEndedAt { get; private set; }

    /// <inheritdoc />
    public long RowVersion { get; private set; }

    /// <summary>The driver wants offers. It takes back an offline that waits.</summary>
    /// <returns>The change to keep, or null when the driver was online.</returns>
    public WishChange? GoOnline(Guid session, DateTimeOffset now)
    {
        (SessionId, OfflineAfterTrip) = (session, null);
        return Wish == DriverWish.Online ? null : Turn(DriverWish.Online, WishReason.DriverAsked, now);
    }

    /// <summary>The driver wants no offers, at once or after the trip that he holds (F-06 BR-9).</summary>
    /// <returns>The change to keep, or null when the driver was offline or has to wait.</returns>
    public WishChange? GoOffline(WishReason reason, bool holdsTrip, DateTimeOffset now)
    {
        if (Wish == DriverWish.Offline)
        {
            return null;
        }

        if (holdsTrip)
        {
            OfflineAfterTrip ??= reason;
            return null;
        }

        var waited = OfflineAfterTrip;
        (SessionId, OfflineAfterTrip) = (null, null);
        return Turn(DriverWish.Offline, waited ?? reason, now, afterTrip: waited is not null);
    }

    /// <summary>No trip is with the driver any more.</summary>
    public WishChange? LeaveTrip(DateTimeOffset now) =>
        OfflineAfterTrip is { } reason ? GoOffline(reason, holdsTrip: false, now) : null;

    /// <summary>
    /// Whether the driver is present for this module. Who is online has to prove it since then: a place from before
    /// says nothing of a phone that sends none.
    /// </summary>
    public bool IsPresent(DriverPresence? presence) =>
        presence is { IsPresent: true } && (Wish == DriverWish.Offline || presence.NewestAt >= WishSince);

    /// <summary>
    /// Notes what a round learned. Only a driver who was seen present can fall silent, and only a point that is too old
    /// proves it (PLAN-17 section 3.11).
    /// </summary>
    public PresenceNews See(DriverPresence? presence, DateTimeOffset now)
    {
        if (Wish == DriverWish.Offline || presence is null)
        {
            return PresenceNews.None;
        }

        var isSilent = !WasPresent || PresenceEndedAt is not null;
        if (IsPresent(presence))
        {
            (WasPresent, PresenceEndedAt) = (true, null);
            return isSilent ? PresenceNews.Began : PresenceNews.None;
        }

        if (isSilent)
        {
            return PresenceNews.None;
        }

        PresenceEndedAt = now;
        return PresenceNews.Ended;
    }

    private WishChange Turn(DriverWish wish, WishReason reason, DateTimeOffset now, bool afterTrip = false)
    {
        (Wish, WishSince, WasPresent, PresenceEndedAt) = (wish, now, false, null);
        return new() { Id = Guid.CreateVersion7(now), DriverId = DriverId, At = now, Wish = wish, Reason = reason, AfterTrip = afterTrip };
    }
}
