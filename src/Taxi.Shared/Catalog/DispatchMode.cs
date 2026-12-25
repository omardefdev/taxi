namespace Taxi.Shared.Catalog;

/// <summary>How a trip of a service type looks for its driver (C-02). Each service type has its own.</summary>
public enum DispatchMode
{
    /// <summary>Several drivers get the offer at once, and the first one who accepts gets the trip.</summary>
    Broadcast,

    /// <summary>One driver after the other gets the offer.</summary>
    Sequential,

    /// <summary>Staff give the trip to a driver.</summary>
    Manual,
}
