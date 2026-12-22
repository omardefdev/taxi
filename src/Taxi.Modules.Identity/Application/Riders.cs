using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>What a rider sees of the own account. It is no record, because it has a name.</summary>
internal sealed class RiderProfile
{
    /// <summary>Null until the registration is done.</summary>
    public required string? Name { get; init; }

    public required Language Language { get; init; }

    public required AccountState AccountState { get; init; }

    public static RiderProfile Of(Rider rider) => new()
    {
        Name = rider.Name,
        Language = rider.Language,
        AccountState = rider.State == RiderState.Registering ? AccountState.Registering : AccountState.Active,
    };
}

/// <summary>The registration and the profile of a rider (F-01.2, F-01.3).</summary>
internal sealed class Riders(IUnitOfWork work, IAccountStore accounts, IEventPublisher events)
{
    /// <summary>Gives a new rider a name and makes the account active. For an active rider it changes nothing.</summary>
    public async Task<RiderProfile> RegisterAsync(Caller caller, string? typedName, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var name = TypedInput.Name(typedName, validation);
        validation.ThrowIfAny();
        return await ChangeAsync(
            caller,
            rider =>
            {
                if (rider.Register(name!))
                {
                    events.PublishChange(new RiderRegistered(rider.Id), rider.Id.ToString(), rider);
                }
            },
            cancellationToken);
    }

    public async Task<RiderProfile> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        RiderProfile.Of(await accounts.GetRiderAsync(caller.AccountId, cancellationToken));

    /// <summary>Changes what is given and leaves the rest. A name needs a finished registration.</summary>
    public async Task<RiderProfile> ChangeAsync(
        Caller caller, string? typedName, Language? language, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var name = typedName is null ? null : TypedInput.Name(typedName, validation);
        validation.ThrowIfAny();
        return await ChangeAsync(
            caller,
            rider =>
            {
                if (name is not null)
                {
                    if (rider.State == RiderState.Registering)
                    {
                        throw new AppException(IdentityErrors.ConsentRequired);
                    }

                    rider.Rename(name);
                }

                rider.Speak(language ?? rider.Language);
            },
            cancellationToken);
    }

    private Task<RiderProfile> ChangeAsync(Caller caller, Action<Rider> change, CancellationToken cancellationToken) =>
        work.RunAsync<RiderProfile>(
            null,
            async () =>
            {
                var rider = await accounts.LockRiderAsync(caller.AccountId, cancellationToken);
                change(rider);
                return RiderProfile.Of(rider);
            },
            cancellationToken);
}
