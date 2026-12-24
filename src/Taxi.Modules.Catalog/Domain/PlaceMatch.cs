namespace Taxi.Modules.Catalog.Domain;

/// <summary>How well a name of the places table matches what a person typed. The first one is the best.</summary>
internal enum PlaceRank
{
    /// <summary>The name equals the text.</summary>
    Same = 1,

    /// <summary>The name begins with the text.</summary>
    Begins,

    /// <summary>Every word of the text is a word of the name, or the beginning of one.</summary>
    HasWords,

    /// <summary>The same, and a word of 4 letters or more has one wrong letter.</summary>
    HasSimilarWords,
}

/// <summary>A text in the form in which names are compared, with its words.</summary>
internal sealed class SearchedText
{
    public SearchedText(string text)
    {
        Form = PlaceText.FormOf(text);
        Words = [.. Form.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => new SearchedWord(word))];
    }

    public string Form { get; }

    public IReadOnlyList<SearchedWord> Words { get; }
}

/// <summary>A word. When it begins with ال, it counts with it and without it.</summary>
internal sealed class SearchedWord
{
    private const string Article = "ال";

    /// <summary>A shorter word is nothing that one could still know with a wrong letter.</summary>
    private const int FewestLettersForAMistake = 4;

    private readonly string[] _forms;

    public SearchedWord(string word) => _forms =
        word.Length > Article.Length && word.StartsWith(Article, StringComparison.Ordinal) ? [word, word[Article.Length..]] : [word];

    public bool IsSame(SearchedWord other) => Any(other, (own, others) => own == others);

    /// <summary>Whether this word is the other one or its beginning.</summary>
    public bool Begins(SearchedWord other) => Any(other, (own, others) => others.StartsWith(own, StringComparison.Ordinal));

    /// <summary>The same with one wrong letter in this word. A number has no letters, so it is right or wrong.</summary>
    public bool BeginsWithAMistake(SearchedWord other) => Any(
        other, (own, others) => own.Count(char.IsLetter) >= FewestLettersForAMistake && OneMistake.IsBetween(own, others));

    private bool Any(SearchedWord other, Func<string, string, bool> isMatch) =>
        Array.Exists(_forms, own => Array.Exists(other._forms, others => isMatch(own, others)));
}

/// <summary>Compares what a person typed with a name (PLAN-11 section 3.10).</summary>
internal static class PlaceMatch
{
    /// <summary>The rank, or null when the name does not match.</summary>
    public static PlaceRank? RankOf(SearchedText text, SearchedText name)
    {
        if (text.Words.Count == 0)
        {
            return null;
        }

        if (BeginsWith(name, text))
        {
            return name.Words.Count == text.Words.Count && text.Words[^1].IsSame(name.Words[^1]) ? PlaceRank.Same : PlaceRank.Begins;
        }

        return text.Words.All(word => name.Words.Any(word.Begins)) ? PlaceRank.HasWords
            : text.Words.All(word => name.Words.Any(own => word.Begins(own) || word.BeginsWithAMistake(own))) ? PlaceRank.HasSimilarWords
            : null;
    }

    /// <summary>A person who is still typing has the last word in part.</summary>
    private static bool BeginsWith(SearchedText name, SearchedText text)
    {
        var last = text.Words.Count - 1;
        return name.Words.Count > last
            && text.Words.Take(last).Zip(name.Words).All(pair => pair.First.IsSame(pair.Second))
            && text.Words[last].Begins(name.Words[last]);
    }
}

/// <summary>One wrong letter: another one, one too many, one too few, or two neighbours in the wrong order.</summary>
internal static class OneMistake
{
    /// <summary>Whether a typed word with one mistake is a word or its beginning.</summary>
    public static bool IsBetween(string typed, string word)
    {
        var first = 0;
        while (first < typed.Length && first < word.Length && typed[first] == word[first])
        {
            first++;
        }

        // Up to here both are the same. The rest must go on after one mistake at this letter.
        var rest = typed.AsSpan(first);
        var right = word.AsSpan(first);
        return rest.Length == 0
            || (right.Length > 0 && right[1..].StartsWith(rest[1..]))
            || right.StartsWith(rest[1..])
            || (right.Length > 0 && right[1..].StartsWith(rest))
            || (rest.Length > 1 && right.Length > 1 && rest[0] == right[1] && rest[1] == right[0] && right[2..].StartsWith(rest[2..]));
    }
}
