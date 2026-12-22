using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Taxi.Shared.Json;

namespace Taxi.Shared.Primitives;

/// <summary>
/// An amount with its currency. In the database it is <c>numeric(18,2)</c> beside the code, and in
/// JSON a decimal string beside the code. An amount that needs rounding is refused: the rule that
/// made it decides how to round.
/// </summary>
[JsonConverter(typeof(MoneyJsonConverter))]
public sealed partial record Money
{
    private const decimal Limit = 10_000_000_000_000_000m;

    public Money(decimal amount, string currency)
    {
        if (!IsAmount(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "An amount has at most 16 digits and 2 decimals.");
        }

        if (!IsCurrency(currency))
        {
            throw new ArgumentException("A currency is an ISO 4217 code of three capital letters.", nameof(currency));
        }

        // Always two decimals, so that equal amounts also look equal.
        Amount = decimal.Round(amount, 2) + 0.00m;
        Currency = currency;
    }

    /// <summary>With exactly two decimals.</summary>
    public decimal Amount { get; private init; }

    /// <summary>The ISO 4217 code, for example <c>SYP</c>.</summary>
    public string Currency { get; private init; }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Amount:F2} {Currency}");

    internal static bool IsAmount(decimal amount) => decimal.Abs(amount) < Limit && decimal.Round(amount, 2) == amount;

    internal static bool IsCurrency(string? currency) =>
        currency is { Length: 3 } && currency.All(char.IsAsciiLetterUpper);

    private sealed partial class MoneyJsonConverter : JsonConverter<Money>
    {
        public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var parts = JsonParts.Read<Parts>(ref reader, options);
            if (parts?.Amount is { } text
                && AmountForm().IsMatch(text)
                && decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
                && IsAmount(amount)
                && IsCurrency(parts.Currency))
            {
                return new(amount, parts.Currency!);
            }

            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("amount", value.Amount.ToString("F2", CultureInfo.InvariantCulture));
            writer.WriteString("currency", value.Currency);
            writer.WriteEndObject();
        }

        [GeneratedRegex(@"\A-?[0-9]{1,16}(\.[0-9]{1,2})?\z", RegexOptions.CultureInvariant)]
        private static partial Regex AmountForm();

        private sealed record Parts(
            [property: JsonPropertyName("amount")] string? Amount,
            [property: JsonPropertyName("currency")] string? Currency);
    }
}
