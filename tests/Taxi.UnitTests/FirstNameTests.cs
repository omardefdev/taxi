using System.Globalization;
using Taxi.Modules.Identity.Domain;

namespace Taxi.UnitTests;

/// <summary>AC-20-k: the part of a name that the other party of a trip sees (PLAN-20 section 3.6). Every name is invented.</summary>
public class FirstNameTests
{
    [Theory]
    // One word, and the first of several
    [InlineData("ليلى", "ليلى")]
    [InlineData("أحمد الخطيب", "أحمد")]
    [InlineData("محمد علي حسن", "محمد")]
    [InlineData("أمل حداد", "أمل")]
    [InlineData("ست الحسن", "ست")]
    [InlineData("سيف الإسلام أحمد", "سيف")]
    [InlineData("Ahmad Khatib", "Ahmad")]
    [InlineData("Li", "Li")]
    [InlineData("Nour al-Din Zengi", "Nour")]
    // The second word after half a name
    [InlineData("عبد الرحمن حداد", "عبد الرحمن")]
    [InlineData("أبو بكر السيد", "أبو بكر")]
    [InlineData("ابو بكر السيد", "ابو بكر")]
    [InlineData("أم كلثوم سعيد", "أم كلثوم")]
    [InlineData("ام كلثوم سعيد", "ام كلثوم")]
    [InlineData("Abdul Rahman Haddad", "Abdul Rahman")]
    [InlineData("ABDUL KARIM SAID", "ABDUL KARIM")]
    [InlineData("abd Allah Hasan", "abd Allah")]
    [InlineData("Abdel Nasser Said", "Abdel Nasser")]
    [InlineData("Abu Bakr Said", "Abu Bakr")]
    // Half a name alone
    [InlineData("عبد", "عبد")]
    [InlineData("أبو", "أبو")]
    [InlineData("Abdul", "Abdul")]
    // The second word that ends a name
    [InlineData("نور الدين زنكي", "نور الدين")]
    [InlineData("صلاح الدّين حداد", "صلاح الدّين")]
    [InlineData("سعد الله ونوس", "سعد الله")]
    [InlineData("عبيد الله حسن", "عبيد الله")]
    [InlineData("عطا اللّٰه خوري", "عطا اللّٰه")]
    // Written as one word
    [InlineData("عبدالرحمن حداد", "عبدالرحمن")]
    [InlineData("نورالدين زنكي", "نورالدين")]
    [InlineData("أبوبكر سعيد", "أبوبكر")]
    [InlineData("Abdulrahman Haddad", "Abdulrahman")]
    // Marks of the vowels, a long line, joined forms, and other forms of the letter Alif
    [InlineData("عَبْدُ الرَّحْمٰنِ حداد", "عَبْدُ الرَّحْمٰنِ")]
    [InlineData("عُمَر الفاروق سعيد", "عُمَر")]
    [InlineData("عبـد الله علي", "عبـد الله")]
    [InlineData("سعد ٱلله علي", "سعد ٱلله")]
    [InlineData("\uFECB\uFE92\uFEAA \uFE8D\uFEDF\uFEE0\uFEEA حسن", "\uFECB\uFE92\uFEAA \uFE8D\uFEDF\uFEE0\uFEEA")]
    // Signs
    [InlineData("ماري-روز خوري", "ماري-روز")]
    [InlineData("Anne-Marie O'Neil Jr.", "Anne-Marie")]
    [InlineData("O'Neil Smith", "O'Neil")]
    [InlineData("Abd-Allah Hasan", "Abd-Allah")]
    [InlineData("عبد. الكريم حداد", "عبد. الكريم")]
    public void The_first_name_is_the_first_word_or_the_two_that_belong_together(string name, string expected)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            // The Turkish one writes another small letter for a large I.
            foreach (var culture in (string[])["ar-SA", "en-US", "tr-TR"])
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Assert.Equal((culture, expected), (culture, FirstName.Of(name)));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
