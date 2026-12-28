using System.Globalization;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>How a value looks inside a text, the same under every culture (PLAN-19 section 3.3).</summary>
internal static class TextForms
{
    /// <summary>A number of minutes with its noun, in the form that each language asks for.</summary>
    public static LocalizedText Minutes(int count)
    {
        var number = count.ToString(CultureInfo.InvariantCulture);
        return new(
            count switch
            {
                1 => "دقيقة واحدة",
                2 => "دقيقتين",
                // From 100 on the last two digits decide.
                _ when count % 100 is >= 3 and <= 10 => $"{number} دقائق",
                _ => $"{number} دقيقة",
            },
            count == 1 ? $"{number} minute" : $"{number} minutes");
    }

    /// <summary>The minutes until an arrival: whole ones, rounded up, and at least one.</summary>
    public static LocalizedText Arrival(int seconds) => Minutes(Math.Max(1, (seconds + 59) / 60));

    /// <summary>An amount as a page of the panel shows it: a whole one without decimals, another one with two, and its code.</summary>
    public static LocalizedText Amount(Money amount) => Same(
        amount.Amount.ToString(amount.Amount == decimal.Truncate(amount.Amount) ? "0" : "0.00", CultureInfo.InvariantCulture) + " " + amount.Currency);

    /// <summary>The number of a trip, without a sign between its digits.</summary>
    public static LocalizedText Number(long number) => Same(number.ToString(CultureInfo.InvariantCulture));

    /// <summary>A value that is the same in both languages, such as a name.</summary>
    public static LocalizedText Same(string value) => new(value, value);
}
