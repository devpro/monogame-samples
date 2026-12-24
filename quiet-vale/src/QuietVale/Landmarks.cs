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
    Brazier,
    Bell,
    Crystal,
    Voice,
    Wheel,
    Mirror,
    First
}

/// <summary>
/// Something of a land that the hero can use. Its name is also its key in the saved tale.
/// </summary>
public sealed record Landmark(LandmarkKind Kind, string Name, Vector2 Position, float Reach = 3.1f)
{
    public bool IsLamp => Kind is LandmarkKind.Lamp or LandmarkKind.Brazier;

    /// <summary>
    /// Gets the note of a crystal, which is the last sign of its name.
    /// </summary>
    public int Note => Name[^1] - '0';

    /// <summary>
    /// Gets the name to show, without the place that makes it different from the other names.
    /// </summary>
    public string Title => Name.Split(" at the ")[0];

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
    public const string Tolla = "Tolla";
    public const string Odo = "Odo";
    public const string Sefa = "Sefa";
    public const string WorkingsChest = "Workings chest";
    public const string WaterChest = "Water chest";
    public const string ShaftChest = "Shaft chest";
    public const string ChimeStone = "Chime";
    public const string WorkingsBell = "Bell of the workings";
    public const string WaterBell = "Bell of the water";
    public const string ShaftBell = "Bell of the shaft";
    public const string Heart = "The heart";
    public const string Morwen = "Morwen";
    public const string Gorse = "Gorse";
    public const string Ysolt = "Ysolt";
    public const string Perrin = "Perrin";
    public const string Marrec = "Marrec";
    public const string MarketChest = "Market chest";
    public const string WreckChest = "Wreck chest";
    public const string RopeChest = "Rope chest";
    public const string TideStone = "Tide";
    public const string Amma = "Amma";
    public const string Bastian = "Bastian";
    public const string Ilo = "Ilo";
    public const string Solenne = "Solenne";
    public const string BeachMarrec = "Marrec at the beach";
    public const string LensChest = "Lens chest";
    public const string BlanketChest = "Blanket chest";
    public const string PoolChest = "Pool chest";
    public const string FirstStone = "The first stone of all";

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

    public static IReadOnlyList<Landmark> OfGalleries { get; } =
    [
        new(LandmarkKind.Person, Tolla, new Vector2(4.4f, 48.6f)),
        new(LandmarkKind.Person, Odo, new Vector2(-8, 50.5f)),
        new(LandmarkKind.Person, Sefa, new Vector2(6.8f, 41.8f)),
        new(LandmarkKind.Shrine, "Shrine of the camp", new Vector2(-7.6f, 56.4f)),
        new(LandmarkKind.Shrine, "Shrine of the heart", new Vector2(9, -67)),
        new(LandmarkKind.Bell, WorkingsBell, new Vector2(-46, 18), 2.6f),
        new(LandmarkKind.Bell, WaterBell, new Vector2(26, -16), 2.6f),
        new(LandmarkKind.Bell, ShaftBell, new Vector2(-38, -42), 2.6f),
        new(LandmarkKind.Bell, Heart, Galleries.Depth + new Vector2(0, -12), 2.9f),
        .. PlaceCrystals(WorkingsBell, new Vector2(-46, 18)),
        .. PlaceCrystals(WaterBell, new Vector2(26, -16)),
        .. PlaceCrystals(ShaftBell, new Vector2(-38, -42)),
        new(LandmarkKind.Crystal, $"{Heart} 3", Galleries.Depth + new Vector2(-7.6f, -10), 2.4f),
        new(LandmarkKind.Crystal, $"{Heart} 2", Galleries.Depth + new Vector2(-3.1f, -6.4f), 2.4f),
        new(LandmarkKind.Crystal, $"{Heart} 1", Galleries.Depth + new Vector2(3.1f, -6.4f), 2.4f),
        new(LandmarkKind.Crystal, $"{Heart} 0", Galleries.Depth + new Vector2(7.6f, -10), 2.4f),
        new(LandmarkKind.Stone, ChimeStone, new Vector2(-46.5f, -48)),
        new(LandmarkKind.Chest, WorkingsChest, new Vector2(-57, 21.5f)),
        new(LandmarkKind.Chest, WaterChest, new Vector2(67, -14)),
        new(LandmarkKind.Chest, ShaftChest, new Vector2(-31, -51.5f)),
        new(LandmarkKind.Gate, "Door", new Vector2(4, Land.RidgeY + 2.4f), 3.2f)
    ];

    public static IReadOnlyList<Landmark> OfHarbour { get; } =
    [
        new(LandmarkKind.Person, Morwen, new Vector2(4.4f, 49)),
        new(LandmarkKind.Person, Gorse, new Vector2(-9.6f, 49.5f)),
        new(LandmarkKind.Person, Ysolt, new Vector2(11, 57)),
        new(LandmarkKind.Person, Perrin, new Vector2(-12, 58)),
        new(LandmarkKind.Person, Marrec, Harbour.Mole + new Vector2(-6, -5.6f)),
        new(LandmarkKind.Shrine, "Shrine of the quay", new Vector2(-6.4f, 53.4f)),
        new(LandmarkKind.Shrine, "Shrine of the sea gate", new Vector2(-5.4f, -66)),
        new(LandmarkKind.Voice, "Voice of the market", new Vector2(-48, 14.5f)),
        new(LandmarkKind.Voice, "Voice of the beach", new Vector2(50, 9.5f)),
        new(LandmarkKind.Voice, "Voice of the rope walk", new Vector2(-39, -44)),
        new(LandmarkKind.Stone, TideStone, new Vector2(53, 1)),
        new(LandmarkKind.Chest, MarketChest, new Vector2(-41, 24)),
        new(LandmarkKind.Chest, WreckChest, new Vector2(44, 14)),
        new(LandmarkKind.Chest, RopeChest, new Vector2(-34, -51)),
        new(LandmarkKind.Gate, "Sea gate", new Vector2(0, Land.RidgeY + 2.4f), 3.2f),
        new(LandmarkKind.Wheel, "Wheel", Harbour.Mole + new Vector2(5.4f, -8), 3.3f)
    ];

    public static IReadOnlyList<Landmark> OfIsland { get; } =
    [
        new(LandmarkKind.Person, Amma, new Vector2(4.4f, 48.8f)),
        new(LandmarkKind.Person, Bastian, new Vector2(-9, 50)),
        new(LandmarkKind.Person, Ilo, new Vector2(10, 58.6f)),
        new(LandmarkKind.Person, BeachMarrec, new Vector2(-6, 66)),
        new(LandmarkKind.Person, Solenne, Island.FirstStone + new Vector2(5.4f, 3.6f)),
        new(LandmarkKind.Shrine, "Shrine of the beach", new Vector2(-6.6f, 54.6f)),
        new(LandmarkKind.Shrine, "Shrine of the stair", new Vector2(4.2f, -67.6f)),
        .. Dials.All.SelectMany(dial => dial.Mirrors.Select((place, index) => new Landmark(LandmarkKind.Mirror, dial.GetMirror(index), place, 2.7f))),
        new(LandmarkKind.Chest, LensChest, new Vector2(35, -45)),
        new(LandmarkKind.Chest, BlanketChest, new Vector2(-57.5f, 19)),
        new(LandmarkKind.Chest, PoolChest, new Vector2(60.5f, 14)),
        new(LandmarkKind.Gate, "Stair", new Vector2(0, Land.RidgeY + 2.4f), 3.2f),
        new(LandmarkKind.First, FirstStone, Island.FirstStone, 3.6f)
    ];

    /// <summary>
    /// Gets the people of the last evening. They come from all the lands.
    /// </summary>
    public static IReadOnlyList<Landmark> OfFeast { get; } =
    [
        new(LandmarkKind.Person, Maud, new Vector2(2.6f, 49.5f)),
        new(LandmarkKind.Person, Brann, new Vector2(10, 46.5f)),
        new(LandmarkKind.Person, Pim, new Vector2(-3.6f, 57)),
        new(LandmarkKind.Person, Osk, new Vector2(-10.2f, 57.4f)),
        new(LandmarkKind.Person, "Hild at the feast", new Vector2(-4.6f, 49.6f)),
        new(LandmarkKind.Person, "Wend at the feast", new Vector2(-4.4f, 53)),
        new(LandmarkKind.Person, "Tolla at the feast", new Vector2(-4, 40.6f)),
        new(LandmarkKind.Person, "Odo at the feast", new Vector2(0.4f, 40.6f)),
        new(LandmarkKind.Person, "Morwen at the feast", new Vector2(0.9f, 46.4f)),
        new(LandmarkKind.Person, "Marrec at the feast", new Vector2(4.6f, 42.6f)),
        new(LandmarkKind.Person, "Perrin at the feast", new Vector2(3.4f, 57)),
        new(LandmarkKind.Person, "Ilo at the feast", new Vector2(3.4f, 60.4f)),
        new(LandmarkKind.Person, "Solenne at the feast", new Vector2(6.2f, 63.8f)),
        new(LandmarkKind.Shrine, "Shrine of the village", new Vector2(6.8f, 51.6f))
    ];

    private static IEnumerable<Landmark> PlaceCrystals(string bell, Vector2 place)
    {
        const float side = 3.9f;
        Vector2[] corners = [new(-side, side), new(-side, -side), new(side, -side), new(side, side)];
        return corners.Select((corner, note) => new Landmark(LandmarkKind.Crystal, $"{bell} {note}", place + corner, 2.4f));
    }

    public static Landmark Get(string name)
    {
        return OfValley.Concat(OfWhiteRoad).Concat(OfGalleries).Concat(OfHarbour).Concat(OfIsland).Concat(OfFeast).First(mark => mark.Name == name);
    }
}
