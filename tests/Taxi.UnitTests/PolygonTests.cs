using System.Text.Json;
using Taxi.Shared.Json;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>What makes a polygon at all. The limits of a zone belong to the module Catalog.</summary>
public class PolygonTests
{
    private static readonly GeoPoint A = new(36.1, 37.1), B = new(36.1, 37.2), C = new(36.2, 37.2);

    [Fact]
    public void Fewer_than_three_corners_or_two_at_one_place_are_no_border()
    {
        GeoPoint[][] wrong = [[], [A, B], [A, B, B, C], [A, B, C, A], [A, A, A]];

        Assert.All(wrong, corners =>
        {
            Assert.False(GeoPolygon.IsBorder(corners));
            Assert.Throws<ArgumentException>(() => new GeoPolygon(corners));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GeoPolygon>(JsonSerializer.Serialize(corners, JsonRules.Options), JsonRules.Options));
        });
    }

    [Fact]
    public void It_keeps_its_corners_in_their_order_and_direction()
    {
        GeoPolygon polygon = new(A, B, C);

        Assert.Equal([A, B, C], polygon.Corners);
        Assert.Equal(polygon, new GeoPolygon(A, B, C));
        Assert.Equal(polygon.GetHashCode(), new GeoPolygon(A, B, C).GetHashCode());
        Assert.NotEqual(polygon, new GeoPolygon(C, B, A));
        Assert.NotEqual(polygon, new GeoPolygon(B, C, A));
        Assert.NotEqual(polygon, new GeoPolygon(A, B, C, new(36.2, 37.1)));
        Assert.Equal("36.1 37.1, 36.1 37.2, 36.2 37.2", polygon.ToString());
    }

    [Fact]
    public void In_json_it_is_a_list_of_places()
    {
        const string Json = """[{"lat":36.1,"lng":37.1},{"lat":36.1,"lng":37.2},{"lat":36.2,"lng":37.2}]""";

        Assert.Equal(Json, JsonSerializer.Serialize(new GeoPolygon(A, B, C), JsonRules.Options));
        Assert.Equal(new GeoPolygon(A, B, C), JsonSerializer.Deserialize<GeoPolygon>(Json, JsonRules.Options));
        Assert.All(
            ["""[{"lat":36.1,"lng":37.1},{"lat":36.1,"lng":37.2},null]""", """[{"lat":91,"lng":37.1},{"lat":36.1,"lng":37.2},{"lat":36.2,"lng":37.2}]""", "{}"],
            wrong => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GeoPolygon>(wrong, JsonRules.Options)));
    }
}
