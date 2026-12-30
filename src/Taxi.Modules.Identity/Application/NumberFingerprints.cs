using System.Security.Cryptography;
using System.Text;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Identity.Application;

/// <summary>Knows the number key of the database.</summary>
internal interface INumberKeys
{
    /// <summary>
    /// The number key, or null when this server cannot read it. Then the log has an error, and whoever asks goes on
    /// without the fingerprints. Ask before a transaction begins.
    /// </summary>
    Task<NumberHash?> FindAsync(CancellationToken cancellationToken);
}

/// <summary>Makes the fingerprint of a number. It holds the key, so it is no record.</summary>
internal sealed class NumberHash(byte[] key)
{
    /// <summary>The fingerprint of a number in the form E.164, which every number has here.</summary>
    public byte[] Of(PhoneNumber phone) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(phone.Value));
}

/// <summary>What the server keeps of a number whose account is gone.</summary>
internal interface INumberFingerprintStore
{
    /// <summary>For reading only.</summary>
    Task<NumberFingerprint?> FindAsync(byte[] fingerprint, CancellationToken cancellationToken);

    /// <summary>Locked until the end of the step.</summary>
    Task<NumberFingerprint?> LockAsync(byte[] fingerprint, CancellationToken cancellationToken);

    void Add(NumberFingerprint fingerprint);

    /// <summary>
    /// Removes at once, within the step, the rows without a block whose deletion was before a moment. A row that another
    /// step holds stays for the next time.
    /// </summary>
    Task RemoveOldAsync(DateTimeOffset before, CancellationToken cancellationToken);
}

/// <summary>
/// Two things outlive an account: the block of staff (F-12 BR-10), and the messages that the limit counts (F-01 BR-3).
/// All steps of a number run in its turn, so nobody else changes its row meanwhile.
/// </summary>
internal sealed class NumberFingerprints(INumberFingerprintStore store)
{
    /// <summary>Whether staff blocked an account that this number had. Without the key nobody can say, and the answer is no.</summary>
    public async Task<bool> IsBlockedAsync(NumberHash? hash, PhoneNumber phone, CancellationToken cancellationToken) =>
        await FindAsync(hash, phone, cancellationToken) is { IsBlocked: true };

    /// <summary>When messages went to the number before its account was deleted, and after a moment.</summary>
    public async Task<IReadOnlyList<DateTimeOffset>> SentAfterAsync(
        NumberHash? hash, PhoneNumber phone, DateTimeOffset moment, CancellationToken cancellationToken) =>
        [.. (await FindAsync(hash, phone, cancellationToken))?.SentAt.Where(sent => sent > moment) ?? []];

    /// <summary>Keeps what the block and the limit need of a number, and removes the old rows of others.</summary>
    /// <param name="hash">The number key.</param>
    /// <param name="phone">The number whose account goes now.</param>
    /// <param name="wasBlocked">Whether staff had blocked the account.</param>
    /// <param name="sentAt">When the messages went out whose rows go with the account.</param>
    /// <param name="countedAfter">The begin of the window of the limit.</param>
    /// <param name="now">The moment of the deletion.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task KeepAsync(
        NumberHash hash,
        PhoneNumber phone,
        bool wasBlocked,
        IReadOnlyList<DateTimeOffset> sentAt,
        DateTimeOffset countedAfter,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var fingerprint = hash.Of(phone);
        var row = await store.LockAsync(fingerprint, cancellationToken);
        if (row is null)
        {
            row = new() { Fingerprint = fingerprint };
            store.Add(row);
        }

        row.Keep(wasBlocked, row.SentAt.Concat(sentAt).Where(sent => sent > countedAfter), now);
        await store.RemoveOldAsync(now - NumberFingerprint.Life, cancellationToken);
    }

    private async Task<NumberFingerprint?> FindAsync(NumberHash? hash, PhoneNumber phone, CancellationToken cancellationToken) =>
        hash is null ? null : await store.FindAsync(hash.Of(phone), cancellationToken);
}
