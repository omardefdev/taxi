using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.UnitTests;

/// <summary>The colours, the modes and the pages of a list (PLAN-14 sections 3.2 and 3.9).</summary>
public class CatalogWordTests
{
    [Fact]
    public void Every_colour_has_its_own_name_in_both_languages()
    {
        var colours = Enum.GetValues<VehicleColour>();

        Assert.Equal(12, colours.Length);
        Assert.All((Language[])[Language.Arabic, Language.English], language => Assert.Equal(
            colours.Length, colours.Select(colour => VehicleColours.NameOf(colour).In(language)).Distinct(StringComparer.Ordinal).Count()));
        Assert.All(colours, colour => Assert.Equal(colour.ToString(), VehicleColours.NameOf(colour).In(Language.English)));
    }

    [Fact]
    public void The_modes_are_the_three_of_the_glossary()
    {
        Assert.Equal(["Broadcast", "Sequential", "Manual"], Enum.GetNames<DispatchMode>());
    }

    [Fact]
    public void A_name_without_an_english_form_shows_the_arabic_one()
    {
        Assert.Equal(["حلب", "Aleppo"], [new RecordNames("حلب", "Aleppo").In(Language.Arabic), new RecordNames("حلب", "Aleppo").In(Language.English)]);
        Assert.Equal("حلب", new RecordNames("حلب", null).In(Language.English));
    }

    [Theory]
    // The wanted page, and the page, the pages and the rows that come.
    [InlineData(1, 1, 3, "1,2,3")]
    [InlineData(2, 2, 3, "4,5,6")]
    [InlineData(3, 3, 3, "7")]
    [InlineData(4, 3, 3, "7")]
    [InlineData(int.MaxValue, 3, 3, "7")]
    [InlineData(0, 1, 3, "1,2,3")]
    [InlineData(-7, 1, 3, "1,2,3")]
    public async Task A_page_that_is_not_there_shows_the_nearest_one(int wanted, int shown, int pages, string rows)
    {
        int[] all = [1, 2, 3, 4, 5, 6, 7];
        PageRequest request = new(wanted, 3);

        var inMemory = ListPages.Of(all, _ => true, request);
        var stored = await ListPages.ReadAsync<int>(
            request, () => Task.FromResult(all.Length), () => throw new InvalidOperationException("One matches, so one exists."),
            (skipped, taken) => Task.FromResult<IReadOnlyList<int>>([.. all.Skip(skipped).Take(taken)]));

        Assert.All([inMemory, stored], page =>
        {
            Assert.Equal((shown, pages, 7, true), (page.Number, page.Pages, page.Matching, page.HasRecords));
            Assert.Equal(rows, string.Join(',', page.Rows));
        });
    }

    [Fact]
    public async Task An_empty_page_says_whether_a_record_exists_at_all()
    {
        var nothingMatches = ListPages.Of([1, 2], number => number > 2, new PageRequest(5, 10));
        var nothingExists = ListPages.Of(Array.Empty<int>(), _ => true, new PageRequest(1, 10));
        var stored = await ListPages.ReadAsync<int>(
            new(5, 10), () => Task.FromResult(0), () => Task.FromResult(false), (_, _) => throw new InvalidOperationException("Nothing to read."));

        Assert.Equal((1, 1, 0, true), (nothingMatches.Number, nothingMatches.Pages, nothingMatches.Matching, nothingMatches.HasRecords));
        Assert.Equal((1, 1, 0, false), (nothingExists.Number, nothingExists.Pages, nothingExists.Matching, nothingExists.HasRecords));
        Assert.Equal((1, 1, 0, false), (stored.Number, stored.Pages, stored.Matching, stored.HasRecords));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(1, 0));
    }
}
