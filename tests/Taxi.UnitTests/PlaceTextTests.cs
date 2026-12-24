using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Maps;

namespace Taxi.UnitTests;

/// <summary>AC-11-o: the form in which names are compared, and the ranks. PLAN-11 section 3.10.</summary>
public class PlaceTextTests
{
    [Theory]
    // 1. The compatibility form: letters as an old program draws them, a joined lam and alef, wide Latin letters.
    [InlineData("\uFEE3\uFEB8\uFED4\uFEF0", "مشفي")]
    [InlineData("\uFEFB\uFEB0", "لاز")]
    [InlineData("\uFF28\uFF4F\uFF4D\uFF53", "homs")]
    // 2. Latin letters in lower case.
    [InlineData("HOMS Gate", "homs gate")]
    // 3. The marks of the vowels and the tatweel.
    [InlineData("مَدْرَسَــــةٌ", "مدرسه")]
    [InlineData("الرَّحْمٰن", "الرحمن")]
    // 4. The letters with several forms, and the keyboards of others.
    [InlineData("أحمد إلى آخر ٱسم", "احمد الي اخر اسم")]
    [InlineData("مستشفى", "مستشفي")]
    [InlineData("ساحة", "ساحه")]
    [InlineData("\u06A9راج \u06CCاسمین", "كراج ياسمين")]
    // 5. Arabic-Indic digits, and the ones of a Persian keyboard.
    [InlineData("شارع ٢٩ أيار", "شارع 29 ايار")]
    [InlineData("۱۲۳", "123")]
    // 6. Everything else is one space, and none stands at an end.
    [InlineData("  دوار (المزة) - ٨٦،  دمشق!  ", "دوار المزه 86 دمشق")]
    [InlineData("St. George's\tchurch\u200F", "st george s church")]
    [InlineData("😀 ... ", "")]
    [InlineData("", "")]
    public void One_form_of_a_text_serves_every_comparison(string text, string form)
    {
        Assert.Equal(form, PlaceText.FormOf(text));
        Assert.Equal(form, PlaceText.FormOf(form));
    }

    /// <summary>No theory, because an attribute cannot hold half of a pair.</summary>
    [Fact]
    public void Signs_that_are_no_characters_break_nothing()
    {
        string[] texts = ["\uD83D مزة", "مزة \uDE00", "\0\uFFFF مزة"];

        Assert.All(texts, text =>
        {
            Assert.Equal("مزه", PlaceText.FormOf(text));
            Assert.Contains("مزه", PlaceText.ForMap(text), StringComparison.Ordinal);
            Assert.False(PlaceName.IsPlainText(text));
        });
    }

    [Theory]
    [InlineData("مَدْرَسَـة إبلا، ٢", "مدرسه ابلا، ٢")]
    [InlineData("\u06A9راج \u06CCاسمین Gate-3", "كراج ياسمين Gate-3")]
    public void The_search_service_gets_one_spelling_and_the_rest_of_the_text(string text, string asked)
    {
        Assert.Equal(asked, PlaceText.ForMap(text));
    }

    [Theory]
    [InlineData("ا ب", 2)]
    [InlineData("a1", 2)]
    [InlineData("", 0)]
    public void Only_letters_and_digits_count(string form, int count)
    {
        Assert.Equal(count, PlaceText.LettersIn(form));
    }

    [Theory]
    // The name equals the text, also in another spelling.
    [InlineData("مستشفى المواساة", "مستشفي المواساه", 1)]
    [InlineData("Umayyad Square", "umayyad square", 1)]
    [InlineData("المزة", "مزة", 1)]
    [InlineData("مزة", "المزة", 1)]
    [InlineData("سوق الحميدية", "السوق حميدية", 1)]
    // The name begins with the text, also in the middle of its last word.
    [InlineData("مستشفى المواساة", "مستشفى", 2)]
    [InlineData("مستشفى المواساة", "مستشفى الم", 2)]
    [InlineData("مستشفى المواساة", "مستشفى موا", 2)]
    [InlineData("مستشفى المواساة", "مستشفى ال", 2)]
    [InlineData("Umayyad Square", "Umayyad Sq", 2)]
    // Every word of the text is a word of the name or its beginning, in any order.
    [InlineData("مستشفى المواساة", "مواساة", 3)]
    [InlineData("مستشفى المواساة الجامعي", "الجامعي المواساة", 3)]
    [InlineData("Umayyad Square", "square umay", 3)]
    [InlineData("مدرسة 12", "12", 3)]
    // The four kinds of one wrong letter: another, one too many, one too few, two in the wrong order.
    [InlineData("مستشفى المواساة", "مشتشفى المواساة", 4)]
    [InlineData("مستشفى المواساة", "مستتشفى", 4)]
    [InlineData("مستشفى المواساة", "مستفى", 4)]
    [InlineData("مستشفى المواساة", "مستفشى", 4)]
    [InlineData("Umayyad Square", "umajyad", 4)]
    [InlineData("Umayyad Square", "umayyyad", 4)]
    [InlineData("Umayyad Square", "umayad sqare", 4)]
    [InlineData("Umayyad Square", "umyayad", 4)]
    // The same for a word with ال, and for a beginning.
    [InlineData("كراج العباسيين", "العباصيين", 4)]
    [InlineData("كراج العباسيين", "عباصيين", 4)]
    [InlineData("كراج عباسيين", "العباصيين", 4)]
    [InlineData("كراج العباسيين", "العبص", 4)]
    [InlineData("المزة", "المرة", 4)]
    // No match: another word, two wrong letters, a short word or a number with a mistake, a word that is missing.
    [InlineData("مستشفى المواساة", "المجتهد", 0)]
    [InlineData("مستشفى المواساة", "مشتشقى", 0)]
    [InlineData("Umayyad Square", "umajjad", 0)]
    [InlineData("مزة", "مرة", 0)]
    [InlineData("Bab", "bub", 0)]
    [InlineData("مدرسة 1234", "1235", 0)]
    [InlineData("مستشفى المواساة", "مستشفى حلب", 0)]
    [InlineData("مزة", "", 0)]
    public void A_name_matches_a_text_by_its_best_rank(string name, string text, int rank)
    {
        Assert.Equal(rank == 0 ? null : (PlaceRank)rank, PlaceMatch.RankOf(new(text), new(name)));
    }

    [Theory]
    [InlineData("  ساحة\t الأمويين \r\n", "ساحة الأمويين")]
    [InlineData("شارع بردى\u202C\u200E", "شارع بردى")]
    [InlineData(null, "")]
    public void A_name_has_no_invisible_marks_and_no_spaces_around_it(string? text, string name)
    {
        Assert.Equal(name, PlaceName.Clean(text));
    }

    [Theory]
    [InlineData("ساحة (٨ آذار) – Umayyad's 😀", true)]
    [InlineData("ساحة\0", false)]
    [InlineData("ساحة\u0007", false)]
    [InlineData("ساحة\uE000", false)]
    [InlineData("ساحة\uFFFD", false)]
    public void A_name_is_a_line_that_a_person_can_read(string name, bool isPlain)
    {
        Assert.Equal(isPlain, PlaceName.IsPlainText(name));
    }
}
