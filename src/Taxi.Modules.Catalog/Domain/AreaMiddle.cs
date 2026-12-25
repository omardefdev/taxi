using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>The middle of several areas together.</summary>
internal static class AreaMiddle
{
    /// <summary>
    /// The middle of the middles on the earth, in which a larger area counts more. It can lie outside all of
    /// them. Where two overlap, the shared piece counts twice, which moves a first view and nothing else.
    /// </summary>
    /// <param name="areas">The middle and the size of each area.</param>
    /// <returns>Null without an area.</returns>
    public static GeoPoint? Of(IReadOnlyCollection<(GeoPoint Middle, double SquareMetres)> areas)
    {
        var (x, y, z) = (0d, 0d, 0d);
        foreach (var (middle, size) in areas)
        {
            var (lat, lng) = (double.DegreesToRadians(middle.Lat), double.DegreesToRadians(middle.Lng));
            x += size * Math.Cos(lat) * Math.Cos(lng);
            y += size * Math.Cos(lat) * Math.Sin(lng);
            z += size * Math.Sin(lat);
        }

        return areas.Count == 0
            ? null
            : new(double.RadiansToDegrees(Math.Atan2(z, Math.Sqrt((x * x) + (y * y)))), double.RadiansToDegrees(Math.Atan2(y, x)));
    }
}
