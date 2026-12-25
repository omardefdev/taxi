namespace Taxi.Shared.Primitives;

/// <summary>Which page of a list somebody wants to see.</summary>
public sealed record PageRequest
{
    /// <param name="number">The first page is 1. A smaller number means the first one.</param>
    /// <param name="size">So many rows at most.</param>
    public PageRequest(int number, int size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        (Number, Size) = (Math.Max(1, number), size);
    }

    public int Number { get; }

    public int Size { get; }
}

/// <summary>One page of a list of records, for a page of the panel (PLAN-14 section 3.9).</summary>
/// <typeparam name="T">What a row shows.</typeparam>
/// <param name="Rows">What the page shows.</param>
/// <param name="Matching">So many records match the filter, on all pages together.</param>
/// <param name="Number">The page that is shown. A number above the last page shows the last one.</param>
/// <param name="Pages">1 for a list without a row.</param>
/// <param name="HasRecords">False when not one record exists, whatever the filter says.</param>
public sealed record ListPage<T>(IReadOnlyList<T> Rows, int Matching, int Number, int Pages, bool HasRecords)
{
    /// <summary>The same page with other rows, made one by one from these.</summary>
    public ListPage<TOther> Select<TOther>(Func<T, TOther> make) => new([.. Rows.Select(make)], Matching, Number, Pages, HasRecords);
}

/// <summary>Reads a page of a list.</summary>
public static class ListPages
{
    /// <summary>From a place that can count and can give a part of its rows.</summary>
    /// <param name="request">The wanted page.</param>
    /// <param name="count">Counts the records that match.</param>
    /// <param name="hasRecords">Asked when none matches: whether one exists at all.</param>
    /// <param name="read">Reads rows: leaves out the first number and takes at most the second one.</param>
    public static async Task<ListPage<T>> ReadAsync<T>(
        PageRequest request, Func<Task<int>> count, Func<Task<bool>> hasRecords, Func<int, int, Task<IReadOnlyList<T>>> read)
    {
        var matching = await count();
        if (matching == 0)
        {
            return new([], 0, 1, 1, await hasRecords());
        }

        var (number, pages) = PlaceOf(request, matching);
        return new(await read((number - 1) * request.Size, request.Size), matching, number, pages, HasRecords: true);
    }

    /// <summary>From a list that is in memory.</summary>
    public static ListPage<T> Of<T>(IReadOnlyCollection<T> all, Func<T, bool> matches, PageRequest request)
    {
        var matching = all.Where(matches).ToList();
        var (number, pages) = PlaceOf(request, matching.Count);
        return new([.. matching.Skip((number - 1) * request.Size).Take(request.Size)], matching.Count, number, pages, all.Count > 0);
    }

    private static (int Number, int Pages) PlaceOf(PageRequest request, int matching)
    {
        var pages = Math.Max(1, (matching + request.Size - 1) / request.Size);
        return (Math.Min(request.Number, pages), pages);
    }
}
