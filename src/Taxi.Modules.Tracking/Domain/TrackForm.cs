namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// The form in which a track holds its points. The first byte is the version of the form, and then comes the number of the
/// first point. Each point has its moment, its latitude and its longitude as differences to what the last two points promise:
/// a vehicle and a clock mostly go on as they went. A small number takes one byte. What seldom changes, the verdict and the
/// mark of a mock location, stands only where it changes.
/// </summary>
internal static class TrackForm
{
    private const byte Version = 1;

    /// <summary>The bits of the byte that stands where something changes: three for the verdict, one for the mock, one for a left-out number.</summary>
    private const int VerdictBits = 7, MockBit = 8, SkipBit = 16;

    /// <param name="hour">The hour of the track.</param>
    /// <param name="points">Points of this hour, in the order of their numbers.</param>
    public static byte[] Write(DateTimeOffset hour, IReadOnlyList<TrackPoint> points)
    {
        var bytes = new List<byte>(16 + (points.Count * 6)) { Version };
        Add(bytes, (ulong)points[0].Ordinal);
        var (moments, lats, lngs) = (new Guess(), new Guess(), new Guess());
        var (ordinal, marks) = (points[0].Ordinal, 0);
        foreach (var point in points)
        {
            var (skipped, now) = (point.Ordinal - ordinal, (int)point.Verdict | (point.IsMock ? MockBit : 0));
            if (skipped < 0)
            {
                throw new ArgumentException("The points of a track stand in the order of their numbers.", nameof(points));
            }

            var isMarked = skipped > 0 || now != marks;
            Add(bytes, (Fold(moments.DifferenceTo((point.CountsAt - hour).Ticks / TimeSpan.TicksPerMillisecond)) << 1) | (isMarked ? 1UL : 0));
            if (isMarked)
            {
                bytes.Add((byte)(now | (skipped > 0 ? SkipBit : 0)));
                if (skipped > 0)
                {
                    Add(bytes, (ulong)skipped);
                }
            }

            Add(bytes, Fold(lats.DifferenceTo(point.Lat)));
            Add(bytes, Fold(lngs.DifferenceTo(point.Lng)));
            (ordinal, marks) = (point.Ordinal + 1, now);
        }

        return [.. bytes];
    }

    /// <exception cref="InvalidDataException">The bytes are no track. It says nothing of what they hold.</exception>
    public static IReadOnlyList<TrackPoint> Read(DateTimeOffset hour, byte[] bytes)
    {
        var at = 0;
        if (NextByte() != Version)
        {
            throw new InvalidDataException("A track has a form that this version does not know.");
        }

        var points = new List<TrackPoint>();
        var (moments, lats, lngs) = (new Guess(), new Guess(), new Guess());
        var (ordinal, marks) = ((int)Next(), 0);
        while (at < bytes.Length)
        {
            var moment = Next();
            if ((moment & 1) == 1)
            {
                marks = NextByte();
                if ((marks & SkipBit) != 0)
                {
                    ordinal += (int)Next();
                }
            }

            points.Add(new()
            {
                Ordinal = ordinal++,
                CountsAt = hour.AddMilliseconds(moments.Add(Unfold(moment >> 1))),
                Lat = (int)lats.Add(Unfold(Next())),
                Lng = (int)lngs.Add(Unfold(Next())),
                Verdict = (PointVerdict)(marks & VerdictBits),
                IsMock = (marks & MockBit) != 0,
            });
        }

        return points;

        byte NextByte() => at < bytes.Length ? bytes[at++] : throw new InvalidDataException("A track ends in the middle of a point.");

        ulong Next()
        {
            var (value, shift) = (0UL, 0);
            while (true)
            {
                var part = NextByte();
                value |= (ulong)(part & 127) << shift;
                if (part < 128)
                {
                    return value;
                }

                if ((shift += 7) > 63)
                {
                    throw new InvalidDataException("A track has a number that is too long.");
                }
            }
        }
    }

    /// <summary>Seven bits in a byte, the smallest first. The eighth one says that another byte follows.</summary>
    private static void Add(List<byte> bytes, ulong value)
    {
        for (; value > 127; value >>= 7)
        {
            bytes.Add((byte)(value | 128));
        }

        bytes.Add((byte)value);
    }

    /// <summary>A number on either side of zero as one above it, so that a small one stays small.</summary>
    private static ulong Fold(long value) => (ulong)((value << 1) ^ (value >> 63));

    private static long Unfold(ulong value) => (long)(value >> 1) ^ -(long)(value & 1);

    /// <summary>What comes next when the last step repeats itself.</summary>
    private struct Guess
    {
        private long _last, _step;
        private bool _hasLast;

        public long DifferenceTo(long value)
        {
            var difference = value - _last - _step;
            Take(value);
            return difference;
        }

        public long Add(long difference)
        {
            var value = _last + _step + difference;
            Take(value);
            return value;
        }

        private void Take(long value) => (_step, _last, _hasLast) = (_hasLast ? value - _last : 0, value, true);
    }
}
