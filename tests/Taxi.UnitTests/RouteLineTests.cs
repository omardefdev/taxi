using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

public class RouteLineTests
{
    /// <summary>The first way of a route from the university of Damascus, as OSRM wrote it. © OpenStreetMap contributors.</summary>
    private const string Line = "uxi|~@qaqedAhO@lA`@";

    [Fact]
    public void A_line_is_read_into_its_places_and_written_back_to_the_same_text()
    {
        var places = RouteLine.Read(Line);

        // The test of the apps reads the same text into the same places.
        Assert.Equal([new(33.510811, 36.283433), new(33.51055, 36.283432), new(33.510511, 36.283415)], places);
        Assert.Equal(Line, RouteLine.Write(places));
        Assert.InRange(places[0].MetresTo(new(33.51081, 36.28374)), 0, 100);
    }

    [Fact]
    public void The_ends_of_the_earth_and_an_empty_line_come_back()
    {
        GeoPoint[] places = [new(90, 180), new(-90, -180), new(0, 0), new(-0.000001, 0.000001), new(-0.000001, 0.000001), new(90, -180)];

        Assert.Equal(places, RouteLine.Read(RouteLine.Write(places)));
        Assert.Equal("", RouteLine.Write([]));
        Assert.Empty(RouteLine.Read(""));
    }

    [Theory]
    [InlineData("uxi|~@")]
    [InlineData("uxi|~@qaqedAhO")]
    [InlineData("uxi|~")]
    [InlineData("33.51 36.28")]
    [InlineData("سسسس")]
    [InlineData("~~~~~~~~~~~~")]
    [InlineData("____________?")]
    public void A_text_that_is_no_line_is_refused_and_not_repeated(string text)
    {
        Assert.DoesNotContain(text, Assert.Throws<FormatException>(() => RouteLine.Read(text)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(33.51081, 36.28374, 33.52983, 36.32512, 4385)]
    [InlineData(33.51081, 36.28374, 36.20993, 37.12103, 309064)]
    [InlineData(33.51081, 36.28374, 33.51081, 36.28374, 0)]
    [InlineData(0, 179.999, 0, -179.999, 222)]
    [InlineData(0, 0, 0, 180, 20015115)]
    public void The_distance_as_the_crow_flies_is_right_within_a_percent(double lat, double lng, double otherLat, double otherLng, double metres)
    {
        var distance = new GeoPoint(lat, lng).MetresTo(new(otherLat, otherLng));

        Assert.InRange(distance, metres * 0.994, metres * 1.006);
        Assert.Equal(distance, new GeoPoint(otherLat, otherLng).MetresTo(new(lat, lng)), 6);
    }
}
