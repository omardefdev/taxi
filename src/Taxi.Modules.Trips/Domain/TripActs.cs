using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// What somebody does with a trip: a step, who takes it and when, with the facts that its guard needs. None of
/// the acts is a record, because some hold a place or a text about a person.
/// </summary>
internal abstract class TripAct(TripStep step)
{
    public TripStep Step { get; } = step;

    public required TripActor Actor { get; init; }

    public required DateTimeOffset At { get; init; }

    /// <summary>For staff who act for a driver: why the driver does not do it.</summary>
    public string? HelpReason { get; init; }
}

internal sealed class StartSearchAct() : TripAct(TripStep.StartSearch);

/// <summary>The actor is the driver who takes the trip.</summary>
internal sealed class AcceptAct() : TripAct(TripStep.Accept)
{
    /// <summary>Null when nobody knows the vehicle.</summary>
    public required VehicleInfo? Vehicle { get; init; }

    public required bool HoldsAnotherTrip { get; init; }

    public required bool GaveItBack { get; init; }

    /// <summary>What the rider will read of the driver, or null when nobody knows a name. It stops no acceptance.</summary>
    public required string? DriverFirstName { get; init; }
}

internal sealed class EndSearchAct() : TripAct(TripStep.EndSearch);

internal sealed class ArriveAct() : TripAct(TripStep.Arrive)
{
    /// <summary>The newest place of the driver, or null when none is fresh.</summary>
    public required GeoPoint? Place { get; init; }
}

internal sealed class StartAct() : TripAct(TripStep.Start)
{
    public required bool IsCodeRight { get; init; }
}

internal sealed class EndAct() : TripAct(TripStep.End)
{
    /// <summary>
    /// When the ride was over, by <see cref="EndPress.EndOf"/>. The moment of the act is the one at which its end arrived.
    /// </summary>
    public required DateTimeOffset RideEndedAt { get; init; }

    /// <summary>What the measurement of the ride saw. It has no place.</summary>
    public required MeasuredDistance Distance { get; init; }

    /// <summary>For the metres of <see cref="Trip.MetresOf"/> and the seconds of <see cref="Trip.SecondsUntil"/>, by the version of the trip.</summary>
    public required Fare Fare { get; init; }

    /// <summary>Staff hear of a final fare that is farther from the estimated one, in percent of it.</summary>
    public required int DifferencePercent { get; init; }
}

internal sealed class CompleteAct() : TripAct(TripStep.Complete)
{
    public required ReceivedCash Cash { get; init; }
}

internal sealed class CancelAct() : TripAct(TripStep.Cancel)
{
    public required CancellationReason Reason { get; init; }

    public string? Text { get; init; }
}

internal sealed class GiveBackAct() : TripAct(TripStep.GiveBack)
{
    public required CancellationReason Reason { get; init; }

    public string? Text { get; init; }
}

internal sealed class ReportNoShowAct() : TripAct(TripStep.ReportNoShow);

/// <summary>The guard of an acceptance failed. The dispatch gets the outcome as a value, so it has no code.</summary>
internal sealed class AcceptRefusedException(AcceptOutcome outcome) : Exception($"The acceptance ended with {outcome}.")
{
    public AcceptOutcome Outcome { get; } = outcome;
}
