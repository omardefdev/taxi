using Taxi.Shared.Primitives;

namespace Taxi.Shared.Maps;

/// <summary>
/// One place of a trace that is matched to the roads. It is no record, because a record would write its place into every
/// log line that names it.
/// </summary>
public sealed class TracePlace
{
    public required GeoPoint Place { get; init; }

    /// <summary>When the vehicle was there. Only the time between two places matters, so any clock is right.</summary>
    public required DateTimeOffset Moment { get; init; }

    /// <summary>The vehicle was within this distance of the place.</summary>
    public required int AccuracyMetres { get; init; }

    /// <summary>
    /// Whether nobody knows the way from the place before it. No match goes through such a gap: a new piece begins here.
    /// </summary>
    public bool AfterGap { get; init; }
}

/// <summary>What came of the question for a match.</summary>
public enum MatchOutcome
{
    /// <summary>The whole trace has its pieces.</summary>
    Matched,

    /// <summary>A part of the trace fits to no road.</summary>
    NoRoad,

    /// <summary>The service did not answer. The same question may work in a moment.</summary>
    NotAvailable,
}

/// <summary>The answer to the question for a match. It has numbers and no place.</summary>
public sealed class MatchAnswer
{
    private MatchAnswer(MatchOutcome outcome, IReadOnlyList<MatchedPiece> pieces) => (Outcome, Pieces) = (outcome, pieces);

    public static MatchAnswer NoRoad { get; } = new(MatchOutcome.NoRoad, []);

    public static MatchAnswer NotAvailable { get; } = new(MatchOutcome.NotAvailable, []);

    public MatchOutcome Outcome { get; }

    /// <summary>
    /// The pieces in their order. No way between two of them is counted, and none from the first place of the trace to the
    /// first piece or from the last piece to the last place: the service left it out.
    /// </summary>
    public IReadOnlyList<MatchedPiece> Pieces { get; }

    public static MatchAnswer Matched(IReadOnlyList<MatchedPiece> pieces) => new(MatchOutcome.Matched, pieces);
}

/// <summary>A piece of a trace that lies on the roads without a break.</summary>
/// <param name="First">The number of its first place in the question.</param>
/// <param name="Last">The number of its last place. It can be the first one of the next piece.</param>
/// <param name="Metres">The length of its way on the roads, not rounded.</param>
/// <param name="Confidence">What the service says of the piece, from 0 to 1. A piece of one place has 1.</param>
public sealed record MatchedPiece(int First, int Last, double Metres, double Confidence);
