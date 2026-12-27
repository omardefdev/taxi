namespace Taxi.Modules.Trips.Application;

/// <summary>Asks whether a code is the one that the rider of a trip told the driver (C-05).</summary>
internal interface ITripCodes
{
    /// <summary>Whether this is the code of this trip. The code goes into no log and into no text of an error.</summary>
    Task<bool> IsCodeOfAsync(Guid tripId, string code, CancellationToken cancellationToken);
}

/// <summary>The answer until PLAN-20 builds the codes: no code is right, so no ride starts.</summary>
internal sealed class NoTripCodes : ITripCodes
{
    public Task<bool> IsCodeOfAsync(Guid tripId, string code, CancellationToken cancellationToken) => Task.FromResult(false);
}
