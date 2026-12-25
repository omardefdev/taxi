using System.Text.Json;
using System.Text.Json.Serialization;

namespace Taxi.Shared.Primitives;

/// <summary>
/// A piece of the earth inside one closed border without a hole. The corners stand in their order, and
/// the last one joins the first one by itself. In the database it is <c>geography(Polygon,4326)</c>, and
/// in JSON a list of places. It says nothing about a good border: the module that keeps one has its limits.
/// </summary>
[JsonConverter(typeof(GeoPolygonJsonConverter))]
public sealed class GeoPolygon : IEquatable<GeoPolygon>
{
    public const int FewestCorners = 3;

    private readonly GeoPoint[] _corners;

    public GeoPolygon(params IEnumerable<GeoPoint> corners)
    {
        _corners = [.. corners];
        if (!IsBorder(_corners))
        {
            throw new ArgumentException("A border has 3 corners or more, and no two at one place follow each other.", nameof(corners));
        }
    }

    /// <summary>In the order and in the direction in which they were given.</summary>
    public IReadOnlyList<GeoPoint> Corners => _corners;

    /// <summary>Whether these corners of somebody else can be a border at all.</summary>
    public static bool IsBorder(IReadOnlyList<GeoPoint> corners) =>
        corners.Count >= FewestCorners
        && !corners.Where((corner, index) => corner == corners[(index + 1) % corners.Count]).Any();

    /// <summary>Equal corners in the same order. Another first corner or the other direction is another value.</summary>
    public bool Equals(GeoPolygon? other) => other is not null && _corners.AsSpan().SequenceEqual(other._corners);

    public override bool Equals(object? obj) => Equals(obj as GeoPolygon);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var corner in _corners)
        {
            hash.Add(corner);
        }

        return hash.ToHashCode();
    }

    /// <summary>One value for the audit log: the corners as <see cref="GeoPoint.ToString"/> writes them.</summary>
    public override string ToString() => string.Join(", ", (IEnumerable<GeoPoint>)_corners);

    private sealed class GeoPolygonJsonConverter : JsonConverter<GeoPolygon>
    {
        public override GeoPolygon Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<GeoPoint?[]>(ref reader, options) is { } corners
            && Array.TrueForAll(corners, corner => corner is not null)
            && IsBorder(corners!)
                ? new(corners!)
                : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, GeoPolygon value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value._corners, options);
    }
}
