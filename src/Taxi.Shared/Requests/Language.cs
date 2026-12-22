using System.Text.Json.Serialization;

namespace Taxi.Shared.Requests;

/// <summary>
/// The language of the texts that a person reads. It never changes a number or a date. In JSON, in
/// a header and in the database it is <c>ar</c> or <c>en</c>.
/// </summary>
public enum Language
{
    /// <summary><c>ar</c>, also when a request names no language that the system has.</summary>
    [JsonStringEnumMemberName(Languages.Arabic)]
    Arabic,

    /// <summary><c>en</c>.</summary>
    [JsonStringEnumMemberName(Languages.English)]
    English,
}

/// <summary>The codes of the languages.</summary>
public static class Languages
{
    public const string Arabic = "ar";
    public const string English = "en";

    /// <summary>The code of a language.</summary>
    public static string CodeOf(Language language) => language switch
    {
        Language.Arabic => Arabic,
        Language.English => English,
        _ => throw new ArgumentOutOfRangeException(nameof(language)),
    };

    /// <summary>The language of a stored code.</summary>
    public static Language Parse(string code) => code switch
    {
        Arabic => Language.Arabic,
        English => Language.English,
        _ => throw new FormatException("The text is no code of a language."),
    };
}
