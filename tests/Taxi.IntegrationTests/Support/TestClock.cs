namespace Taxi.IntegrationTests.Support;

/// <summary>
/// A clock that only the test moves. A pause of a background worker still takes real time, so the
/// server works as usual while its time stands still.
/// </summary>
public sealed class TestClock : TimeProvider
{
    // With parts of a second, and none smaller than the microseconds that the database keeps.
    private long _ticks = new DateTimeOffset(2027, 3, 1, 20, 59, 30, TimeSpan.Zero).UtcTicks + 6_543_210;

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);

    public void Advance(TimeSpan time) => Interlocked.Add(ref _ticks, time.Ticks);
}
