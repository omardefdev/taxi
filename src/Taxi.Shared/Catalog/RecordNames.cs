using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Catalog;

/// <summary>The two names of a record of the catalog. A zone may have no English one.</summary>
public sealed record RecordNames(string Arabic, string? English)
{
    /// <summary>The name for a reader. A record without an English name shows its Arabic one.</summary>
    public string In(Language language) => language == Language.English ? English ?? Arabic : Arabic;

    /// <summary>Notes what is wrong with a name that a person typed. It counts as <see cref="PlaceName.Clean"/> writes it.</summary>
    internal static void Check(string? text, bool isRequired, int longest, string field, Validation validation)
    {
        var name = PlaceName.Clean(text);
        validation
            .Require(name.Length > 0 || !isRequired, field, FieldError.Required)
            .Require(name.Length <= longest, field, FieldError.OutOfRange(isRequired ? 1 : 0, longest))
            .Require(PlaceName.IsPlainText(name), field, FieldError.Malformed);
    }

    /// <summary>Notes what is wrong with a number that a person typed.</summary>
    internal static void Check(int? number, int from, int to, string field, Validation validation) => validation
        .Require(number is not null, field, FieldError.Required)
        .Require(number is null || (number >= from && number <= to), field, FieldError.OutOfRange(from, to));
}

/// <summary>A record that a form offers in a list to choose from.</summary>
/// <param name="Id">Its identifier.</param>
/// <param name="Names">Its names.</param>
/// <param name="Places">The capacity of a service type, or the seats of a vehicle type.</param>
/// <param name="IsActive">False for a service type that is switched off.</param>
public sealed record RecordChoice(Guid Id, RecordNames Names, int Places, bool IsActive);
