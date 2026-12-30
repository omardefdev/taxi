using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Identity.Application;

/// <summary>
/// A rider deletes the account with a code of an SMS (F-12.2). The name, the number, the sessions and the codes go. The
/// trips and the financial records name the account by its identifier alone, and stay. There is no way back.
/// </summary>
internal sealed class AccountDeletion(
    IUnitOfWork work,
    IAccountStore accounts,
    ICodeStore codes,
    CodeUse code,
    Sessions sessions,
    ISessionStore sessionStore,
    INumberKeys keys,
    NumberFingerprints fingerprints,
    IOpenTrips trips,
    IEventPublisher events,
    ISettings settings,
    TimeProvider clock)
{
    /// <summary>Deletes the account of a session.</summary>
    public async Task DeleteAsync(Caller caller, string? typedCode, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var typed = TypedInput.Code(typedCode, validation);
        validation.ThrowIfAny();

        // Another request can have deleted the account since this one was let in. Its session has ended with it.
        var rider = await accounts.GetRiderAsync(caller.AccountId, cancellationToken);
        await DeleteAsync(
            rider.Phone ?? throw new AppException(IdentityErrors.SessionExpired), rider.Id, typed!, cancellationToken);
    }

    /// <summary>Deletes the rider account that has a number, for a rider without a session (F-12 BR-10).</summary>
    public async Task DeleteAsync(string? typedPhone, string? typedCode, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var phone = TypedInput.Phone(typedPhone, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        var typed = TypedInput.Code(typedCode, validation);
        validation.ThrowIfAny();
        await DeleteAsync(
            phone!, await accounts.FindAsync(AccountKind.Rider, phone!, cancellationToken), typed!, cancellationToken);
    }

    /// <summary>The one way in which an account is deleted.</summary>
    /// <param name="phone">The number that got the code.</param>
    /// <param name="riderId">Its account, or null when it has none.</param>
    /// <param name="typed">The code.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    private async Task DeleteAsync(PhoneNumber phone, Guid? riderId, string typed, CancellationToken cancellationToken)
    {
        // Both questions come before the transaction. Without an answer nothing has changed, and the code still works.
        var hash = await keys.FindAsync(cancellationToken) ?? throw new AppException(CommonErrors.TemporarilyUnavailable);
        var hasOpenTrip = riderId is { } known && await HasOpenTripAsync(known, cancellationToken);
        var window = TimeSpan.FromMinutes(await settings.GetAsync(AuthSettings.WindowMinutes, cancellationToken));

        await work.RunAsync<bool>(
            phone,
            async () =>
            {
                var rider = await accounts.LockRiderAsync(phone, cancellationToken);
                if (await code.TryAsync(AccountKind.Rider, phone, CodePurpose.AccountDeletion, typed, cancellationToken) is { } refusal)
                {
                    return refusal;
                }

                if (rider is null || rider.Id != riderId)
                {
                    // Nobody has the number, or somebody else by now. A right code of a stranger says no more than an old one.
                    return new AppException(IdentityErrors.CodeExpired);
                }

                if (hasOpenTrip)
                {
                    // The code was right, so it is used up all the same.
                    return new AppException(IdentityErrors.OpenTripExists);
                }

                await DeleteAsync(rider, phone, hash, window, cancellationToken);
                return true;
            },
            cancellationToken);
    }

    private async Task DeleteAsync(
        Rider rider, PhoneNumber phone, NumberHash hash, TimeSpan window, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sentAt = await codes.RemoveAllAsync(AccountKind.Rider, phone, cancellationToken);
        await fingerprints.KeepAsync(hash, phone, rider.State == RiderState.Blocked, sentAt, now - window, now, cancellationToken);
        await sessions.EndAllAsync(AccountKind.Rider, rider.Id, SessionEndReason.SignedOut, cancellationToken);
        await sessionStore.RemoveAllAsync(AccountKind.Rider, rider.Id, cancellationToken);
        rider.Delete(now);
        events.PublishChange(new RiderDeleted(rider.Id), rider.Id.ToString(), rider);
    }

    private async Task<bool> HasOpenTripAsync(Guid riderId, CancellationToken cancellationToken)
    {
        try
        {
            return await trips.HasOpenTripAsync(AccountKind.Rider, riderId, cancellationToken);
        }
#pragma warning disable CA1031 // Whatever keeps the module Trips from answering, the account stays as it is.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            throw new AppException(CommonErrors.TemporarilyUnavailable, cause: failure);
        }
    }
}
