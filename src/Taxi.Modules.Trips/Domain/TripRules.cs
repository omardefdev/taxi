using System.Collections.Frozen;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// The nine steps that change the state of a trip, and the report that changes none. A trip event stores these
/// names (docs/spec/05-trip-lifecycle.md section 7).
/// </summary>
internal enum TripStep
{
    /// <summary>T-01, inside the request.</summary>
    StartSearch,

    /// <summary>T-03.</summary>
    Accept,

    /// <summary>T-04.</summary>
    EndSearch,

    /// <summary>T-05.</summary>
    Arrive,

    /// <summary>T-06.</summary>
    Start,

    /// <summary>T-07.</summary>
    End,

    /// <summary>T-08.</summary>
    Complete,

    /// <summary>T-09 by the rider or by staff.</summary>
    Cancel,

    /// <summary>T-09 by the driver.</summary>
    GiveBack,

    /// <summary>The rider did not come. The state stays.</summary>
    ReportNoShow,
}

/// <summary>From where a step leads to where, and who may take it.</summary>
/// <param name="From">The states that allow it.</param>
/// <param name="To">The state after it.</param>
/// <param name="Actors">Staff act for the administration in <see cref="TripStep.Cancel"/>, and for the driver in the other two.</param>
internal sealed record TripRule(IReadOnlyList<TripState> From, TripState To, IReadOnlyList<TripActorKind> Actors);

/// <summary>The table of the machine. <see cref="Trip.Take"/> reads it and nothing else decides about a state.</summary>
internal static class TripRules
{
    private static readonly FrozenDictionary<TripStep, TripRule> Rules = new Dictionary<TripStep, TripRule>
    {
        [TripStep.StartSearch] = new([TripState.Requested], TripState.Searching, [TripActorKind.Rider]),
        [TripStep.Accept] = new([TripState.Searching], TripState.Accepted, [TripActorKind.Driver]),
        [TripStep.EndSearch] = new([TripState.Searching], TripState.NoDriverFound, [TripActorKind.System]),
        [TripStep.Arrive] = new([TripState.Accepted], TripState.Arrived, [TripActorKind.Driver]),
        [TripStep.Start] = new([TripState.Arrived], TripState.InProgress, [TripActorKind.Driver]),
        [TripStep.End] = new([TripState.InProgress], TripState.AwaitingPayment, [TripActorKind.Driver, TripActorKind.Staff]),
        [TripStep.Complete] = new([TripState.AwaitingPayment], TripState.Completed, [TripActorKind.Driver, TripActorKind.Staff]),
        [TripStep.Cancel] = new(
            [TripState.Searching, TripState.Accepted, TripState.Arrived], TripState.Cancelled, [TripActorKind.Rider, TripActorKind.Staff]),
        [TripStep.GiveBack] = new([TripState.Accepted, TripState.Arrived], TripState.Searching, [TripActorKind.Driver]),
        [TripStep.ReportNoShow] = new([TripState.Arrived], TripState.Arrived, [TripActorKind.Driver]),
    }.ToFrozenDictionary();

    public static TripRule Of(TripStep step) => Rules[step];
}

/// <summary>What the states mean for the limits (docs/spec/05-trip-lifecycle.md section 1).</summary>
internal static class TripStates
{
    /// <summary>They count for the limit of a rider.</summary>
    public static IReadOnlyList<TripState> Open { get; } =
        [TripState.Requested, TripState.Searching, .. Held];

    /// <summary>A driver holds the trip, and can hold no other one.</summary>
    public static IReadOnlyList<TripState> Held =>
        [TripState.Accepted, TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment];

    /// <summary>The rider sees where the driver is (F-07 BR-4), and a silent driver is noticed.</summary>
    public static IReadOnlyList<TripState> Followed { get; } = [TripState.Accepted, TripState.Arrived, TripState.InProgress];

    /// <summary>The trip has ended, and nobody changes it any more. The database refuses it.</summary>
    public static IReadOnlyList<TripState> Ended { get; } = [TripState.Completed, TripState.Cancelled, TripState.NoDriverFound];

    /// <summary>The code of the trip counts: the rider sees it, and staff may issue a new one.</summary>
    public static bool TakesCode(this TripState state) => state is TripState.Accepted or TripState.Arrived;

    public static bool IsEnded(this TripState state) => Ended.Contains(state);

    public static bool IsOpen(this TripState state) => Open.Contains(state);

    public static bool IsHeld(this TripState state) => Held.Contains(state);

    public static bool IsFollowed(this TripState state) => Followed.Contains(state);
}
