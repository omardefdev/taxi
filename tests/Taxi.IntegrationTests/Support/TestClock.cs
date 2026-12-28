namespace Taxi.IntegrationTests.Support;

/// <summary>
/// A clock that only the test moves. A pause of a background worker still takes real time, so the
/// server works as usual while its time stands still. A test of something that a worker does again and
/// again sets <see cref="MovesPeriods"/>, and a test of a limit of time sets <see cref="MovesPauses"/>.
/// </summary>
public sealed class TestClock : TimeProvider
{
    private readonly Lock _lock = new();
    private readonly List<MovedTimer> _timers = [];

    // With parts of a second, and none smaller than the microseconds that the database keeps.
    private long _ticks = new DateTimeOffset(2027, 3, 1, 20, 59, 30, TimeSpan.Zero).UtcTicks + 6_543_210;

    /// <summary>Whether a timer with a period waits for the test as well. Set it before the server starts.</summary>
    public bool MovesPeriods { get; set; }

    /// <summary>
    /// Whether a timer that rings once waits for the test as well: the longest wait for an answer, and
    /// the pause of a worker. Set it before the server starts, or when the server has found its fast store.
    /// </summary>
    public bool MovesPauses { get; set; }

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);

    /// <summary>Moves the time, and calls every timer of the test that is due then, once.</summary>
    public void Advance(TimeSpan time)
    {
        var now = Interlocked.Add(ref _ticks, time.Ticks);
        List<MovedTimer> due;
        lock (_lock)
        {
            due = [.. _timers.Where(timer => timer.IsDue(now))];
        }

        due.ForEach(timer => timer.Call());
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (period > TimeSpan.Zero ? !MovesPeriods : !MovesPauses)
        {
            return base.CreateTimer(callback, state, dueTime, period);
        }

        var timer = new MovedTimer(this, () => callback(state));
        timer.Change(dueTime, period);
        lock (_lock)
        {
            _timers.Add(timer);
        }

        return timer;
    }

    private sealed class MovedTimer(TestClock clock, Action callback) : ITimer
    {
        private long _due = long.MaxValue;
        private TimeSpan _period;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _period = period;
            Interlocked.Exchange(ref _due, After(dueTime));
            return true;
        }

        public bool IsDue(long now) => Interlocked.Read(ref _due) <= now;

        public void Call()
        {
            Interlocked.Exchange(ref _due, After(_period));
            callback();
        }

        public void Dispose()
        {
            lock (clock._lock)
            {
                clock._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        private long After(TimeSpan time) => time == Timeout.InfiniteTimeSpan ? long.MaxValue : (clock.GetUtcNow() + time).UtcTicks;
    }
}
