using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// Makes the number key once for the database, and reads it. It stands in <c>identity.number_keys</c>, protected by the key
/// ring of the panel like the codes of the open trips, so a copy of the database alone matches no number. A server keeps
/// it in its memory for as long as it runs. Nothing replaces a key that cannot be read.
/// </summary>
internal sealed partial class NumberKeys(
    IServiceScopeFactory scopes, IDataProtectionProvider protection, TimeProvider clock, ILogger<NumberKeys> logger) : INumberKeys
{
    private const string Purpose = "taxi number key 1";

    private volatile NumberHash? _known;

    public async Task<NumberHash?> FindAsync(CancellationToken cancellationToken)
    {
        if (_known is { } known)
        {
            return known;
        }

        // A scope of its own: the key is no part of the step of whoever asks.
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        try
        {
            var stored = await ReadAsync(context, cancellationToken) ?? await MakeAsync(context, cancellationToken);
            return _known = new(protection.CreateProtector(Purpose).Unprotect(stored));
        }
#pragma warning disable CA1031 // Without the keys of the panel the framework throws more than one type.
        catch (Exception failure) when (failure is not OperationCanceledException && !IsOfDatabase(failure))
#pragma warning restore CA1031
        {
            // No text of the failure: it could name a part of a key.
            LogUnreadable(logger, failure.GetType().Name);
            return null;
        }
    }

    private static Task<byte[]?> ReadAsync(IdentityDbContext context, CancellationToken cancellationToken) =>
        context.NumberKeys.Where(row => row.Id == NumberKey.TheOne).Select(row => row.ProtectedKey).SingleOrDefaultAsync(cancellationToken);

    /// <summary>Two servers that make one at the same moment both use the one that came first.</summary>
    private async Task<byte[]> MakeAsync(IdentityDbContext context, CancellationToken cancellationToken)
    {
        var made = protection.CreateProtector(Purpose).Protect(RandomNumberGenerator.GetBytes(HMACSHA256.HashSizeInBytes));
        await context.Database.ExecuteSqlAsync(
            $"INSERT INTO identity.number_keys (id, protected_key, created_at) VALUES ({NumberKey.TheOne}, {made}, {clock.GetUtcNow()}) ON CONFLICT DO NOTHING",
            cancellationToken);
        return (await ReadAsync(context, cancellationToken))!;
    }

    private static bool IsOfDatabase(Exception failure) =>
        failure is System.Data.Common.DbException || failure.InnerException is System.Data.Common.DbException;

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "The number key cannot be read: {Failure}. A block of a deleted account is not seen, and no account can be deleted")]
    private static partial void LogUnreadable(ILogger logger, string failure);
}
