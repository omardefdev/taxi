using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>What an app needs after a sign-in.</summary>
internal sealed record SignedIn
{
    public required SessionTokens Tokens { get; init; }

    /// <summary><c>Registering</c>: the app shows the registration. <c>Active</c>: the app opens.</summary>
    public required AccountState AccountState { get; init; }
}

/// <summary>What the app does after a sign-in. A blocked account gets no session, so it is no value here.</summary>
internal enum AccountState
{
    Registering,
    Active,
}

/// <summary>Turns a phone number and its code into a session (F-01, steps 3 and 4).</summary>
internal sealed class SignIn(
    IUnitOfWork work,
    ICodeStore codes,
    IAccountStore accounts,
    Sessions sessions,
    CodeHashes hashes,
    ISettings settings,
    TimeProvider clock)
{
    public async Task<SignedIn> VerifyAsync(
        AppClient app, string? typedPhone, string? typedCode, Guid deviceId, Language language, CancellationToken cancellationToken)
    {
        var kind = AccountKinds.Of(app.App);
        var validation = new Validation().Require(deviceId != Guid.Empty, "deviceId", FieldError.Required);
        var phone = TypedInput.Phone(typedPhone, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        var code = TypedInput.Code(typedCode, validation);
        validation.ThrowIfAny();

        return await work.RunAsync<SignedIn>(
            phone,
            async () =>
            {
                if (await UseCodeAsync(kind, phone!, code!, cancellationToken) is { } refusal)
                {
                    return refusal;
                }

                var (accountId, state) = await OpenAccountAsync(kind, phone!, language, cancellationToken);
                if (state is not { } open)
                {
                    // The code was right, so it is used up all the same.
                    return new AppException(IdentityErrors.AccountBlocked);
                }

                var tokens = await sessions.StartAsync(kind, accountId, deviceId, app, cancellationToken);
                return new SignedIn { Tokens = tokens, AccountState = open };
            },
            cancellationToken);
    }

    /// <summary>Ends the code when it is right. Otherwise returns the refusal, and the attempt is counted.</summary>
    private async Task<AppException?> UseCodeAsync(
        AccountKind kind, PhoneNumber phone, string typed, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var code = await codes.FindOpenAsync(kind, phone, cancellationToken);
        if (code is null || !code.CanBeTried(now))
        {
            return new(IdentityErrors.CodeExpired);
        }

        if (hashes.Matches(code.Id, typed, code.CodeHash))
        {
            code.End(now);
            return null;
        }

        var left = code.CountWrongAttempt();
        return left > 0 ? new(IdentityErrors.CodeWrong) { AttemptsLeft = left } : new(IdentityErrors.CodeExpired);
    }

    /// <summary>The account of a proved number, and its state, or null as the state when it is blocked.</summary>
    private async Task<(Guid Id, AccountState? State)> OpenAccountAsync(
        AccountKind kind, PhoneNumber phone, Language language, CancellationToken cancellationToken)
    {
        if (kind == AccountKind.Driver)
        {
            // The code was sent to a driver, and accounts are never deleted. So this is a guard and no usual answer.
            var driver = await accounts.LockDriverAsync(phone, cancellationToken)
                ?? throw new AppException(IdentityErrors.DriverNotRegistered);
            return (driver.Id, driver.State == DriverState.Active ? AccountState.Active : null);
        }

        var rider = await accounts.LockRiderAsync(phone, cancellationToken);
        if (rider is null)
        {
            rider = Rider.Create(phone, language, clock.GetUtcNow());
            accounts.Add(rider);
        }

        return (rider.Id, rider.State switch
        {
            RiderState.Registering => AccountState.Registering,
            RiderState.Active => AccountState.Active,
            _ => null,
        });
    }
}

/// <summary>Which accounts an app speaks of.</summary>
internal static class AccountKinds
{
    public static AccountKind Of(AppKind app) => app switch
    {
        AppKind.Rider => AccountKind.Rider,
        AppKind.Driver => AccountKind.Driver,
        _ => throw new ArgumentOutOfRangeException(nameof(app)),
    };
}
