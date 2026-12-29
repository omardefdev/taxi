using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// A trip code (C-05). Every acceptance makes one, and so does a staff member who issues a new one. It is no record, and
/// it does not hold the digits: they stand encrypted, and <c>ICodeSeal</c> opens them.
/// </summary>
internal sealed class TripCode
{
    private TripCode()
    {
    }

    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    /// <summary>
    /// It grows in the order in which the codes were chosen, because they are chosen one after the other. So whoever knows
    /// the codes up to a number has to read only the ones after it.
    /// </summary>
    public long Number { get; private set; }

    /// <summary>The digits, encrypted for this trip. Null as soon as the trip has ended.</summary>
    public string? Sealed { get; private set; }

    /// <summary>So many wrong codes the driver may still type. 0 says that the code is locked.</summary>
    public required int AttemptsLeft { get; init; }

    /// <summary>The acceptance, or the act of the staff member.</summary>
    public required DateTimeOffset MadeAt { get; init; }

    /// <summary>The staff member who issued it, or null for the code of an acceptance.</summary>
    public Guid? IssuedBy { get; init; }

    /// <summary>From this moment on it opens nothing.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    public TripCodeSms Sms { get; private set; }

    /// <summary>When a server took the SMS, and later when its result came.</summary>
    public DateTimeOffset? SmsAt { get; private set; }

    /// <summary>A code that counts from now on, and whose SMS waits.</summary>
    /// <param name="trip">The trip, with its driver.</param>
    /// <param name="sealedDigits">The encrypted digits.</param>
    /// <param name="now">The moment of the act.</param>
    /// <param name="issuedBy">The staff member, when one issues it.</param>
    public static TripCode Make(Trip trip, string sealedDigits, DateTimeOffset now, Guid? issuedBy) => new()
    {
        Id = Guid.CreateVersion7(now),
        TripId = trip.Id,
        Sealed = sealedDigits,
        AttemptsLeft = trip.CodeMostAttempts,
        MadeAt = now,
        IssuedBy = issuedBy,
        Sms = TripCodeSms.Waiting,
    };

    /// <summary>
    /// What a driver typed as the digits of a code, in both forms and without spaces around them. Null for a text that can
    /// be no code of this length.
    /// </summary>
    public static string? Read(string typed, int length)
    {
        var digits = Digits.ToWestern(typed).Trim();
        return digits.Length == length && digits.All(char.IsAsciiDigit) ? digits : null;
    }
}
