using Taxi.Shared.Requests;

namespace Taxi.Shared.Errors;

/// <summary>A text in both languages. Neither may be empty, so a missing translation stops the start.</summary>
public sealed record LocalizedText
{
    public LocalizedText(string arabic, string english)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(arabic);
        ArgumentException.ThrowIfNullOrWhiteSpace(english);
        Arabic = arabic;
        English = english;
    }

    public string Arabic { get; }

    public string English { get; }

    /// <summary>The text in one language.</summary>
    public string In(Language language) => language == Language.English ? English : Arabic;
}
