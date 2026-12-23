using Microsoft.Xna.Framework;

namespace QuietVale;

public enum LandmarkKind
{
    Person,
    Shrine,
    Stone,
    Chest,
    Echo,
    Gate,
    Grave,
    Well,
    Lamp,
    Brazier
}

/// <summary>
/// Something of a land that the hero can use. Its name is also its key in the saved tale.
/// </summary>
public sealed record Landmark(LandmarkKind Kind, string Name, Vector2 Position, float Reach = 3.1f)
{
    public bool IsLamp => Kind is LandmarkKind.Lamp or LandmarkKind.Brazier;

    public float LampSize => Name == Landmarks.HighLamp ? 2.4f : Kind == LandmarkKind.Lamp ? 1.8f : 1.2f;
}

public static class Landmarks
{
    public const string Maud = "Maud";
    public const string Neve = "Neve";
    public const string Brann = "Brann";
    public const string Pim = "Pim";
    public const string Osk = "Osk";
    public const string TowerChest = "Tower chest";
    public const string WoodChest = "Wood chest";
    public const string PondChest = "Pond chest";
    public const string GraveChest = "Grave chest";
    public const string LisGrave = "Grave of Lis";
    public const string FrostStone = "Frost";
    public const string DawnStone = "Dawn";
    public const string Hild = "Hild";
    public const string Juna = "Juna";
    public const string Corin = "Corin";
    public const string Wend = "Wend";
    public const string Keeper = "the keeper";
    public const string LakeChest = "Lake chest";
    public const string CampChest = "Camp chest";
    public const string PineChest = "Pine chest";
    public const string GaleStone = "Gale";
    public const string HighLamp = "The high lamp";

    public static IReadOnlyList<Landmark> OfValley { get; } =
    [
        new(LandmarkKind.Person, Maud, new Vector2(2.6f, 49.5f)),
        new(LandmarkKind.Person, Neve, new Vector2(-2.8f, 49.8f)),
        new(LandmarkKind.Person, Brann, new Vector2(10, 46.5f)),
        new(LandmarkKind.Person, Pim, new Vector2(-6.8f, 57)),
        new(LandmarkKind.Person, Osk, new Vector2(-9.5f, -24)),
        new(LandmarkKind.Shrine, "Shrine of the village", new Vector2(6.8f, 51.6f)),
        new(LandmarkKind.Shrine, "Shrine of the graves", new Vector2(3.6f, -71)),
        new(LandmarkKind.Stone, FrostStone, Valley.Choir),
        new(LandmarkKind.Stone, DawnStone, new Vector2(37, 3)),
        new(LandmarkKind.Chest, TowerChest, new Vector2(-57, 13)),
        new(LandmarkKind.Chest, WoodChest, new Vector2(24, -38)),
        new(LandmarkKind.Chest, PondChest, new Vector2(66, 28)),
        new(LandmarkKind.Chest, GraveChest, new Vector2(-24, -112)),
        new(LandmarkKind.Echo, "Echo 1", new Vector2(-19, 32), 2.2f),
        new(LandmarkKind.Echo, "Echo 2", new Vector2(42, -13), 2.2f),
        new(LandmarkKind.Echo, "Echo 3", new Vector2(-66, 20), 2.2f),
        new(LandmarkKind.Echo, "Echo 4", new Vector2(-44, -52), 2.2f),
        new(LandmarkKind.Echo, "Echo 5", new Vector2(30, -96), 2.2f),
        new(LandmarkKind.Gate, "Gate", new Vector2(8, Land.RidgeY + 2.4f), 3.2f),
        new(LandmarkKind.Grave, LisGrave, new Vector2(-7.5f, -94.4f)),
        new(LandmarkKind.Well, "Well", Valley.Well, 4)
    ];

    public static IReadOnlyList<Landmark> OfWhiteRoad { get; } =
    [
        new(LandmarkKind.Person, Hild, new Vector2(4.2f, 48.8f)),
        new(LandmarkKind.Person, Wend, new Vector2(7.4f, 51.2f)),
        new(LandmarkKind.Person, Juna, new Vector2(-8.6f, 47.4f)),
        new(LandmarkKind.Person, Corin, new Vector2(33, 10)),
        new(LandmarkKind.Person, Keeper, WhiteRoad.Summit + new Vector2(4.6f, -12)),
        new(LandmarkKind.Shrine, "Shrine of the inn", new Vector2(-6.2f, 53)),
        new(LandmarkKind.Shrine, "Shrine of the pass", new Vector2(-12.8f, -70)),
        new(LandmarkKind.Lamp, "Lamp of the bend", new Vector2(-2.6f, 19)),
        new(LandmarkKind.Lamp, "Lamp of the lake", new Vector2(56, 6)),
        new(LandmarkKind.Lamp, "Lamp of the camp", new Vector2(-54, -8)),
        new(LandmarkKind.Lamp, "Lamp of the hollow", WhiteRoad.Hollow),
        new(LandmarkKind.Lamp, HighLamp, WhiteRoad.Summit + new Vector2(0, -14.5f)),
        new(LandmarkKind.Stone, GaleStone, WhiteRoad.Hollow + new Vector2(-4.4f, -3.4f)),
        new(LandmarkKind.Chest, LakeChest, new Vector2(74, 19)),
        new(LandmarkKind.Chest, CampChest, new Vector2(-56, -14)),
        new(LandmarkKind.Chest, PineChest, new Vector2(33, -44)),
        new(LandmarkKind.Gate, "Pass", new Vector2(-8, Land.RidgeY + 2.4f), 3.2f),
        new(LandmarkKind.Brazier, "West lamp", WhiteRoad.Summit + new Vector2(-10, 1), 2.7f),
        new(LandmarkKind.Brazier, "East lamp", WhiteRoad.Summit + new Vector2(10, 1), 2.7f),
        new(LandmarkKind.Brazier, "South lamp", WhiteRoad.Summit + new Vector2(4.5f, 11), 2.7f)
    ];

    public static Landmark Get(string name)
    {
        return OfValley.Concat(OfWhiteRoad).First(mark => mark.Name == name);
    }
}
