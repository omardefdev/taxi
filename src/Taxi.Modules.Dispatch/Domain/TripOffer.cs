using Taxi.Shared.Dispatch;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Dispatch.Domain;

/// <summary>How the candidates of a search were ordered.</summary>
internal enum OfferOrdering
{
    /// <summary>By the arrival time on the roads.</summary>
    Road,

    /// <summary>By the distance as the crow flies, because the route service did not answer.</summary>
    StraightLine,
}

/// <summary>
/// A trip that is shown to one driver with a deadline to answer (PLAN-18 section 3.4). It holds no place and no name. It
/// is never deleted, so staff can see later why a driver got a trip (C-02 BR-10), and the database keeps its result.
/// </summary>
internal sealed class TripOffer : IRowVersioned
{
    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    public required Guid SearchId { get; init; }

    public required Guid DriverId { get; init; }

    /// <summary>The vehicle of the driver at this moment.</summary>
    public required Guid VehicleId { get; init; }

    public required DateTimeOffset SentAt { get; init; }

    /// <summary>From this moment on no answer counts.</summary>
    public required DateTimeOffset Deadline { get; init; }

    /// <summary>The place among the candidates, from 1 on. Null when a staff member chose the driver.</summary>
    public int? Rank { get; init; }

    /// <summary>The arrival time, or null when the straight line ordered the candidates.</summary>
    public int? ArrivalSeconds { get; init; }

    /// <summary>From the driver to the pickup point: on the roads, or as the crow flies.</summary>
    public required int PickupMetres { get; init; }

    public required OfferOrdering Ordering { get; init; }

    /// <summary>The radius of the search at this moment.</summary>
    public required int RadiusMetres { get; init; }

    /// <summary>The staff member who chose the driver, or null for an offer of the search itself.</summary>
    public Guid? StaffId { get; init; }

    public OfferResult Result { get; private set; }

    /// <summary>When the offer got its result.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    /// <inheritdoc />
    public long RowVersion { get; private set; }

    public bool IsOpen => Result == OfferResult.Open;

    /// <summary>Whether an answer of the driver counts now. The clock of the server decides it (F-06 BR-1).</summary>
    public bool TakesAnswer(DateTimeOffset now) => IsOpen && now < Deadline;

    /// <summary>
    /// Notes the result. An open offer takes each of the four, and one that ended takes <see cref="OfferResult.Accepted"/>
    /// alone: the trip says that its driver won.
    /// </summary>
    public void Finish(OfferResult result, DateTimeOffset now)
    {
        if (result == OfferResult.Open || (!IsOpen && (result != OfferResult.Accepted || Result == OfferResult.Accepted)))
        {
            throw new InvalidOperationException($"An offer that is {Result} does not become {result}.");
        }

        (Result, EndedAt) = (result, now);
    }
}
