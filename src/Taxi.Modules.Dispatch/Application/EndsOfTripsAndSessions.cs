using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>The three ways in which a trip leaves its driver, for an offline that waits. The inbox lets each event through once.</summary>
internal sealed class TripsThatEnded(DriverWork work) : IHandles<TripCompleted>, IHandles<TripCancelled>, IHandles<TripReturnedToSearch>
{
    public Task HandleAsync(EventEnvelope<TripCompleted> envelope, CancellationToken cancellationToken) =>
        work.LeaveTripAsync(envelope.Data.DriverId, cancellationToken);

    public Task HandleAsync(EventEnvelope<TripCancelled> envelope, CancellationToken cancellationToken) =>
        envelope.Data.DriverId is { } driver ? work.LeaveTripAsync(driver, cancellationToken) : Task.CompletedTask;

    public Task HandleAsync(EventEnvelope<TripReturnedToSearch> envelope, CancellationToken cancellationToken) =>
        work.LeaveTripAsync(envelope.Data.DriverId, cancellationToken);
}

/// <summary>Ends the wish that a session set, with that session.</summary>
internal sealed class SessionsThatEnded(DriverWork work) : IHandles<SessionEnded>
{
    public Task HandleAsync(EventEnvelope<SessionEnded> envelope, CancellationToken cancellationToken)
    {
        var ended = envelope.Data;
        return ended.AccountKind == AccountKind.Driver
            ? work.EndSessionAsync(ended.AccountId, ended.SessionId, ReasonOf(ended.Reason), cancellationToken)
            : Task.CompletedTask;
    }

    private static WishReason ReasonOf(SessionEndReason reason) => reason switch
    {
        SessionEndReason.SignedOut => WishReason.SignedOut,
        SessionEndReason.SignedInAgain => WishReason.SignedInAgain,
        SessionEndReason.AnotherDevice => WishReason.AnotherDevice,
        SessionEndReason.TokenReused => WishReason.TokenReused,
        SessionEndReason.AccountBlocked => WishReason.AccountBlocked,
        _ => throw new InvalidOperationException($"No wish ends with {reason}."),
    };
}
