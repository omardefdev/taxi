using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Identity.Application;

/// <summary>The two tokens of a session. It is no record, because a record would write them into a log line that names it.</summary>
internal sealed class SessionTokens
{
    /// <summary>Goes with every request, in the header <c>Authorization</c> after the word <c>Bearer</c>.</summary>
    public required string AccessToken { get; init; }

    /// <summary>The seconds until the access token ends.</summary>
    public required int AccessTokenEndsInSeconds { get; init; }

    /// <summary>Brings new tokens, once. The app keeps the newest one only.</summary>
    public required string RefreshToken { get; init; }

    /// <summary>The seconds until the refresh token ends, and with it the session.</summary>
    public required int RefreshTokenEndsInSeconds { get; init; }
}

/// <summary>Begins, renews and ends sessions (F-01 BR-6 to BR-8, D-074).</summary>
internal sealed class Sessions(
    IUnitOfWork work,
    ISessionStore store,
    IPushTokenStore pushTokens,
    AccessTokens accessTokens,
    IdentityKeys keys,
    IEventPublisher events,
    ISettings settings,
    TimeProvider clock,
    IOpenTrips? openTrips = null)
{
    /// <summary>
    /// How long the same refresh can be repeated. An app that lost the answer tries again within this
    /// time, and somebody who stole an old token has hardly found it by then.
    /// </summary>
    public static readonly TimeSpan RepetitionTime = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Begins a session within the step of a sign-in. An older session on the same device ends, and for
    /// a driver every other one, unless a trip is open there.
    /// </summary>
    public async Task<SessionTokens> StartAsync(
        AccountKind kind, Guid accountId, Guid appDeviceId, AppClient app, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var device = await store.FindDeviceAsync(kind, accountId, appDeviceId, cancellationToken);
        if (device is null)
        {
            device = Device.Create(kind, accountId, appDeviceId, now);
            store.Add(device);
        }

        device.See(app, now);
        var others = await store.LockLiveAsync(kind, accountId, cancellationToken);
        var oneDevice = others.Count > 0 && await MayHaveOneDeviceOnlyAsync(kind, accountId, cancellationToken);
        foreach (var other in others)
        {
            if (other.DeviceId == device.Id)
            {
                await EndAsync(other, SessionEndReason.SignedInAgain, now, cancellationToken);
            }
            else if (oneDevice)
            {
                await EndAsync(other, SessionEndReason.AnotherDevice, now, cancellationToken);
            }
        }

        var id = Guid.CreateVersion7(now);
        var token = RefreshToken.First(keys, id);
        var session = Session.Start(id, device, token.Hash, now, await TimesFromAsync(now, cancellationToken));
        store.Add(session);
        events.PublishChange(
            new SessionStarted(session.Id, session.AccountId, session.AccountKind, session.DeviceId), KeyOf(session), session);
        return Answer(session, token, now);
    }

    /// <summary>
    /// Replaces the tokens. Every failure has the same answer. An old token ends its session, except
    /// the one that was replaced a moment ago: then the first answer was lost, and it is given again.
    /// </summary>
    public async Task<SessionTokens> RefreshAsync(
        AppClient app, string? refreshToken, Guid deviceId, CancellationToken cancellationToken)
    {
        new Validation()
            .Require(!string.IsNullOrEmpty(refreshToken), "refreshToken", FieldError.Required)
            .Require(deviceId != Guid.Empty, "deviceId", FieldError.Required)
            .ThrowIfAny();
        var token = RefreshToken.Read(refreshToken!) ?? throw new AppException(IdentityErrors.SessionExpired);
        return await work.RunAsync(null, () => RefreshAsync(app, token, deviceId, cancellationToken), cancellationToken);
    }

    /// <summary>The user signs out. A session that has ended meanwhile stays as it is.</summary>
    public Task SignOutAsync(Caller caller, CancellationToken cancellationToken) => work.RunAsync<bool>(
        null,
        async () =>
        {
            if (await store.LockAsync(caller.SessionId, cancellationToken) is { EndedAt: null } session)
            {
                await EndAsync(session, SessionEndReason.SignedOut, clock.GetUtcNow(), cancellationToken);
            }

            return true;
        },
        cancellationToken);

    /// <summary>
    /// Ends every session of an account, for the step that blocks a rider or suspends a driver. That
    /// step changes the account first: a sign-in at the same moment then waits, and is refused.
    /// </summary>
    public async Task EndAllAsync(
        AccountKind kind, Guid accountId, SessionEndReason reason, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var session in await store.LockLiveAsync(kind, accountId, cancellationToken))
        {
            await EndAsync(session, reason, now, cancellationToken);
        }
    }

    private async Task<Outcome<SessionTokens>> RefreshAsync(
        AppClient app, RefreshToken token, Guid appDeviceId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var refused = new AppException(IdentityErrors.SessionExpired);
        var session = await store.LockAsync(token.SessionId, cancellationToken);
        if (session is null || session.EndedAt is not null || now >= session.RefreshTokenExpiresAt)
        {
            return refused;
        }

        var device = await store.GetDeviceAsync(session.DeviceId, cancellationToken);
        var isItsDevice = device.AppDeviceId == appDeviceId && session.AccountKind == AccountKinds.Of(app.App);
        if (token.Is(session.RefreshTokenHash))
        {
            // The newest token came from somewhere else, for example with the backup of another phone. The session goes on.
            return isItsDevice ? await RotateAsync(session, device, token, app, now, cancellationToken) : refused;
        }

        if (isItsDevice
            && token.Is(session.PreviousTokenHash)
            && now - session.TokensIssuedAt <= RepetitionTime
            && token.NextAgain(keys, session.RotationSalt!, session.RefreshTokenHash) is { } same)
        {
            return Answer(session, same, now);
        }

        if (token.IsGenuine(keys))
        {
            await EndAsync(session, SessionEndReason.TokenReused, now, cancellationToken);
        }

        return refused;
    }

    private async Task<Outcome<SessionTokens>> RotateAsync(
        Session session, Device device, RefreshToken token, AppClient app, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Two devices were alive only because of an open trip. The older one ends when the trip is over.
        if (session.AccountKind == AccountKind.Driver
            && await store.HasNewerAsync(session, cancellationToken)
            && await MayHaveOneDeviceOnlyAsync(session.AccountKind, session.AccountId, cancellationToken))
        {
            await EndAsync(session, SessionEndReason.AnotherDevice, now, cancellationToken);
            return new AppException(IdentityErrors.SessionExpired);
        }

        device.See(app, now);
        var next = token.Next(keys, out var salt);
        session.Rotate(next.Hash, salt, await TimesFromAsync(now, cancellationToken));
        return Answer(session, next, now);
    }

    private async Task<bool> MayHaveOneDeviceOnlyAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
        kind == AccountKind.Driver
        && !(openTrips is not null && await openTrips.HasOpenTripAsync(kind, accountId, cancellationToken));

    /// <summary>
    /// Every end of a session goes through here. Its device gets no push any more, and this is stored with the same step.
    /// </summary>
    private async Task EndAsync(Session session, SessionEndReason reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        session.End(reason, now);
        await pushTokens.RemoveOfAsync(session.DeviceId, cancellationToken);
        events.PublishChange(
            new SessionEnded(session.Id, session.AccountId, session.AccountKind, session.DeviceId, reason), KeyOf(session), session);
    }

    private async Task<TokenTimes> TimesFromAsync(DateTimeOffset now, CancellationToken cancellationToken) => new(
        now,
        now.AddMinutes(await settings.GetAsync(AuthSettings.AccessTokenMinutes, cancellationToken)),
        now.AddDays(await settings.GetAsync(AuthSettings.RefreshTokenDays, cancellationToken)));

    private SessionTokens Answer(Session session, RefreshToken token, DateTimeOffset now) => new()
    {
        AccessToken = accessTokens.Write(session),
        AccessTokenEndsInSeconds = (int)(session.AccessTokenExpiresAt - now).TotalSeconds,
        RefreshToken = token.Reveal(),
        RefreshTokenEndsInSeconds = (int)(session.RefreshTokenExpiresAt - now).TotalSeconds,
    };

    private static string KeyOf(Session session) => session.Id.ToString();
}
