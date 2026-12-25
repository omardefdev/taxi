namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>
/// One copy of something for the whole process, read again when it is old or after a change in this
/// process. A change of another process shows when the copy is old.
/// </summary>
/// <param name="clock">The clock of the server.</param>
/// <param name="read">Reads it from the database.</param>
internal sealed class ProcessCopy<T>(TimeProvider clock, Func<CancellationToken, Task<T>> read) : IDisposable
{
    /// <summary>So long a change of another process may stay unseen. The rule is one minute.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    // One at a time, so that a copy that is due is read once and not by every caller.
    private readonly SemaphoreSlim _reading = new(1);
    private long _changes;
    private volatile Copy? _copy;

    public async ValueTask<T> GetAsync(CancellationToken cancellationToken)
    {
        if (Fresh() is { } copy)
        {
            return copy.Value;
        }

        await _reading.WaitAsync(cancellationToken);
        try
        {
            if (Fresh() is { } newer)
            {
                return newer.Value;
            }

            // Both are read before the table, so a change during the reading makes this copy old at once.
            var (changes, time) = (Interlocked.Read(ref _changes), clock.GetUtcNow());
            var value = await read(cancellationToken);
            _copy = new(value, changes, time);
            return value;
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

    /// <summary>The value as it was at one time.</summary>
    /// <param name="Value">The value.</param>
    /// <param name="Changes">How many changes this process had made.</param>
    /// <param name="Time">When the reading began.</param>
    private sealed record Copy(T Value, long Changes, DateTimeOffset Time);
}
