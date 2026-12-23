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
    Well
}

/// <summary>
/// Something of the valley that the hero can use. Its name is also its key in the saved tale.
/// </summary>
public sealed record Landmark(LandmarkKind Kind, string Name, Vector2 Position, float Reach = 3.1f);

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

    public static IReadOnlyList<Landmark> List { get; } =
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
        new(LandmarkKind.Gate, "Gate", Valley.Gate + new Vector2(0, 2.4f), 3.2f),
        new(LandmarkKind.Grave, LisGrave, new Vector2(-7.5f, -94.4f)),
        new(LandmarkKind.Well, "Well", Valley.Well, 4)
    ];

    public static IEnumerable<Vector2> All => List.Select(mark => mark.Position);

    public static Landmark Get(string name)
    {
        return List.First(mark => mark.Name == name);
    }
}
