using System.Globalization;
using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>What an app shows after a code was sent.</summary>
internal sealed record CodeSent
{
    /// <summary>The seconds until the code ends.</summary>
    public required int CodeEndsInSeconds { get; init; }

    /// <summary>The seconds until a new code can be asked for. 0 while the number may receive another message.</summary>
    public required int NewCodeInSeconds { get; init; }
}

/// <summary>Sends a verification code to a phone number (F-01 BR-1 to BR-5).</summary>
internal sealed class CodeRequests(
    IUnitOfWork work,
    ICodeStore codes,
    IAccountStore accounts,
    CodeHashes hashes,
    ISmsSender sms,
    ISettings settings,
    TimeProvider clock)
{
    public async Task<CodeSent> SendAsync(
        AccountKind kind, string? typedPhone, Language language, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var phone = TypedInput.Phone(typedPhone, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        validation.ThrowIfAny();
        var rules = await ReadRulesAsync(cancellationToken);
        var code = CodeHashes.NewCode(rules.Length);

        var sent = await work.RunAsync<CodeSent>(phone!, async () => await StoreAsync(kind, phone!, code, rules, cancellationToken), cancellationToken);

        // The row is stored and counted, so the message goes out even when the app hangs up now.
        await sms.SendAsync(
            new(SmsKinds.VerificationCode, phone!, language, new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["code"] = code,
                ["minutes"] = ((int)rules.Lifetime.TotalMinutes).ToString(CultureInfo.InvariantCulture),
            }),
            CancellationToken.None);
        return sent;
    }

    private async Task<CodeSent> StoreAsync(
        AccountKind kind, PhoneNumber phone, string code, Rules rules, CancellationToken cancellationToken)
    {
        if (kind == AccountKind.Driver && await accounts.FindAsync(kind, phone, cancellationToken) is null)
        {
            throw new AppException(IdentityErrors.DriverNotRegistered);
        }

        var now = clock.GetUtcNow();
        // Both apps together: the limit is about the messages that a number receives.
        var sent = await codes.SentAfterAsync(phone, now - rules.Window, rules.Messages, cancellationToken);
        if (sent.Count >= rules.Messages)
        {
            throw new AppException(CommonErrors.RateLimited) { RetryAfter = rules.PauseAfter(sent, now) };
        }

        (await codes.FindOpenAsync(kind, phone, cancellationToken))?.End(now);
        var id = Guid.CreateVersion7(now);
        codes.Add(VerificationCode.Create(id, kind, CodePurpose.SignIn, phone, hashes.Of(id, code), rules.Attempts, rules.Lifetime, now));
        return new()
        {
            CodeEndsInSeconds = (int)rules.Lifetime.TotalSeconds,
            NewCodeInSeconds = (int)Math.Ceiling(rules.PauseAfter([now, .. sent], now).TotalSeconds),
        };
    }

    private async Task<Rules> ReadRulesAsync(CancellationToken cancellationToken) => new(
        await settings.GetAsync(AuthSettings.CodeLength, cancellationToken),
        TimeSpan.FromSeconds(await settings.GetAsync(AuthSettings.CodeSeconds, cancellationToken)),
        await settings.GetAsync(AuthSettings.CodeAttempts, cancellationToken),
        await settings.GetAsync(AuthSettings.MessagesInWindow, cancellationToken),
        TimeSpan.FromMinutes(await settings.GetAsync(AuthSettings.WindowMinutes, cancellationToken)));

    private sealed record Rules(int Length, TimeSpan Lifetime, int Attempts, int Messages, TimeSpan Window)
    {
        /// <summary>How long until the window has room: until the oldest message that fills it leaves it.</summary>
        public TimeSpan PauseAfter(IReadOnlyList<DateTimeOffset> newestFirst, DateTimeOffset now) =>
            newestFirst.Count < Messages ? TimeSpan.Zero : newestFirst[Messages - 1] + Window - now;
    }
}
