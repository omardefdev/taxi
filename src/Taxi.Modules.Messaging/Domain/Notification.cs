using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>What became of the second step of a notification (PLAN-19 section 3.4). One without a second step has none of them.</summary>
internal enum PushState
{
    /// <summary>Nobody has received the notification yet, and its push has not gone out.</summary>
    Waiting,

    /// <summary>An app was faster, so no push was needed.</summary>
    Received,

    /// <summary>A push service took it for at least one phone.</summary>
    Taken,

    /// <summary>Push is switched off, or no phone of the person has a push token.</summary>
    Impossible,

    /// <summary>No push service took it before its end.</summary>
    Failed,
}

/// <summary>
/// One notification for one person, with what became of its steps. An offer has a row too, which waits for its push and
/// stands in no list. It is no record, because its texts say what a person does.
/// </summary>
internal sealed class Notification
{
    public Guid Id { get; init; }

    public AccountKind AccountKind { get; init; }

    public Guid AccountId { get; init; }

    /// <summary>The key of its row in docs/spec/07-notifications.md.</summary>
    public string Kind { get; init; } = "";

    /// <summary>What began it. An event makes one notification of a kind for a person, also when it comes twice.</summary>
    public Guid EventId { get; init; }

    public Guid? TripId { get; init; }

    public Guid? OfferId { get; init; }

    /// <summary>Whether it stands in the list of its person.</summary>
    public bool IsListed { get; init; }

    public string TextArabic { get; init; } = "";

    public string TextEnglish { get; init; } = "";

    /// <summary>The text of the push, when the one of the list names a person. A push names nobody (PLAN-19 section 3.8).</summary>
    public string? PushArabic { get; init; }

    public string? PushEnglish { get; init; }

    /// <summary>The moment of its event.</summary>
    public DateTimeOffset OccurredAt { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When an app of the person read it from the server for the first time.</summary>
    public DateTimeOffset? ReceivedAt { get; private set; }

    /// <summary>When the person saw it in his list.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public PushState? PushState { get; private set; }

    /// <summary>When the round looks at it next, or null when nothing is left to do.</summary>
    public DateTimeOffset? DueAt { get; private set; }

    /// <summary>After this moment nobody tries to push it. For an offer it is the deadline.</summary>
    public DateTimeOffset? PushEndsAt { get; init; }

    /// <summary>How often the push services were asked, with a result that was noted.</summary>
    public int Tries { get; private set; }

    /// <summary>The devices that need no other try: their push was taken, or cannot be.</summary>
    public IReadOnlyList<Guid> DoneDevices { get; private set; } = [];

    /// <summary>When it was given to the provider of SMS. It is noted before, so a second one never goes out.</summary>
    public DateTimeOffset? SmsAt { get; private set; }

    public bool HasEnded(DateTimeOffset now) => now >= PushEndsAt;

    public LocalizedText Text => new(TextArabic, TextEnglish);

    public LocalizedText PushText => new(PushArabic ?? TextArabic, PushEnglish ?? TextEnglish);

    /// <summary>The second step waits until a moment.</summary>
    public Notification WaitForPush(DateTimeOffset due)
    {
        PushState = Domain.PushState.Waiting;
        DueAt = due;
        return this;
    }

    /// <summary>An app of the person has it. What a push service took before stays taken.</summary>
    public void Receive(DateTimeOffset now)
    {
        ReceivedAt ??= now;
        End(Domain.PushState.Received);
    }

    /// <summary>Nothing was tried, because somebody could not answer. The next look comes soon.</summary>
    public void LookAgain(DateTimeOffset moment)
    {
        if (DueAt is not null)
        {
            DueAt = moment;
        }
    }

    /// <summary>The push services were asked.</summary>
    /// <param name="wasTaken">Whether one of them took it for a phone.</param>
    /// <param name="done">The devices that need no other try.</param>
    /// <param name="next">When the other devices are tried again, or null when nobody tries again.</param>
    /// <param name="otherwise">What became of it when nobody took it and nobody tries again.</param>
    public void Note(bool wasTaken, IReadOnlyCollection<Guid> done, DateTimeOffset? next, PushState otherwise)
    {
        Tries++;
        DoneDevices = [.. DoneDevices.Union(done)];
        if (wasTaken)
        {
            // Also when an app was faster meanwhile: the push is on its way.
            PushState = Domain.PushState.Taken;
        }

        if (next is null)
        {
            End(otherwise);
        }
        else if (DueAt is not null)
        {
            DueAt = next;
        }
    }

    /// <summary>Nothing more happens. A result that is there already stays.</summary>
    public void End(PushState state)
    {
        PushState = PushState == Domain.PushState.Waiting ? state : PushState;
        DueAt = null;
    }

    /// <summary>The third step. It ends the second one, so no push is tried any more.</summary>
    /// <returns>Whether an SMS may go out now.</returns>
    public bool TakeSms(DateTimeOffset now)
    {
        if (SmsAt is not null || ReceivedAt is not null || PushState == Domain.PushState.Taken)
        {
            return false;
        }

        SmsAt = now;
        End(Domain.PushState.Failed);
        return true;
    }
}

/// <summary>What staff wrote in place of the texts of a kind. A language without a text of theirs has the default.</summary>
internal sealed class NotificationText : Taxi.Shared.Primitives.IRowVersioned
{
    /// <summary>The key of the kind.</summary>
    public string Kind { get; init; } = "";

    public string? Arabic { get; set; }

    public string? English { get; set; }

    public long RowVersion { get; private set; }

    public string? In(Language language) => language == Language.English ? English : Arabic;
}
