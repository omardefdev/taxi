namespace Taxi.Modules.Catalog.Domain;

/// <summary>A record with a name in Arabic and in English. Among the records of its kind each name stands once in its language.</summary>
internal abstract class NamedRecord : CatalogRecord
{
    public string NameArabic { get; private set; } = "";

    /// <summary>Null only for a zone without an English name.</summary>
    public string? NameEnglish { get; private set; }

    /// <summary>The compared form, <see cref="RecordText.FormOf"/>.</summary>
    public string NameArabicForm { get; private set; } = "";

    /// <summary>The compared form, or null without an English name.</summary>
    public string? NameEnglishForm { get; private set; }

    /// <param name="arabic">A clean name.</param>
    /// <param name="english">A clean name. An empty one counts as none.</param>
    public void Name(string arabic, string? english)
    {
        (NameArabic, NameArabicForm) = (arabic, RecordText.FormOf(arabic));
        (NameEnglish, NameEnglishForm) = string.IsNullOrEmpty(english) ? (null, null) : (english, RecordText.FormOf(english));
    }

    /// <summary>The names for the entry of the audit log, before the other fields.</summary>
    protected IReadOnlyList<(string Field, string? Value)> With(params ReadOnlySpan<(string Field, string? Value)> others) =>
        [("name_arabic", NameArabic), ("name_english", NameEnglish), .. others];
}
