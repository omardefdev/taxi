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

/// <summary>Sends a verification code to a phone number (F-01 BR-1 to BR-5), for a sign-in or for a deletion (F-12.2).</summary>
internal sealed class CodeRequests(
    IUnitOfWork work,
    ICodeStore codes,
    IAccountStore accounts,
    INumberKeys keys,
    NumberFingerprints fingerprints,
    CodeHashes hashes,
    ISmsSender sms,
    ISettings settings,
    TimeProvider clock)
{
    /// <summary>Sends the code of a sign-in to a number that a person typed.</summary>
    public async Task<CodeSent> SendAsync(
        AccountKind kind, string? typedPhone, Language language, CancellationToken cancellationToken) =>
        await SendAsync(kind, CodePurpose.SignIn, await ReadPhoneAsync(typedPhone, cancellationToken), language, cancellationToken);

    /// <summary>Sends a deletion code to the number of the account of a session.</summary>
    public async Task<CodeSent> SendForDeletionAsync(Caller caller, Language language, CancellationToken cancellationToken)
    {
        // Another request can have deleted the account since this one was let in. Its session has ended with it.
        var phone = (await accounts.GetRiderAsync(caller.AccountId, cancellationToken)).Phone
            ?? throw new AppException(IdentityErrors.SessionExpired);
        return await SendAsync(AccountKind.Rider, CodePurpose.AccountDeletion, phone, language, cancellationToken);
    }

    /// <summary>
    /// Sends a deletion code to a number that a person typed, when a rider account has it. The answer is the same when
    /// none has it, so nobody learns here who is a rider.
    /// </summary>
    public async Task<CodeSent> SendForDeletionAsync(string? typedPhone, Language language, CancellationToken cancellationToken) =>
        await SendAsync(
            AccountKind.Rider, CodePurpose.AccountDeletion, await ReadPhoneAsync(typedPhone, cancellationToken), language, cancellationToken);

    private async Task<PhoneNumber> ReadPhoneAsync(string? typed, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var phone = TypedInput.Phone(typed, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        validation.ThrowIfAny();
        return phone!;
    }

    private async Task<CodeSent> SendAsync(
        AccountKind kind, CodePurpose purpose, PhoneNumber phone, Language language, CancellationToken cancellationToken)
    {
        var rules = await ReadRulesAsync(cancellationToken);
        var code = CodeHashes.NewCode(rules.Length);
        var hash = await keys.FindAsync(cancellationToken);
        var (sent, hasReader) = await work.RunAsync<(CodeSent, bool)>(
            phone,
            async () =>
            {
                var isKnown = await accounts.FindAsync(kind, phone, cancellationToken) is not null;
                if (kind == AccountKind.Driver && !isKnown)
                {
                    throw new AppException(IdentityErrors.DriverNotRegistered);
                }

                return (await StoreAsync(kind, purpose, phone, hash, code, rules, cancellationToken), isKnown || purpose == CodePurpose.SignIn);
            },
            cancellationToken);

        if (hasReader)
        {
            // The row is stored and counted, so the message goes out even when the app hangs up now.
            await sms.SendAsync(
                new(KindOf(purpose), phone, language, new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["code"] = code,
                    ["minutes"] = ((int)rules.Lifetime.TotalMinutes).ToString(CultureInfo.InvariantCulture),
                }),
                CancellationToken.None);
        }

        return sent;
    }

    private static string KindOf(CodePurpose purpose) => purpose switch
    {
        CodePurpose.SignIn => SmsKinds.VerificationCode,
        CodePurpose.AccountDeletion => SmsKinds.AccountDeletionCode,
        _ => throw new ArgumentOutOfRangeException(nameof(purpose)),
    };

    private async Task<CodeSent> StoreAsync(
        AccountKind kind,
        CodePurpose purpose,
        PhoneNumber phone,
        NumberHash? hash,
        string code,
        Rules rules,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // Both apps and both purposes together, with the messages of an account that was deleted: the limit is about the
        // messages that a number receives.
        IReadOnlyList<DateTimeOffset> sent =
        [
            .. (await codes.SentAfterAsync(phone, now - rules.Window, rules.Messages, cancellationToken))
                .Concat(await fingerprints.SentAfterAsync(hash, phone, now - rules.Window, cancellationToken))
                .OrderDescending().Take(rules.Messages),
        ];
        if (sent.Count >= rules.Messages)
        {
            throw new AppException(CommonErrors.RateLimited) { RetryAfter = rules.PauseAfter(sent, now) };
        }

        (await codes.FindOpenAsync(kind, phone, cancellationToken))?.End(now);
        var id = Guid.CreateVersion7(now);
        codes.Add(VerificationCode.Create(id, kind, purpose, phone, hashes.Of(id, code), rules.Attempts, rules.Lifetime, now));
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
