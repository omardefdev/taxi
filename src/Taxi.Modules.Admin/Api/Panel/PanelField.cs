using Taxi.Shared.Errors;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// One field of a record, for the view <c>_Field</c>. The same description serves three pages: the form,
/// the values as a text for who may only see, and the question before a deletion.
/// </summary>
/// <param name="Name">The name of the field in the form. It is its <c>id</c> as well.</param>
/// <param name="Label">Its words.</param>
/// <param name="Kind">What a person does with it.</param>
/// <param name="Value">What stands in it, as it was typed or as it is stored. For a flag <see cref="On"/> or null.</param>
internal sealed record PanelField(string Name, PanelText Label, PanelFieldKind Kind, string? Value)
{
    /// <summary>What a flag that is set sends. A flag that is not set sends nothing, as a browser does it.</summary>
    public const string On = "on";

    public bool IsRequired { get; init; }

    /// <summary>The most characters. The server checks it again.</summary>
    public int? Longest { get; init; }

    /// <summary>The limits or another help, in the language of the page.</summary>
    public string? Hint { get; init; }

    /// <summary>For a choice: what a person can choose, in the language of the page.</summary>
    public IReadOnlyList<PanelOption> Options { get; init; } = [];

    /// <summary>Why the server refused the value, or null.</summary>
    public LocalizedText? Error { get; init; }

    public bool IsOn => Value == On;

    /// <summary>What a reader sees: the words of the chosen option, or the value itself.</summary>
    public string? Shown => Kind == PanelFieldKind.Choice ? Options.FirstOrDefault(option => option.Value == Value)?.Text : Value;

    /// <summary>A number, a day and a list of corners run from left to right on every page. A name keeps its own direction.</summary>
    public string Direction => Kind is PanelFieldKind.Text or PanelFieldKind.Paragraph ? "auto" : "ltr";

    /// <summary>
    /// The keyboard of a phone. A number is a field for a text: a field for a number refuses the Arabic-Indic
    /// digits before the server sees them.
    /// </summary>
    public string? Keyboard => Kind switch
    {
        PanelFieldKind.Number => "numeric",
        PanelFieldKind.Amount => "decimal",
        // The whole one, for the signs between the numbers.
        PanelFieldKind.Day or PanelFieldKind.Time => "text",
        _ => null,
    };

    /// <summary>Whether it is one line that a person types. The server reads it, also a number, a day and a time.</summary>
    public bool IsTyped => Kind is PanelFieldKind.Text or PanelFieldKind.Number or PanelFieldKind.Amount or PanelFieldKind.Day or PanelFieldKind.Time;

    /// <summary>The limit of a point to the north and to the south, or to the east and to the west.</summary>
    public int MostDegrees => Kind == PanelFieldKind.Latitude ? 90 : 180;

    public string? Invalid => Error is null ? null : "true";

    /// <summary>The parts of the page that a screen reader reads with the field.</summary>
    public string? DescribedBy => (Hint, Error) switch
    {
        (null, null) => null,
        (not null, null) => HintId,
        (null, not null) => ErrorId,
        _ => $"{HintId} {ErrorId}",
    };

    public string HintId => Name + "-hint";

    public string ErrorId => Name + "-error";
}

/// <summary>What a person does with a field.</summary>
internal enum PanelFieldKind
{
    Text,

    /// <summary>A whole number, in both forms of the digits.</summary>
    Number,

    /// <summary>An amount with at most two decimals, in both forms of the digits.</summary>
    Amount,

    /// <summary>
    /// A day of the calendar, as <c>2027-03-01</c>. It is a field for a text: a field for a day shows the order
    /// and the digits of the browser, and drops what it cannot read before the server can say why.
    /// </summary>
    Day,

    /// <summary>A time of the day, as <c>14:30</c>.</summary>
    Time,

    /// <summary>
    /// One of the two numbers of a point, which a click on the map fills. It is a field for a number, as
    /// the script of the map reads it.
    /// </summary>
    Latitude,

    /// <summary>The other one.</summary>
    Longitude,

    /// <summary>Several lines.</summary>
    Lines,

    /// <summary>One line that is too long for a field of one line.</summary>
    Paragraph,

    /// <summary>One of a list.</summary>
    Choice,

    /// <summary>Yes or no.</summary>
    Flag,
}

/// <summary>One line of a choice.</summary>
/// <param name="Value">What the form sends.</param>
/// <param name="Text">What a person reads, in the language of the page.</param>
internal sealed record PanelOption(string Value, string Text);
