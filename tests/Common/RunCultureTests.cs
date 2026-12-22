using System.Globalization;

namespace Taxi.Tests.Common;

/// <summary>
/// The pipeline runs every test project once per culture and names the culture in a variable.
/// These tests fail when the run silently used another culture, or a culture without its data.
/// </summary>
public class RunCultureTests
{
    private const string Variable = "TAXI_TEST_CULTURE";

    [Fact]
    public void The_run_uses_the_culture_that_the_pipeline_asked_for()
    {
        var expected = Environment.GetEnvironmentVariable(Variable);
        Assert.SkipWhen(string.IsNullOrEmpty(expected), Variable + " is not set: a run outside the pipeline.");

        Assert.Equal(expected, CultureInfo.CurrentCulture.Name);
    }

    [Fact]
    public void The_culture_ar_SA_has_its_own_calendar()
    {
        var culture = CultureInfo.GetCultureInfo("ar-SA");

        Assert.IsType<UmAlQuraCalendar>(culture.Calendar);
    }
}
