using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the number fingerprints in <c>identity.number_fingerprints</c>.</summary>
internal sealed class NumberFingerprintStore(IdentityDbContext context) : INumberFingerprintStore
{
    public Task<NumberFingerprint?> FindAsync(byte[] fingerprint, CancellationToken cancellationToken) =>
        context.NumberFingerprints.AsNoTracking().SingleOrDefaultAsync(row => row.Fingerprint == fingerprint, cancellationToken);

    public async Task<NumberFingerprint?> LockAsync(byte[] fingerprint, CancellationToken cancellationToken) =>
        (await context.NumberFingerprints
            .FromSql($"SELECT * FROM identity.number_fingerprints WHERE fingerprint = {fingerprint} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();

    public void Add(NumberFingerprint fingerprint) => context.NumberFingerprints.Add(fingerprint);

    // A row that another deletion holds is left out, so two deletions never wait for each other.
    public Task RemoveOldAsync(DateTimeOffset before, CancellationToken cancellationToken) => context.Database.ExecuteSqlAsync(
        $"""
        DELETE FROM identity.number_fingerprints WHERE fingerprint IN (
            SELECT fingerprint FROM identity.number_fingerprints
            WHERE NOT is_blocked AND deleted_at < {before} FOR UPDATE SKIP LOCKED)
        """,
        cancellationToken);
}
