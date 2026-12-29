using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// What a party of a trip sees of it in its state, beside what both see always (PLAN-20 sections 3.3, 3.6 and 3.7). This
/// is the one place that decides it. Nobody asks for something that the reader does not see.
/// </summary>
internal sealed record TripSight
{
    public bool Vehicle { get; private init; }

    /// <summary>The first name of the driver.</summary>
    public bool Driver { get; private init; }

    /// <summary>What other riders think of the driver.</summary>
    public bool Average { get; private init; }

    public bool DriverPlace { get; private init; }

    /// <summary>The digits of the code. A driver never sees them (C-05 BR-4).</summary>
    public bool Code { get; private init; }

    /// <summary>What the driver needs to type the code.</summary>
    public bool CodeEntry { get; private init; }

    /// <summary>The first name of the rider.</summary>
    public bool Rider { get; private init; }

    public bool NoShow { get; private init; }

    public bool Invoice { get; private init; }

    /// <summary>The own rating of the rider, or until when one is possible.</summary>
    public bool Rating { get; private init; }

    public static TripSight Of(TripState state, AccountKind reader) => reader == AccountKind.Rider
        ? new()
        {
            Vehicle = state.IsHeld() || state == TripState.Completed,
            Driver = state.IsHeld() || state == TripState.Completed,
            Average = state.IsHeld(),
            DriverPlace = state.IsFollowed(),
            Code = state.TakesCode(),
            Invoice = state == TripState.Completed,
            Rating = state == TripState.Completed,
        }
        : new()
        {
            Vehicle = true,
            Rider = true,
            CodeEntry = state == TripState.Arrived,
            NoShow = state == TripState.Arrived,
            Invoice = state == TripState.Completed,
        };
}
