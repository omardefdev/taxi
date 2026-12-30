using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>Tries a code that a person typed, for the one thing that it was sent for.</summary>
internal sealed class CodeUse(ICodeStore codes, CodeHashes hashes, TimeProvider clock)
{
    /// <summary>
    /// Ends the code when it is right. Otherwise returns the refusal, and the attempt is counted. A code that was sent for
    /// something else counts as no code, and nothing is counted.
    /// </summary>
    public async Task<AppException?> TryAsync(
        AccountKind kind, PhoneNumber phone, CodePurpose purpose, string typed, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var code = await codes.FindOpenAsync(kind, phone, cancellationToken);
        if (code is null || code.Purpose != purpose || !code.CanBeTried(now))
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
}
