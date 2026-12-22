using System.Text.Json;
using System.Text.Json.Serialization;

namespace Taxi.Shared.Json;

/// <summary>
/// The form of JSON in the whole system, docs/spec/02-conventions.md section 4: names in camelCase,
/// enumerations as the strings of the glossary, times in UTC with <c>Z</c>, numbers as numbers.
/// </summary>
public static class JsonRules
{
    /// <summary>For everything that is not written by the host itself, for example the body of an event.</summary>
    public static JsonSerializerOptions Options { get; } = Create();

    /// <summary>Applies the rules to the options of somebody else.</summary>
    public static void Apply(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = false;
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        options.Converters.Add(new UtcTimeConverter());
    }

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions();
        Apply(options);
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
