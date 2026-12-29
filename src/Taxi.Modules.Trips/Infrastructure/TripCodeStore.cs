using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>Keeps the codes in <c>trips.trip_codes</c>. A scope remembers up to which number it has read the taken ones.</summary>
internal sealed class TripCodeStore(TripsDbContext context, ICodeSeal seal, OpenedCodes opened) : ITripCodeStore
{
    private readonly HashSet<string> _taken = new(StringComparer.Ordinal);
    private long _readUpTo;

    public Task<TripCode?> FindAsync(Guid tripId, DateTimeOffset since, CancellationToken cancellationToken) =>
        context.TripCodes.AsNoTracking()
            .SingleOrDefaultAsync(code => code.TripId == tripId && code.EndedAt == null && code.MadeAt >= since, cancellationToken);

    public async Task AddAsync(TripCode code, CancellationToken cancellationToken)
    {
        context.TripCodes.Add(code);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task SetAttemptsAsync(Guid codeId, int left, CancellationToken cancellationToken) =>
        context.TripCodes.Where(code => code.Id == codeId)
            .ExecuteUpdateAsync(change => change.SetProperty(code => code.AttemptsLeft, left), cancellationToken);

    public Task EndAsync(Guid tripId, DateTimeOffset now, CancellationToken cancellationToken) =>
        context.TripCodes.Where(code => code.TripId == tripId && code.EndedAt == null)
            .ExecuteUpdateAsync(
                change => change
                    .SetProperty(code => code.EndedAt, now)
                    .SetProperty(code => code.Sms, code => code.Sms == TripCodeSms.Waiting ? TripCodeSms.Impossible : code.Sms),
                cancellationToken);

    public Task ClearAsync(Guid tripId, DateTimeOffset now, CancellationToken cancellationToken) =>
        // A code that has not ended has its digits, so this finds it too.
        context.TripCodes.Where(code => code.TripId == tripId && code.Sealed != null)
            .ExecuteUpdateAsync(
                change => change
                    .SetProperty(code => code.EndedAt, code => code.EndedAt ?? now)
                    .SetProperty(code => code.Sealed, (string?)null)
                    .SetProperty(code => code.Sms, code => code.Sms == TripCodeSms.Waiting ? TripCodeSms.Impossible : code.Sms),
                cancellationToken);

    public async Task<IReadOnlySet<string>> ReadTakenAsync(CancellationToken cancellationToken)
    {
        var kept = await Kept.Select(code => new { code.Id, code.Number }).ToListAsync(cancellationToken);
        opened.KeepOnly(kept.Select(code => code.Id).ToHashSet());
        var unknown = new List<Guid>();
        foreach (var code in kept)
        {
            _readUpTo = Math.Max(_readUpTo, code.Number);
            if (opened.TryGet(code.Id, out var digits))
            {
                _taken.Add(digits);
            }
            else
            {
                unknown.Add(code.Id);
            }
        }

        if (unknown.Count > 0)
        {
            await OpenAsync(Kept.Where(code => unknown.Contains(code.Id)), cancellationToken);
        }

        return _taken;
    }

    public async Task<IReadOnlySet<string>> TakeTurnAsync(CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended('trips.trip_codes', 0))", cancellationToken);
        await OpenAsync(Kept.Where(code => code.Number > _readUpTo), cancellationToken);
        return _taken;
    }

    public async Task<IReadOnlySet<string>> ListOwnAsync(Guid tripId, CancellationToken cancellationToken) =>
        (await Kept.Where(code => code.TripId == tripId).Select(code => code.Sealed!).ToListAsync(cancellationToken))
            .Select(kept => seal.Open(tripId, kept)).OfType<string>().ToHashSet(StringComparer.Ordinal);

    /// <summary>The codes of open trips, also the ones that a trip had before. The ones of a trip that has ended have no digits.</summary>
    private IQueryable<TripCode> Kept => context.TripCodes.AsNoTracking().Where(code => code.Sealed != null);

    private async Task OpenAsync(IQueryable<TripCode> codes, CancellationToken cancellationToken)
    {
        var rows = await codes.Select(code => new { code.Id, code.TripId, code.Number, Sealed = code.Sealed! }).ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            _readUpTo = Math.Max(_readUpTo, row.Number);
            // What no key opens is nobody's code any more: its trip counts as one with a locked code.
            if (seal.Open(row.TripId, row.Sealed) is { } digits)
            {
                opened.Keep(row.Id, digits);
                _taken.Add(digits);
            }
        }
    }
}
