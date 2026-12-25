using System.Collections.Frozen;
using Taxi.Shared.Errors;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The colours of a vehicle. The list is fixed, because riders look for the vehicle by its colour in their
/// own language, and nobody translates a free text for them.
/// </summary>
public enum VehicleColour
{
    White,
    Black,
    Silver,
    Grey,
    Yellow,
    Red,
    Blue,
    Green,
    Brown,
    Beige,
    Orange,
    Gold,
}

/// <summary>The names of the colours.</summary>
public static class VehicleColours
{
    private static readonly FrozenDictionary<VehicleColour, LocalizedText> Names = new Dictionary<VehicleColour, LocalizedText>
    {
        [VehicleColour.White] = new("أبيض", "White"),
        [VehicleColour.Black] = new("أسود", "Black"),
        [VehicleColour.Silver] = new("فضي", "Silver"),
        [VehicleColour.Grey] = new("رمادي", "Grey"),
        [VehicleColour.Yellow] = new("أصفر", "Yellow"),
        [VehicleColour.Red] = new("أحمر", "Red"),
        [VehicleColour.Blue] = new("أزرق", "Blue"),
        [VehicleColour.Green] = new("أخضر", "Green"),
        [VehicleColour.Brown] = new("بني", "Brown"),
        [VehicleColour.Beige] = new("بيج", "Beige"),
        [VehicleColour.Orange] = new("برتقالي", "Orange"),
        [VehicleColour.Gold] = new("ذهبي", "Gold"),
    }.ToFrozenDictionary();

    public static LocalizedText NameOf(VehicleColour colour) => Names[colour];
}
