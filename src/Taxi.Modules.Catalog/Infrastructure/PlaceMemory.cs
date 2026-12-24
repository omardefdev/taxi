using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>One copy of the table for the whole process.</summary>
internal sealed class PlaceMemory(IServiceScopeFactory scopes, TimeProvider clock) : IPlaceMemory, IDisposable
{
    /// <summary>So long a change of another process may stay unseen.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    // One at a time, so that a table that is due is read once and not by every search.
    private readonly SemaphoreSlim _reading = new(1);
    private long _changes;
    private volatile Copy? _copy;

    public async ValueTask<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken)
    {
        if (Fresh() is { } copy)
        {
            return copy.Places;
        }

        await _reading.WaitAsync(cancellationToken);
        try
        {
            if (Fresh() is { } newer)
            {
                return newer.Places;
            }

            // Both are read before the table, so a change during the reading makes this copy old at once.
            var (changes, time) = (Interlocked.Read(ref _changes), clock.GetUtcNow());
            await using var scope = scopes.CreateAsyncScope();
            var places = await scope.ServiceProvider.GetRequiredService<IPlaceStore>().ReadAsync(cancellationToken);
            var read = new Copy([.. places.Select(place => new KnownPlace(place))], changes, time);
            _copy = read;
            return read.Places;
        }
        finally
        {
            _reading.Release();
        }
    }

    public void Forget() => Interlocked.Increment(ref _changes);

    public void Dispose() => _reading.Dispose();

    private Copy? Fresh()
    {
        // A clock that somebody set back must not keep an old copy.
        return _copy is { } copy && copy.Changes == Interlocked.Read(ref _changes)
            && clock.GetUtcNow() - copy.Time is var age && age >= TimeSpan.Zero && age <= Lifetime
                ? copy
                : null;
    }

    /// <summary>The places as they were at one time.</summary>
    private sealed class Copy(IReadOnlyList<KnownPlace> places, long changes, DateTimeOffset time)
    {
        public IReadOnlyList<KnownPlace> Places { get; } = places;

        /// <summary>How many changes this process had made.</summary>
        public long Changes { get; } = changes;

        public DateTimeOffset Time { get; } = time;
    }
}
