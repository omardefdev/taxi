namespace Taxi.Shared.Trips;

/// <summary>What became of the SMS with a trip code (PLAN-20 section 3.4). There is one for each code, and nobody tries again.</summary>
public enum TripCodeSms
{
    /// <summary>It goes out next.</summary>
    Waiting,

    /// <summary>A server hands it over. When that server stopped in the middle, it stays so, and nobody knows.</summary>
    Sending,

    /// <summary>A provider took it.</summary>
    Taken,

    /// <summary>None goes out: the setting does not name the kind, the code ended first, or nobody can read it.</summary>
    Impossible,

    /// <summary>The provider failed or did not answer in time.</summary>
    Failed,
}

/// <summary>
/// The trip code as staff see it. It is no record, because a record would write the code into every text that names it.
/// Show it to the staff member who asked for it, and to nobody else.
/// </summary>
public sealed class StaffTripCode
{
    /// <summary>The digits, or null when the trip has no code that can be read. A new one helps then.</summary>
    public required string? Code { get; init; }

    /// <summary>When the code was made, or null without one.</summary>
    public required DateTimeOffset? MadeAt { get; init; }

    /// <summary>How many wrong codes the driver may still type. 0 says that the code is locked.</summary>
    public required int AttemptsLeft { get; init; }

    /// <summary>What became of its SMS, or null without a code.</summary>
    public required TripCodeSms? Sms { get; init; }
}
