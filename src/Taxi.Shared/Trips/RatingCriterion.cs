using System.Collections.Frozen;
using Taxi.Shared.Errors;

namespace Taxi.Shared.Trips;

/// <summary>What a rider can mark as good or not good (F-11 BR-3).</summary>
public enum RatingCriterion
{
    SafeDriving,
    GoodTreatment,
    CleanVehicle,
    Punctuality,
}

/// <summary>The words of the criteria for a page of staff. The apps have their own texts.</summary>
public static class RatingCriteria
{
    private static readonly FrozenDictionary<RatingCriterion, LocalizedText> Names = new Dictionary<RatingCriterion, LocalizedText>
    {
        [RatingCriterion.SafeDriving] = new("القيادة الآمنة", "Safe driving"),
        [RatingCriterion.GoodTreatment] = new("حسن التعامل", "Good treatment"),
        [RatingCriterion.CleanVehicle] = new("نظافة المركبة", "Clean vehicle"),
        [RatingCriterion.Punctuality] = new("الالتزام بالموعد", "Punctuality"),
    }.ToFrozenDictionary();

    public static LocalizedText NameOf(RatingCriterion criterion) => Names[criterion];
}
