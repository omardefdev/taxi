using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Taxi.Shared.Json;

namespace Taxi.Shared.Primitives;

/// <summary>
/// A place on the earth in WGS84, in degrees with six decimals, which is about ten centimetres. In
/// the database it is <c>geography(Point,4326)</c>, and in JSON an object with <c>lat</c> and <c>lng</c>.
/// </summary>
[JsonConverter(typeof(GeoPointJsonConverter))]
public sealed record GeoPoint
{
    private const int Decimals = 6;

    /// <summary>The middle radius of the earth. The ball differs from the real form by less than 0.6 percent.</summary>
    public const double EarthRadiusMetres = 6_371_008.8;

    public GeoPoint(double lat, double lng)
    {
        if (!IsLatitude(lat))
        {
            throw new ArgumentOutOfRangeException(nameof(lat), "A latitude is from -90 to 90.");
        }

        if (!IsLongitude(lng))
        {
            throw new ArgumentOutOfRangeException(nameof(lng), "A longitude is from -180 to 180.");
        }

        Lat = double.Round(lat, Decimals);
        Lng = double.Round(lng, Decimals);
    }

    /// <summary>The latitude, north is positive.</summary>
    public double Lat { get; }

    /// <summary>The longitude, east is positive.</summary>
    public double Lng { get; }

    /// <summary>
    /// The distance as the crow flies, without a question to a service or to the database. It is up to
    /// 0.6 percent away from what <c>ST_Distance</c> says.
    /// </summary>
    public double MetresTo(GeoPoint other)
    {
        // The form of haversine, which stays exact for two places that are close together.
        var (lat, otherLat) = (double.DegreesToRadians(Lat), double.DegreesToRadians(other.Lat));
        var northward = Math.Sin((otherLat - lat) / 2);
        var eastward = Math.Sin(double.DegreesToRadians(other.Lng - Lng) / 2);
        var part = (northward * northward) + (Math.Cos(lat) * Math.Cos(otherLat) * eastward * eastward);
        return 2 * EarthRadiusMetres * Math.Asin(Math.Sqrt(Math.Min(1, part)));
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Lat} {Lng}");

    /// <summary>Whether a number of somebody else can be a latitude.</summary>
    public static bool IsLatitude(double value) => value is >= -90 and <= 90;

    /// <summary>Whether a number of somebody else can be a longitude.</summary>
    public static bool IsLongitude(double value) => value is >= -180 and <= 180;

    private sealed class GeoPointJsonConverter : JsonConverter<GeoPoint>
    {
        public override GeoPoint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonParts.Read<Parts>(ref reader, options) is { Lat: { } lat, Lng: { } lng }
            && IsLatitude(lat)
            && IsLongitude(lng)
                ? new(lat, lng)
                : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, GeoPoint value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteNumber("lat", value.Lat);
            writer.WriteNumber("lng", value.Lng);
            writer.WriteEndObject();
        }

        private sealed record Parts(
            [property: JsonPropertyName("lat")] double? Lat,
            [property: JsonPropertyName("lng")] double? Lng);
    }
}
