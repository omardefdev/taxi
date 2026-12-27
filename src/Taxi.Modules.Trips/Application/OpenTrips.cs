using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Tells the other modules whether an account is in a trip.</summary>
internal sealed class OpenTrips(ITripStore store) : IOpenTrips
{
    public Task<bool> HasOpenTripAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken) => kind == AccountKind.Rider
        ? store.HasOpenTripAsync(accountId, cancellationToken)
        : store.HoldsTripAsync(accountId, cancellationToken);
}
