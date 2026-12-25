using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NetTopologySuite.Geometries;
using Taxi.Shared.Primitives;

namespace Taxi.Persistence;

/// <summary>The questions about polygons that the database answers. Use them inside a query.</summary>
public static class GeoPolygons
{
    internal const string ColumnType = "geography (polygon, 4326)";

    /// <summary>
    /// <c>ST_Covers</c> leaves a gap between two polygons that share a side: of 100 points on a short side
    /// about six lie in neither, 0.000004 m away. With this distance the border belongs to both.
    /// </summary>
    private const double BorderMetres = 0.01;

    /// <summary>Two polygons whose insides meet, whatever their borders do (DE-9IM).</summary>
    private const string InsidesMeet = "T********";

    /// <summary>Whether a polygon holds a point, on the earth and not on a flat sheet. The border belongs to it.</summary>
    public static bool Covers(GeoPolygon polygon, GeoPoint point) => throw OutsideAQuery();

    /// <summary>
    /// Whether two polygons share more than a border. It looks at their corners on a flat sheet, where a
    /// side that both have is the same line for both.
    /// </summary>
    public static bool Overlap(GeoPolygon one, GeoPolygon other) => throw OutsideAQuery();

    /// <summary>The area on the earth: <c>ST_Area</c>.</summary>
    public static double SquareMetres(GeoPolygon polygon) => throw OutsideAQuery();

    /// <summary>The middle on the earth, by the area: <c>ST_Centroid</c>. It can lie outside the polygon.</summary>
    public static GeoPoint MiddleOf(GeoPolygon polygon) => throw OutsideAQuery();

    internal static void Configure(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<GeoPolygon>().HaveConversion<ToPolygon>().HaveColumnType(ColumnType);
        configuration.DefaultTypeMapping<GeoPolygon>().HasConversion<ToPolygon>().HasColumnType(ColumnType);
    }

    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDbFunction(() => SquareMetres(null!)).HasName("st_area").IsBuiltIn();
        modelBuilder.HasDbFunction(() => MiddleOf(null!)).HasName("st_centroid").IsBuiltIn();
        // The first one uses an index. The second one looks at every row, and there are few polygons.
        modelBuilder.HasDbFunction(() => Covers(null!, null!)).HasTranslation(parts => Ask(
            "st_dwithin", parts[0], parts[1], new SqlConstantExpression(BorderMetres, new DoubleTypeMapping("double precision"))));
        modelBuilder.HasDbFunction(() => Overlap(null!, null!)).HasTranslation(parts => Ask(
            "st_relate", Flat(parts[0]), Flat(parts[1]), new SqlConstantExpression(InsidesMeet, new StringTypeMapping("text", dbType: null))));
    }

    private static SqlFunctionExpression Ask(string function, params SqlExpression[] parts) => new(
        function, parts, nullable: true, argumentsPropagateNullability: [true, true, false], typeof(bool), new BoolTypeMapping("boolean"));

    private static SqlUnaryExpression Flat(SqlExpression polygon) =>
        new(ExpressionType.Convert, polygon, typeof(GeoPolygon), new FlatMapping());

    private static InvalidOperationException OutsideAQuery() => new("Only a database query can call this method.");

    /// <summary>The type of the same polygon without the earth. A query only names it.</summary>
    private sealed class FlatMapping() : RelationalTypeMapping("geometry", typeof(GeoPolygon))
    {
        protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters) => this;
    }

    /// <summary>
    /// PostGIS writes the longitude first, and the first corner again at the end. The corners keep their
    /// direction, because every answer is the same for both.
    /// </summary>
    private sealed class ToPolygon() : ValueConverter<GeoPolygon, Polygon>(
        border => Write(border),
        polygon => new GeoPolygon(polygon.Shell.Coordinates.SkipLast(1).Select(corner => new GeoPoint(corner.Y, corner.X))))
    {
        private static Polygon Write(GeoPolygon border) =>
            new(new LinearRing([.. border.Corners.Append(border.Corners[0]).Select(corner => new Coordinate(corner.Lng, corner.Lat))]))
            {
                SRID = 4326,
            };
    }
}
