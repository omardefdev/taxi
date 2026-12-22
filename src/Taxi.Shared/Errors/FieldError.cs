using System.Globalization;

namespace Taxi.Shared.Errors;

/// <summary>Why one field is refused. The app decides by the code and may show the message.</summary>
/// <param name="Code">One of the reasons in docs/spec/02-conventions.md section 5.</param>
/// <param name="Message">The same for a person.</param>
public sealed record FieldError(string Code, LocalizedText Message)
{
    /// <summary>The field is missing or empty.</summary>
    public static FieldError Required { get; } =
        new("required", new("هذا الحقل مطلوب.", "This field is required."));

    /// <summary>The value has another form or type.</summary>
    public static FieldError Malformed { get; } =
        new("malformed", new("القيمة ليست بالصيغة الصحيحة.", "The value does not have the right form."));

    /// <summary>The value is not one of the known ones.</summary>
    public static FieldError UnknownValue { get; } =
        new("unknown_value", new("القيمة غير معروفة.", "The value is not known."));

    /// <summary>The value is outside its limits. The message names both.</summary>
    public static FieldError OutOfRange(IFormattable minimum, IFormattable maximum)
    {
        var from = minimum.ToString(null, CultureInfo.InvariantCulture);
        var to = maximum.ToString(null, CultureInfo.InvariantCulture);
        return new("out_of_range", new($"القيمة المسموحة من {from} إلى {to}.", $"The value must be {from} to {to}."));
    }
}
