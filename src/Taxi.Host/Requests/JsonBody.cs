using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Taxi.Host.Requests;

/// <summary>Tells whether two bodies say the same.</summary>
internal static class JsonBody
{
    /// <summary>
    /// The SHA-256 of a body without its spaces and with the members of each object in one order. A body that is
    /// no JSON counts as it came. The endpoint refuses it later.
    /// </summary>
    public static byte[] HashOf(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var form = new ArrayBufferWriter<byte>(body.Length);
            using (var writer = new Utf8JsonWriter(form))
            {
                Write(document.RootElement, writer);
            }

            return SHA256.HashData(form.WrittenSpan);
        }
        catch (Exception failure) when (failure is JsonException or InvalidOperationException)
        {
            // The second one is a text with half of a pair of UTF-16.
            return SHA256.HashData(body);
        }
    }

    private static void Write(JsonElement element, Utf8JsonWriter writer)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var member in element.EnumerateObject().OrderBy(member => member.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(member.Name);
                    Write(member.Value, writer);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    Write(item, writer);
                }

                writer.WriteEndArray();
                break;
            default:
                element.WriteTo(writer);
                break;
        }
    }
}
