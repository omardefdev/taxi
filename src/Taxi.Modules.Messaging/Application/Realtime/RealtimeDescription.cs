using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Taxi.Shared.Json;
using Taxi.Shared.Primitives;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>
/// What a client has to know about the channel, as <c>api/realtime.v1.json</c>: where the hubs are, what
/// the envelope looks like, and every event. The schemas have the form of <c>api/openapi.v1.json</c>, so
/// that one tool makes the Dart types of both files.
/// </summary>
internal sealed class RealtimeDescription(RealtimeCatalog catalog)
{
    private static readonly JsonSerializerOptions Form = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly (RealtimeHubs Hub, string Name, string Path)[] Hubs =
    [
        (RealtimeHubs.Rider, "rider", RealtimeRoutes.Rider),
        (RealtimeHubs.Driver, "driver", RealtimeRoutes.Driver),
        (RealtimeHubs.Admin, "admin", RealtimeRoutes.Admin),
    ];

    /// <summary>The content of the file.</summary>
    public string Write()
    {
        var schemas = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
        var envelope = Refer(typeof(RealtimeEnvelope), schemas);
        var events = catalog.All.Select(known => (JsonNode)new JsonObject
        {
            ["type"] = known.Type.Name,
            ["version"] = known.Type.Version,
            ["module"] = known.Type.Module,
            ["hubs"] = new JsonArray([.. Hubs.Where(hub => known.Type.Hubs.HasFlag(hub.Hub)).Select(hub => (JsonNode)hub.Name)]),
            ["data"] = Refer(known.Data, schemas),
        }).ToArray();

        var described = new JsonObject
        {
            ["info"] = new JsonObject
            {
                ["title"] = "Taxi realtime channel",
                ["description"] = "The messages of the server over SignalR. The rules are in docs/spec/02-conventions.md.",
                ["version"] = "v1",
            },
            ["hubs"] = new JsonObject(Hubs.Select(hub => KeyValuePair.Create(hub.Name, (JsonNode?)hub.Path))),
            ["clientMethod"] = RealtimeRoutes.ClientMethod,
            ["signOfLifeSeconds"] = (int)RealtimeTimes.SignOfLife.TotalSeconds,
            ["deadAfterSeconds"] = (int)RealtimeTimes.DeadAfter.TotalSeconds,
            ["envelope"] = envelope,
            ["events"] = new JsonArray(events),
            ["components"] = new JsonObject { ["schemas"] = new JsonObject(schemas) },
        };
        return described.ToJsonString(Form) + "\n";
    }

    /// <summary>The schema of a type. One with a name of its own is described once, and the others point to it.</summary>
    private static JsonObject Refer(Type type, SortedDictionary<string, JsonNode?> schemas)
    {
        if (Simple(type) is { } simple)
        {
            return simple;
        }

        var form = JsonRules.Options.GetTypeInfo(type);
        switch (form.Kind)
        {
            case JsonTypeInfoKind.Enumerable:
                return new() { ["type"] = "array", ["items"] = Refer(form.ElementType!, schemas) };
            case JsonTypeInfoKind.Dictionary when form.KeyType == typeof(string):
                return new() { ["type"] = "object", ["additionalProperties"] = Refer(form.ElementType!, schemas) };
        }

        // The place is taken first, because a type can hold itself.
        if (schemas.TryAdd(type.Name, null))
        {
            schemas[type.Name] = type.IsEnum ? DescribeNames(type)
                : type == typeof(GeoPoint) ? DescribePoint()
                : DescribeProperties(form, schemas);
        }

        return new() { ["$ref"] = "#/components/schemas/" + type.Name };
    }

    private static JsonObject? Simple(Type type) => Type.GetTypeCode(type) switch
    {
        _ when type.IsEnum => null,
        TypeCode.String => new() { ["type"] = "string" },
        TypeCode.Boolean => new() { ["type"] = "boolean" },
        TypeCode.Int32 => new() { ["type"] = "integer", ["format"] = "int32" },
        TypeCode.Int64 => new() { ["type"] = "integer", ["format"] = "int64" },
        TypeCode.Double => new() { ["type"] = "number", ["format"] = "double" },
        _ when type == typeof(Guid) => new() { ["type"] = "string", ["format"] = "uuid" },
        _ when type == typeof(DateTimeOffset) => new() { ["type"] = "string", ["format"] = "date-time" },

        // The body of any event.
        _ when type == typeof(JsonElement) => [],
        _ => null,
    };

    private static JsonObject DescribeNames(Type type) => new()
    {
        ["enum"] = new JsonArray([.. Enum.GetNames(type).Select(name => (JsonNode)name)]),
        ["type"] = "string",
    };

    /// <summary>A converter writes it. The host describes the same form in the other file, so both make one Dart type.</summary>
    private static JsonObject DescribePoint() => new()
    {
        ["required"] = new JsonArray("lat", "lng"),
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["lat"] = Degrees(90),
            ["lng"] = Degrees(180),
        },
        ["description"] = "A place in WGS84, in degrees with six decimals.",
    };

    private static JsonObject Degrees(int most) =>
        new() { ["maximum"] = most, ["minimum"] = -most, ["type"] = "number", ["format"] = "double" };

    private static JsonObject DescribeProperties(JsonTypeInfo form, SortedDictionary<string, JsonNode?> schemas)
    {
        if (form.Kind != JsonTypeInfoKind.Object)
        {
            // A converter writes it, and only its author knows the form.
            throw new InvalidOperationException($"{form.Type.Name} has a form of its own. Teach it to {nameof(RealtimeDescription)}, as the host knows it.");
        }

        var properties = new JsonObject();
        foreach (var property in form.Properties)
        {
            var schema = Refer(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, schemas);
            if (property.IsGetNullable)
            {
                // Nothing may stand beside a reference, so it is wrapped.
                schema = schema.ContainsKey("$ref") ? new() { ["allOf"] = new JsonArray(schema) } : schema;
                schema["nullable"] = true;
            }

            properties[property.Name] = schema;
        }

        return new()
        {
            // The server always writes every property, also one that is null.
            ["required"] = new JsonArray([.. form.Properties.Select(property => (JsonNode)property.Name)]),
            ["type"] = "object",
            ["properties"] = properties,
        };
    }
}
