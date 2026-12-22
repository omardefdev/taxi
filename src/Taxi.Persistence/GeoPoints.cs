using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NetTopologySuite.Geometries;
using Taxi.Shared.Primitives;

namespace Taxi.Persistence;

/// <summary>The questions about places that the database answers. Use them inside a query.</summary>
public static class GeoPoints
{
    internal const string ColumnType = "geography (point, 4326)";

    /// <summary>The distance on the earth in metres: <c>ST_Distance</c>.</summary>
    public static double DistanceMetres(GeoPoint from, GeoPoint to) =>
        throw new InvalidOperationException("Only a database query can call this method.");

    internal static void Configure(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<GeoPoint>().HaveConversion<ToPoint>().HaveColumnType(ColumnType);
        configuration.DefaultTypeMapping<GeoPoint>().HasConversion<ToPoint>().HasColumnType(ColumnType);
    }

    internal static void Configure(ModelBuilder modelBuilder) =>
        modelBuilder.HasDbFunction(() => DistanceMetres(null!, null!)).HasName("st_distance").IsBuiltIn();

    /// <summary>PostGIS writes the longitude first.</summary>
    private sealed class ToPoint() : ValueConverter<GeoPoint, Point>(
        place => new Point(place.Lng, place.Lat) { SRID = 4326 },
        point => new GeoPoint(point.Y, point.X));
}
