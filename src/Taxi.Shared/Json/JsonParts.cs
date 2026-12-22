using System.Text.Json;

namespace Taxi.Shared.Json;

/// <summary>For the converter of a value that is an object in JSON, such as an amount or a place.</summary>
internal static class JsonParts
{
    /// <summary>
    /// Reads the parts of the value. When one is wrong, the error names the whole value by its full
    /// path in the body. A nested reader would name the part, and with a path that begins at the value.
    /// </summary>
    public static T? Read<T>(ref Utf8JsonReader reader, JsonSerializerOptions options)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(ref reader, options);
        }
        catch (JsonException)
        {
            throw new JsonException();
        }
    }
}
