namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// What the server keeps of a number after its account is gone: whether staff blocked it, and the messages that the limit
/// still counts. Nobody reads the number from it. It follows one person, so it is no record, and it stands in no log, no
/// event and no answer.
/// </summary>
internal sealed class NumberFingerprint
{
    /// <summary>After this time a row without a block says nothing any more, because no window of the limit is longer.</summary>
    public static readonly TimeSpan Life = TimeSpan.FromDays(1);

    /// <summary>A keyed hash of the number.</summary>
    public required byte[] Fingerprint { get; init; }

    public bool IsBlocked { get; private set; }

    /// <summary>When the messages went to the number that the limit counted at the deletion.</summary>
    public List<DateTimeOffset> SentAt { get; private set; } = [];

    /// <summary>The moment of the newest deletion. No other moment of the row is later.</summary>
    public DateTimeOffset DeletedAt { get; private set; }

    /// <summary>An account of the number was deleted. A block that stood before stays.</summary>
    /// <param name="wasBlocked">Whether staff had blocked the account.</param>
    /// <param name="sentAt">The messages that the limit counts at this moment, with the ones of a deletion before.</param>
    /// <param name="now">The moment of the deletion.</param>
    public void Keep(bool wasBlocked, IEnumerable<DateTimeOffset> sentAt, DateTimeOffset now)
    {
        IsBlocked |= wasBlocked;
        SentAt = [.. sentAt.Order()];
        DeletedAt = now;
    }
}
