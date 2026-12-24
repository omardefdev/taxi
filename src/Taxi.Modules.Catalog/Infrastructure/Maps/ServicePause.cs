namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>
/// Leaves a service alone for a while after several failures in a row, so that nobody waits for a
/// service that is down. The first call after the pause is a new try, and the others go on without an
/// answer until its result is there.
/// </summary>
internal sealed class ServicePause(TimeProvider clock)
{
    /// <summary>So many failures in a row begin a pause.</summary>
    public const int Failures = 5;

    public static readonly TimeSpan Length = TimeSpan.FromSeconds(10);

    private readonly Lock _lock = new();
    private int _failures;
    private DateTimeOffset? _since;

    /// <summary>One call to the service.</summary>
    /// <param name="IsTry">Whether it is the first one after a pause.</param>
    public readonly record struct Call(bool IsTry);

    /// <summary>Null during a pause: the service is not asked.</summary>
    public Call? Begin()
    {
        lock (_lock)
        {
            if (_failures < Failures)
            {
                return new Call(IsTry: false);
            }

            // A clock that somebody set back must not make a long pause.
            var now = clock.GetUtcNow();
            if (_since is { } since && now >= since && now - since < Length)
            {
                return null;
            }

            _since = now;
            return new Call(IsTry: true);
        }
    }

    public void Succeeded()
    {
        lock (_lock)
        {
            _failures = 0;
        }
    }

    /// <summary>Counts a failure and returns how many there are in a row. A call that began before the pause does not make it longer.</summary>
    public int Failed(Call call)
    {
        lock (_lock)
        {
            _failures++;
            if (call.IsTry || _failures == Failures)
            {
                _since = clock.GetUtcNow();
            }

            return _failures;
        }
    }

    /// <summary>The caller went away before the result. When the call was the try, the next one is it.</summary>
    public void Abandoned(Call call)
    {
        lock (_lock)
        {
            if (call.IsTry)
            {
                _since = null;
            }
        }
    }
}
