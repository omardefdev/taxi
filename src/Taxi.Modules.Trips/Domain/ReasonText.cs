using Taxi.Shared.Errors;
using Taxi.Shared.Maps;

namespace Taxi.Modules.Trips.Domain;

/// <summary>A short text of a person about a trip. It stands in a trip event and in an audit entry, and nowhere else.</summary>
internal static class ReasonText
{
    public const int Longest = 200;

    /// <summary>The clean text, or <c>common.validation_failed</c> at the field. It has 1 to 200 characters.</summary>
    public static string Require(string? text, string field)
    {
        var clean = PlaceName.Clean(text);
        new Validation()
            .Require(clean.Length > 0, field, FieldError.Required)
            .Require(clean.Length <= Longest, field, FieldError.OutOfRange(1, Longest))
            .Require(PlaceName.IsPlainText(clean), field, FieldError.Malformed)
            .ThrowIfAny();
        return clean;
    }
}
