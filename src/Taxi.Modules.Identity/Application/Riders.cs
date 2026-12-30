using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>What a rider sees of the own account. It is no record, because it has a name.</summary>
internal sealed class RiderProfile
{
    /// <summary>Null until the rider has said it.</summary>
    public required string? Name { get; init; }

    public required Language Language { get; init; }

    public required AccountState AccountState { get; init; }

    public static RiderProfile Of(Rider rider) => new()
    {
        Name = rider.Name,
        Language = rider.Language,
        AccountState = StateOf(rider),
    };

    public static AccountState StateOf(Rider rider) =>
        rider.State == RiderState.Registering ? AccountState.Registering : AccountState.Active;
}

/// <summary>The registration and the profile of a rider (F-01.2, F-01.3).</summary>
internal sealed class Riders(IUnitOfWork work, IAccountStore accounts, Registration registration)
{
    /// <summary>
    /// Gives a new rider a name. The account becomes active when both documents are accepted already. For an active rider
    /// it changes nothing.
    /// </summary>
    public async Task<RiderProfile> RegisterAsync(Caller caller, string? typedName, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var name = TypedInput.Name(typedName, validation);
        validation.ThrowIfAny();
        return await ChangeAsync(
            caller,
            async rider =>
            {
                rider.Introduce(name!);
                registration.FinishWhenComplete(rider, await registration.ReadAsync(rider.Id, cancellationToken));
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
                return Task.CompletedTask;
            },
            cancellationToken);
    }

    private Task<RiderProfile> ChangeAsync(Caller caller, Func<Rider, Task> change, CancellationToken cancellationToken) =>
        work.RunAsync<RiderProfile>(
            null,
            async () =>
            {
                var rider = await accounts.LockRiderAsync(caller.AccountId, cancellationToken);
                await change(rider);
                return RiderProfile.Of(rider);
            },
            cancellationToken);
}
