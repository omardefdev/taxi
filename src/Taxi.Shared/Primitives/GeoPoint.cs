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

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Lat} {Lng}");

    private static bool IsLatitude(double value) => value is >= -90 and <= 90;

    private static bool IsLongitude(double value) => value is >= -180 and <= 180;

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
