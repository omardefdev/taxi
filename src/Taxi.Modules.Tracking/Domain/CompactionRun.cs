namespace Taxi.Modules.Tracking.Domain;

/// <summary>What became of a run of the compaction. The table has the name.</summary>
internal enum CompactionResult
{
    /// <summary>Every point was found in the tracks, and the raw ones are gone.</summary>
    Compacted,

    /// <summary>A point was not found in the tracks, so the raw ones stay. A person has to look.</summary>
    Differs,

    /// <summary>It ended before it knew, and another run goes on.</summary>
    Failed,
}

/// <summary>One run of the compaction, for one partition. It names no driver and holds no place.</summary>
internal sealed class CompactionRun
{
    public required Guid Id { get; init; }

    /// <summary>The partition whose points it took.</summary>
    public required string Partition { get; init; }

    public required DateTimeOffset BeganAt { get; init; }

    /// <summary>Null while it works, and after its server died until the next run.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    public CompactionResult? Result { get; set; }

    /// <summary>The points that were compared with the tracks.</summary>
    public long Points { get; private set; }

    /// <summary>The tracks that hold them.</summary>
    public long Tracks { get; private set; }

    /// <summary>The bytes of the points in these tracks.</summary>
    public long Bytes { get; private set; }

    public void Count(IReadOnlyCollection<LocationPing> pings, IReadOnlyCollection<LocationTrack> tracks)
    {
        Points += pings.Count;
        Tracks += tracks.Count;
        Bytes += tracks.Sum(track => (long)track.Points.Length);
    }
}
