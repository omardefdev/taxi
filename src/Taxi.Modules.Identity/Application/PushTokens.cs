using System.Security.Cryptography;
using System.Text;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>Keeps the push token of each device. No answer of the interface, no event and no log has one.</summary>
internal interface IPushTokenStore
{
    /// <summary>
    /// The push token of a device, and the devices that have this value of a service, all locked until the end of the
    /// step and always in one order, so that two steps never wait for each other.
    /// </summary>
    Task<IReadOnlyList<PushToken>> LockAsync(
        Guid deviceId, PushServiceName service, string value, CancellationToken cancellationToken);

    void Add(PushToken token);

    /// <summary>Takes the push token of a device away at once, within the step.</summary>
    Task RemoveOfAsync(Guid deviceId, CancellationToken cancellationToken);

    /// <summary>Takes a push token away, unless the device has another one by now.</summary>
    Task ForgetAsync(PushAddress address, CancellationToken cancellationToken);

    /// <summary>The push tokens of the devices of an account that have a live session at a moment.</summary>
    Task<IReadOnlyList<PushAddress>> ListLiveAsync(
        AccountKind kind, Guid accountId, DateTimeOffset moment, CancellationToken cancellationToken);
}

/// <summary>What an app does with its push token. The device is the one of its session, so no request names it.</summary>
internal sealed class PushTokens(IUnitOfWork work, ISessionStore sessions, IPushTokenStore tokens, TimeProvider clock)
{
    /// <summary>
    /// The app brings its push token. Whoever brings it takes it from every other device: a phone that changes its owner
    /// never shows a push of the one before.
    /// </summary>
    public Task StoreAsync(Caller caller, PushServiceName service, string value, CancellationToken cancellationToken)
    {
        if (Check(value) is { } error)
        {
            throw Validation.Failure("token", error);
        }

        // Two devices that bring one token at the same moment come one after the other, also when nobody had it before.
        return work.RunAsync<bool>(
            TurnOf(service, value),
            async () =>
            {
                // The step that ends the session waits here, and takes away what is stored now.
                if (await sessions.LockAsync(caller.SessionId, cancellationToken) is not { EndedAt: null } session)
                {
                    return new AppException(IdentityErrors.SessionExpired);
                }

                PushToken? own = null;
                foreach (var held in await tokens.LockAsync(session.DeviceId, service, value, cancellationToken))
                {
                    if (held.DeviceId == session.DeviceId)
                    {
                        own = held;
                    }
                    else
                    {
                        await tokens.RemoveOfAsync(held.DeviceId, cancellationToken);
                    }
                }

                if (own is null)
                {
                    own = new() { DeviceId = session.DeviceId };
                    tokens.Add(own);
                }

                own.Take(service, value, clock.GetUtcNow());
                return true;
            },
            cancellationToken);
    }

    /// <summary>The app takes its push token back. A second time changes nothing.</summary>
    public Task RemoveAsync(Caller caller, CancellationToken cancellationToken) =>
        tokens.RemoveOfAsync(caller.DeviceId, cancellationToken);

    private static FieldError? Check(string value) => value.Length switch
    {
        0 => FieldError.Required,
        > PushToken.Longest => FieldError.OutOfRange(1, PushToken.Longest),
        _ => PushToken.HasGoodSigns(value) ? null : FieldError.Malformed,
    };

    /// <summary>The name of a turn goes to the database as it is, so it holds a fingerprint and not the push token.</summary>
    private static Turn TurnOf(PushServiceName service, string value) =>
        new($"identity.push_token {service} {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))}");
}
