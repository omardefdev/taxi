using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the codes in <c>identity.verification_codes</c>.</summary>
internal sealed class CodeStore(IdentityDbContext context) : ICodeStore
{
    public async Task<IReadOnlyList<DateTimeOffset>> SentAfterAsync(
        PhoneNumber phone, DateTimeOffset moment, int atMost, CancellationToken cancellationToken) =>
        await context.VerificationCodes
            .Where(code => code.Phone == phone && code.SentAt > moment)
            .OrderByDescending(code => code.SentAt)
            .Select(code => code.SentAt)
            .Take(atMost)
            .ToListAsync(cancellationToken);

    public Task<VerificationCode?> FindOpenAsync(AccountKind kind, PhoneNumber phone, CancellationToken cancellationToken) =>
        context.VerificationCodes
            .Where(code => code.Phone == phone && code.AccountKind == kind && code.EndedAt == null)
            .OrderByDescending(code => code.SentAt)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(VerificationCode code) => context.VerificationCodes.Add(code);
}
