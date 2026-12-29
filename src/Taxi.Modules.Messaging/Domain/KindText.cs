using System.Text;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>
/// One text of a kind in one language, as its words, its values and the parts that can be left out
/// (PLAN-19 section 3.3). A value stands in braces, and a part that goes with its value in square brackets.
/// </summary>
internal sealed class KindText
{
    /// <summary>The most characters of a text as it is written, with its braces and brackets.</summary>
    public const int Longest = NotificationTextForm.Longest;

    /// <summary>The most SMS that a text may need with its longest values (C-16 BR-7).</summary>
    public const int MostSms = 2;

    private static readonly FieldError NotOneLine = Refusal(
        "malformed", "النص سطر واحد بلا رموز تحكم.", "The text is one line without control characters.");

    private static readonly FieldError NoPair = Refusal(
        "malformed", "كل قوس يُفتح ويُغلق، ولا قوس داخل قوس.", "Each bracket and each brace has its pair, and none stands inside another one.");

    private static readonly FieldError NothingInside = Refusal(
        "malformed", "بين القوسين المربعين قيمة واحدة على الأقل.", "Square brackets hold at least one value.");

    private static readonly FieldError NothingOutside = Refusal(
        "malformed", "يبقى شيء من النص خارج الأقواس المربعة.", "Something of the text stands outside the square brackets.");

    private static readonly FieldError TooManySms = Refusal(
        "out_of_range", "النص أطول من رسالتين نصيتين مع أطول القيم.", "With its longest values the text needs more than two SMS.");

    private static readonly char[] Signs = ['{', '}', '[', ']'];

    private readonly IReadOnlyList<Part> _parts;

    private KindText(IReadOnlyList<Part> parts) => _parts = parts;

    /// <summary>
    /// Reads a text. The one check of the table in PLAN-19 section 3.14: the page asks it before it stores a
    /// text, and a notification before it uses one.
    /// </summary>
    /// <param name="kind">The kind that the text is for.</param>
    /// <param name="text">The text as it is written.</param>
    /// <param name="language">The language of the text, for the length of its values.</param>
    /// <param name="error">Why the text is none for this kind, or null.</param>
    /// <returns>The text, or null when it is refused.</returns>
    public static KindText? Read(NotificationKind kind, string? text, Language language, out FieldError? error)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            error = FieldError.Required;
            return null;
        }

        error = text.Any(sign => char.IsControl(sign) || sign is '\u2028' or '\u2029') ? NotOneLine
            : text.Length > Longest ? FieldError.OutOfRange(1, Longest)
            : null;
        if (error is not null || Split(text, out error) is not { } parts || (error = CheckValues(kind, parts)) is not null)
        {
            return null;
        }

        var read = new KindText(parts);
        error = SmsLength.Of(read.Fill(kind.LongestValues, language)) > MostSms ? TooManySms : null;
        return error is null ? read : null;
    }

    /// <summary>The text with its values. A part in square brackets is left out when one of its values is missing.</summary>
    /// <param name="values">The values that are known, by their names.</param>
    /// <param name="language">The language of the text.</param>
    public string Fill(IReadOnlyDictionary<string, LocalizedText> values, Language language)
    {
        var filled = new StringBuilder();
        foreach (var part in _parts.Where(part => !part.CanBeLeftOut || part.Values.All(values.ContainsKey)))
        {
            foreach (var piece in part.Pieces)
            {
                // A value is written as it is. Nothing in it is read as a brace or as a bracket.
                filled.Append(piece.IsValue ? values[piece.Text].In(language) : piece.Text);
            }
        }

        return filled.ToString();
    }

    private static FieldError? CheckValues(NotificationKind kind, IReadOnlyList<Part> parts)
    {
        var named = parts.SelectMany(part => part.Values).ToHashSet(StringComparer.Ordinal);
        if (named.FirstOrDefault(name => kind.Values.All(value => value.Name != name)) is { } unknown)
        {
            return Refusal("unknown_value", $"لا قيمة باسم {{{unknown}}} في هذا الإشعار.", $"This notification has no value {{{unknown}}}.");
        }

        if (kind.Values.FirstOrDefault(value => !value.CanBeMissing && !named.Contains(value.Name)) is { } forgotten)
        {
            return Refusal("required", $"القيمة {{{forgotten.Name}}} لازمة في هذا النص.", $"This text needs the value {{{forgotten.Name}}}.");
        }

        var bare = parts.Where(part => !part.CanBeLeftOut).SelectMany(part => part.Values).ToHashSet(StringComparer.Ordinal);
        if (kind.Values.FirstOrDefault(value => value.CanBeMissing && bare.Contains(value.Name)) is { } outside)
        {
            return Refusal(
                "malformed",
                $"القيمة {{{outside.Name}}} قد لا تُعرف، فيجب أن تكون بين قوسين مربعين.",
                $"The value {{{outside.Name}}} can be missing, so it stands inside square brackets.");
        }

        return parts.Any(part => part.CanBeLeftOut && !part.Values.Any()) ? NothingInside
            : parts.All(part => part.CanBeLeftOut || part.Pieces.All(piece => string.IsNullOrWhiteSpace(piece.Text))) ? NothingOutside
            : null;
    }

    private static List<Part>? Split(string text, out FieldError? error)
    {
        var parts = new List<Part>();
        var pieces = new List<Piece>();
        var inside = false;
        error = null;
        for (var at = 0; at < text.Length;)
        {
            switch (text[at])
            {
                case '[' when !inside:
                case ']' when inside:
                    parts.Add(new(pieces, CanBeLeftOut: inside));
                    pieces = [];
                    inside = !inside;
                    at++;
                    break;
                case '{' when text.IndexOfAny(Signs, at + 1) is var end && end > at + 1 && text[end] == '}':
                    pieces.Add(new(text[(at + 1)..end], IsValue: true));
                    at = end + 1;
                    break;
                case '[' or ']' or '{' or '}':
                    error = NoPair;
                    return null;
                default:
                    var next = text.IndexOfAny(Signs, at);
                    next = next < 0 ? text.Length : next;
                    pieces.Add(new(text[at..next], IsValue: false));
                    at = next;
                    break;
            }
        }

        if (inside)
        {
            error = NoPair;
            return null;
        }

        parts.Add(new(pieces, CanBeLeftOut: false));
        return parts;
    }

    private static FieldError Refusal(string code, string arabic, string english) => new(code, new(arabic, english));

    private sealed record Part(IReadOnlyList<Piece> Pieces, bool CanBeLeftOut)
    {
        public IEnumerable<string> Values => Pieces.Where(piece => piece.IsValue).Select(piece => piece.Text);
    }

    private readonly record struct Piece(string Text, bool IsValue);
}
