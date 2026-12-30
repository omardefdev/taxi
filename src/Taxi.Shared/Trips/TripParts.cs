namespace Taxi.Shared.Trips;

/// <summary>The kind of who acts on a trip.</summary>
public enum TripActorKind
{
    Rider,
    Driver,
    Staff,
    System,
}

/// <summary>Who acted on a trip. It holds an identifier and no name.</summary>
/// <param name="Kind">The kind of the account.</param>
/// <param name="AccountId">The account, or null for the system.</param>
public sealed record TripActor(TripActorKind Kind, Guid? AccountId)
{
    /// <summary>A round or the dispatch, where no person decides.</summary>
    public static TripActor System { get; } = new(TripActorKind.System, null);

    public static TripActor Rider(Guid id) => new(TripActorKind.Rider, id);

    public static TripActor Driver(Guid id) => new(TripActorKind.Driver, id);

    public static TripActor Staff(Guid id) => new(TripActorKind.Staff, id);
}

/// <summary>How a trip is paid. The first release knows cash alone.</summary>
public enum PaymentMethod
{
    Cash,
}

/// <summary>Why staff should look at a trip.</summary>
public enum TripAttention
{
    /// <summary>The driver waited at the pickup point, and the rider did not come (F-08).</summary>
    RiderNoShow,

    /// <summary>The trip has ended, and nobody confirmed the cash (F-09 BR-5).</summary>
    PaymentNotConfirmed,

    /// <summary>No place of the driver came for longer than the minutes of the trip (F-07).</summary>
    SignalLost,

    /// <summary>The trip code takes no attempt any more, or nobody can read it. Staff issue a new one (C-05 BR-5).</summary>
    CodeLocked,

    /// <summary>The final fare is far from the estimated one (C-15 BR-6).</summary>
    FareDifference,

    /// <summary>The ride had no point that counts, so its planned metres did (C-15).</summary>
    NoUsablePoints,
}

/// <summary>How the metres of a final fare were found.</summary>
public enum DistanceMethod
{
    /// <summary>The length of the planned route, because the ride had no point that counts.</summary>
    Planned,

    /// <summary>The way on the roads that the route service found for the points of the ride.</summary>
    Matched,

    /// <summary>The straight lines between the cleaned points of the ride.</summary>
    CleanedPoints,
}
