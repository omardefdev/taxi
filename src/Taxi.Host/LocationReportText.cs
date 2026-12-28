using System.Globalization;
using Taxi.Shared.Tracking;

namespace Taxi.Host;

/// <summary>The lines that <c>location-report</c> prints. A tool reads them too, so a number has one form in every culture.</summary>
internal static class LocationReportText
{
    /// <summary>More gaps than these only count.</summary>
    private const int MostGaps = 20;

    public static IEnumerable<string> Of(LocationReport report, DateTimeOffset from, DateTimeOffset to)
    {
        yield return Line($"Measured from {Time(from)} to {Time(to)}");
        yield return Line($"points    {report.Points}");
        yield return Line($"expected  {report.Expected}, one in {Seconds(report.Interval)}");
        yield return Line($"share     {Share(report)}");
        yield return Line($"mock      {report.Mocks}");
        yield return "verdicts  " + string.Join(", ", report.Verdicts.Select(verdict => Line($"{verdict.Name} {verdict.Points}")));
        yield return report.Delay is { } delay
            ? Line($"delay     {Seconds(delay.Shortest)} at least, {Seconds(delay.Middle)} for half, {Seconds(delay.Most)} for 95 percent, {Seconds(delay.Longest)} at most")
            : "delay     none, because no point arrived";
        yield return Line($"gaps      {report.Gaps.Count}, longer than {Seconds(report.Interval * 1.5)}");
        foreach (var gap in report.Gaps.Take(MostGaps))
        {
            yield return Line($"  from {Time(gap.From)} for {Seconds(gap.Length)}");
        }

        if (report.Gaps.Count > MostGaps)
        {
            yield return Line($"  and {report.Gaps.Count - MostGaps} more");
        }
    }

    private static string Share(LocationReport report) =>
        report.Expected == 0 ? "none, because the span is shorter than the interval" : Line($"{100.0 * report.Points / report.Expected:0.0} percent");

    private static string Seconds(TimeSpan time) => Line($"{time.TotalSeconds:0.0} s");

    private static string Time(DateTimeOffset time) => Line($"{time.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss'Z'}");

    private static string Line(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
