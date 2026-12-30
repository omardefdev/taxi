namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// The points of one driver in one hour, close together (PLAN-21 section 3.12). It is no record, because it holds places.
/// </summary>
internal sealed class LocationTrack
{
    public required Guid DriverId { get; init; }

    /// <summary>The hour of the moments that count, by UTC.</summary>
    public required DateTimeOffset Hour { get; init; }

    /// <summary>The first day of the month of the measured times, by UTC. The points of one partition have one month.</summary>
    public required DateOnly Month { get; init; }

    /// <summary>
    /// Zero for the points of the partition of the month. Points that came from <c>location_pings_elsewhere</c> get the next
    /// number of their driver in each run, so no run changes the track of another one.
    /// </summary>
    public required int Part { get; init; }

    public required int PointCount { get; init; }

    /// <summary>The points in the form of <see cref="TrackForm"/>.</summary>
    public required byte[] Points { get; init; }

    /// <summary>The tracks of points of one driver and of any months.</summary>
    /// <param name="pings">All of his points of one part, in the order of their measured times.</param>
    public static IReadOnlyList<LocationTrack> Of(int part, IReadOnlyList<LocationPing> pings) =>
    [
        .. from month in Numbered(pings)
           from hour in month.Points.GroupBy(point => point.Hour)
           select new LocationTrack
           {
               DriverId = pings[0].DriverId,
               Hour = hour.Key,
               Month = month.Month.First,
               Part = part,
               PointCount = hour.Count(),
               Points = TrackForm.Write(hour.Key, [.. hour]),
           },
    ];

    /// <summary>
    /// Whether tracks hold exactly these points, each one once, in its order and in the row of its hour. It reads the tracks
    /// as everybody does who wants a trace, so it finds a mistake of the form too.
    /// </summary>
    public static bool AreSame(IReadOnlyList<LocationPing> pings, IReadOnlyCollection<LocationTrack> tracks)
    {
        var wanted = Numbered(pings).ToDictionary(month => month.Month.First, month => month.Points);
        if (tracks.Any(track => !wanted.ContainsKey(track.Month)))
        {
            return false;
        }

        try
        {
            return wanted.All(month =>
            {
                var found = tracks.Where(track => track.Month == month.Key).SelectMany(Checked).OrderBy(point => point.Ordinal).ToList();
                return found.Count == month.Value.Count && found.Zip(month.Value).All(pair => pair.First.IsSameAs(pair.Second));
            });
        }
        catch (InvalidDataException)
        {
            return false;
        }

        static IReadOnlyList<TrackPoint> Checked(LocationTrack track)
        {
            var points = track.Read();
            return points.Count == track.PointCount && points.All(point => point.Hour == track.Hour)
                ? points
                : throw new InvalidDataException("A track holds other points than its row says.");
        }
    }

    public IReadOnlyList<TrackPoint> Read() => TrackForm.Read(Hour, Points);

    private static IEnumerable<(PointMonth Month, IReadOnlyList<TrackPoint> Points)> Numbered(IReadOnlyList<LocationPing> pings) =>
        pings.GroupBy(ping => PointMonth.Of(ping.MeasuredAt)).Select(month => (month.Key, (IReadOnlyList<TrackPoint>)[.. month.Select(TrackPoint.Of)]));
}
