using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// A thing that dresses a world. The size is a factor for the model, and the turn is around the vertical axis.
/// </summary>
public sealed record Prop(string Model, Vector3 Place, float Turn, float Size);

/// <summary>
/// One kind of thing to place. One with a height stops the hero, who walks through the others.
/// </summary>
public sealed record PropKind(string Model, float Size, float Radius = 0.3f, float Height = 0);

/// <summary>
/// Fills the worlds with plants, rocks, houses and machines, so that no place is empty.
/// The large ones stand beside the way and never on it, so that nobody runs into them.
/// </summary>
public static class Scenery
{
    private const float WayWidth = 3.4f;

    // is not a model: each barrel of a world is a real one, so that the player can trust that it bursts
    private const string Barrel = "barrel";

    private static readonly PropKind[] s_machines =
    [
        new(Barrel, 1, 0.6f, 0), new("console", 0.42f, 0.8f, 1.4f), new("consoleScreen", 0.42f, 0.8f, 2), new("satelliteDish", 0.36f, 1.2f, 2),
        new("pipeOpening", 0.3f, 1, 1.4f), new("pipeStraightLiner", 0.32f, 1.3f, 1.7f), new("station", 0.34f, 0.8f, 3)
    ];

    /// <summary>
    /// Dresses a world. The same world is always dressed in the same way.
    /// </summary>
    public static void Fill(Zone zone, int chapter)
    {
        var random = new Random(40 + chapter);
        switch (chapter)
        {
            case 0:
                Mark(zone, random, (new("buildingOpen", 0.62f, 3.4f, 5.5f), -27, -14), (new("buildingCorner", 0.6f, 3.3f, 5.5f), 32, -10), (new("stationLarge", 0.7f, 2.2f, 5), 27, 26), (new("satelliteDishLarge", 0.75f, 3.4f, 5), -33, 24),
                    (new("spaceCraft2", 0.42f, 3.4f, 1.8f), 14, 29), (new("metalStructure", 0.55f, 3, 5), 25, -30), (new("portal", 0.42f, 2.4f, 4), -10, -39), (new("buildingCorridorOpen", 0.6f, 3.3f, 5.5f), -36, 10));
                Scatter(zone, random, 26, new("rocks", 0.36f, 1.4f, 1), new("rocksTall", 0.4f, 1.4f, 2), new("rocksOre", 0.36f, 1.4f, 1), new("mushroom_tanTall", 9, 0.5f, 2.2f), new("mushroom_redTall", 8, 0.5f, 2), new("satelliteDish", 0.36f, 1.2f, 2));
                Scatter(zone, random, 14, new("metalFence", 0.36f, 1.5f, 0.8f), new("pipeStraightLiner", 0.32f, 1.4f, 1.6f), new(Barrel, 1, 0.6f, 0));
                Cover(zone, random, 150, 6, 2.6f, new("mushroom_tan", 2.6f), new("plant_bushDetailed", 1.7f), new("rock_smallE", 2), new("grass_leafsLarge", 2), new("flower_purpleA", 3), new("grass_large", 2), new("flower_purpleB", 3));
                Settle(zone, random, 2.6f, "stone_smallG", "stone_smallH", "stone_tallE");
                Cover(zone, random, 10, 1, 1, new("crater", 0.4f), new("craterLarge", 0.4f));
                break;
            case 1:
                Mark(zone, random, (new("spaceCraft4", 0.75f, 6, 4), -30, 50), (new("alienBones", 1.3f, 5, 3), 30, 24), (new("alienBones", 1, 4, 2.4f), -28, -62), (new("statue_head", 7, 2.4f, 6), 24, -72), (new("statue_head", 7, 2.4f, 6), -22, -74),
                    (new("statue_obelisk", 9, 1.4f, 8), 16, 46), (new("statue_obelisk", 9, 1.4f, 8), -16, 46), (new("satelliteDishLarge", 0.8f, 3.6f, 5), 64, -4), (new("tent_detailedOpen", 6, 2.8f, 3), -66, 0), (new("tent_detailedClosed", 6, 2.8f, 3), -50, 24),
                    (new("tent_smallOpen", 6, 1.8f, 3), -40, 26), (new("meteorHalf", 0.6f, 3.4f, 2.8f), 66, 40), (new("buildingOpen", 0.65f, 3.4f, 5.5f), -72, 14), (new("metalStructureCross", 0.6f, 3.2f, 6), -62, -14));
                Scatter(zone, random, 70, new("cactus_tall", 4.4f, 0.6f, 3), new("cactus_short", 4, 0.6f, 2), new("rock_tallA", 3.6f, 1.6f, 3), new("rock_tallB", 3.6f, 1.5f, 3), new("rock_largeD", 3.4f, 1.8f, 1.8f), new("rock_tallH", 4, 1.4f, 2.6f),
                    new("statue_column", 5, 0.8f, 4.6f), new("statue_columnDamaged", 5, 0.8f, 3.4f), new("rocksTallOre", 0.42f, 1.5f, 2.2f));
                Settle(zone, random, 3.4f, "rock_smallG", "rock_smallH", "rock_tallE", "rock_largeA");
                Cover(zone, random, 260, 5, 4, new("cactus_short", 1.8f), new("rock_smallA", 2.2f), new("rock_smallFlatB", 2.6f), new("rock_smallH", 1.8f), new("plant_flatShort", 2.4f), new("grass_large", 2.2f), new("plant_flatTall", 2));
                Rim(zone, random, 90, new("rock_tallC", 9), new("rock_tallG", 8), new("rock_tallJ", 9), new("cactus_tall", 5));
                break;
            case 4:
                Mark(zone, random, (new("tent_detailedOpen", 5.4f, 2.5f, 3), 14, -4), (new("canoe", 4, 1.6f, 0.7f), 15, 8), (new("tent_smallOpen", 5, 1.6f, 3), 14, -60), (new("statue_head", 5, 1.8f, 4.6f), -14, -54), (new("canoe", 4, 1.6f, 0.7f), -54, -32), (new("statue_ring", 5, 1.7f, 4), 52, -54));
                Scatter(zone, random, 44, new("tree_palmDetailedTall", 4.4f, 0.4f, 4), new("tree_palmBend", 4.4f, 0.4f, 4), new("tree_palmDetailedShort", 4, 0.4f, 3), new("rock_largeB", 3, 1.6f, 1.2f), new("stone_tallA", 2.6f, 1.2f, 2.4f), new("log_large", 2.4f, 1.2f, 0.9f), new("plant_bushDetailed", 3.4f, 0.9f, 1));
                Settle(zone, random, 3, "stone_smallG", "stone_smallH", "stone_tallE", "plant_bushLarge");
                Cover(zone, random, 260, 7, 2.8f, new("flower_redA", 2.6f), new("flower_yellowA", 2.6f), new("flower_purpleA", 2.6f), new("plant_flatTall", 2.6f), new("grass_large", 2.4f), new("plant_bushLarge", 2.4f), new("grass_leafsLarge", 2.2f), new("stone_smallA", 1.8f), new("stone_smallFlatA", 2));
                Float(zone, random, 60, new("rock_tallD", 6), new("stone_largeD", 4), new("rock_tallI", 7), new("stone_largeB", 5));
                break;
            case 5:
                Mark(zone, random, (new("statue_ring", 6, 2, 5), -16, 18), (new("tent_smallClosed", 5, 1.8f, 3), 16, 14), (new("log_stackLarge", 4.4f, 1.9f, 1.4f), 18, 4), (new("bridge_wood", 4, 2.4f, 0), -20, 6), (new("statue_head", 5, 1.8f, 4.8f), 52, -44), (new("statue_obelisk", 7, 1, 6), -36, -44));
                Scatter(zone, random, 90, new("tree_oak", 5.4f, 0.5f, 5), new("tree_default", 4.6f, 0.45f, 5), new("tree_detailed", 5.2f, 0.45f, 5), new("tree_fat", 5, 0.5f, 5), new("tree_tall_dark", 5, 0.4f, 5), new("stone_tallB", 3, 1.2f, 2.5f), new("stump_oldTall", 3, 0.6f, 2),
                    new("plant_bushDetailed", 3.6f, 1, 1.2f), new("log_large", 2.6f, 1.3f, 1), new("stone_largeF", 3, 1.6f, 1.4f));
                Cover(zone, random, 340, 7, 3, new("mushroom_redGroup", 2.6f), new("mushroom_tanGroup", 2.6f), new("grass_large", 2.6f), new("plant_bushLarge", 2.8f), new("flower_yellowB", 2.6f), new("flower_purpleC", 2.6f), new("grass_leafsLarge", 2.4f), new("stone_smallD", 2), new("plant_flatTall", 2.8f));
                Float(zone, random, 90, new("lily_large", 4), new("lily_small", 4));
                Rim(zone, random, 150, new("tree_pineTallA", 6), new("tree_pineTallC", 6), new("tree_tall_dark", 6), new("stone_tallC", 7));
                break;
            case 6:
                Mark(zone, random, (new("tent_detailedClosed", 6, 2.8f, 3), 28, 6), (new("log_stackLarge", 4.6f, 2, 1.4f), -22, -6), (new("log_stackLarge", 4.6f, 2, 1.4f), 22, -9), (new("campfire_logs", 5, 1, 0), -7, 4), (new("statue_obelisk", 8, 1.2f, 7), 14, -92), (new("statue_obelisk", 8, 1.2f, 7), -14, -92),
                    (new("tent_smallClosed", 5.4f, 1.9f, 3), 16, -168), (new("statue_head", 6, 2, 5), -26, -176), (new("spaceCraft5", 0.6f, 4.4f, 2.4f), 33, -28));
                Scatter(zone, random, 80, new("tree_pineTallB_detailed", 4.6f, 0.45f, 5), new("tree_pineDefaultA", 5, 0.45f, 5), new("tree_pineRoundC", 5, 0.45f, 5), new("tree_pineSmallA", 4.4f, 0.4f, 4), new("stone_tallA", 3.2f, 1.4f, 2.8f), new("stone_tallH", 4, 1.4f, 2.6f), new("stone_largeD", 3.4f, 1.8f, 1.8f),
                    new("stump_oldTall", 3, 0.6f, 2), new("log_stack", 4, 1.4f, 1.2f));
                Settle(zone, random, 3, "stone_smallG", "stone_smallH", "stone_tallE");
                Cover(zone, random, 220, 5, 3.4f, new("tree_pineSmallC", 1.4f), new("stone_smallB", 2.4f), new("stone_smallFlatC", 2.6f), new("stone_smallI", 2.2f), new("plant_bushSmall", 2.6f), new("stump_round", 2.2f), new("tree_pineGroundA", 1.6f));
                Rim(zone, random, 170, new("tree_pineTallA_detailed", 6), new("tree_pineTallD_detailed", 6), new("tree_pineRoundE", 6.4f), new("stone_tallG", 8));
                break;
            case 8:
                Mark(zone, random, (new("statue_ring", 6, 2, 5), -16, -10), (new("statue_head", 5, 1.8f, 4.6f), 12, -44), (new("statue_column", 6, 0.8f, 5.6f), -6, -128), (new("statue_column", 6, 0.8f, 5.6f), 6, -128), (new("tent_smallOpen", 5, 1.7f, 3), -15, 12), (new("statue_obelisk", 7, 1, 6), -14, -78));
                Scatter(zone, random, 46, new("tree_default_dark", 4.6f, 0.45f, 5), new("tree_oak_dark", 5, 0.45f, 5), new("tree_thin_dark", 5, 0.4f, 5), new("mushroom_redTall", 11, 0.6f, 3), new("mushroom_tanTall", 12, 0.6f, 3), new("stump_oldTall", 3.4f, 0.7f, 2.2f), new("stone_tallE", 4, 1.1f, 1.6f), new("log_large", 2.6f, 1.3f, 1));
                Settle(zone, random, 3, "stone_smallG", "stone_smallH", "stone_tallE", "mushroom_tanGroup");
                Cover(zone, random, 240, 7, 2.6f, new("mushroom_redGroup", 3), new("mushroom_tanGroup", 3.2f), new("plant_flatTall", 3), new("grass_leafsLarge", 2.8f), new("flower_purpleB", 3), new("flower_purpleA", 3), new("grass_large", 2.6f), new("plant_bushDetailed", 2), new("stone_smallH", 2));
                break;
            case 9:
                Mark(zone, random, (new("meteorHalf", 0.5f, 3, 2.4f), 20, 20), (new("spaceCraft2", 0.4f, 3.2f, 1.7f), -19, -2),
                    (new("satelliteDishLarge", 0.6f, 2.8f, 4), 20, -20), (new("alienBones", 0.8f, 3.2f, 2), -18, -66));
                Scatter(zone, random, 34, new("rocks", 0.36f, 1.4f, 1), new("rocksTall", 0.42f, 1.4f, 2.2f), new("rocksOre", 0.36f, 1.4f, 1),
                    new("rocksTallOre", 0.42f, 1.5f, 2.2f), new("mushroom_tanTall", 9, 0.5f, 2.2f));
                Cover(zone, random, 230, 6, 2.6f, new("mushroom_tan", 2.8f), new("mushroom_tanGroup", 2.8f), new("flower_purpleA", 2.8f), new("flower_purpleB", 2.8f),
                    new("plant_flatTall", 2.4f), new("rock_smallE", 2), new("stone_smallI", 2.2f), new("grass_large", 2));
                Settle(zone, random, 2.8f, "stone_smallG", "stone_smallH", "stone_tallE");
                Cover(zone, random, 16, 1, 1, new("crater", 0.36f), new("craterLarge", 0.34f));
                break;
            case 10:
                Mark(
                    zone, random, (new("tent_detailedOpen", 5.6f, 2.6f, 3), -10, 20), (new("tent_smallOpen", 5, 1.7f, 3), 12, 19), (new("campfire_logs", 5, 1, 0), 9, -3),
                    (new("tree_oak", 5.6f, 0.6f, 5), -22, -6), (new("tree_fat", 5.4f, 0.6f, 5), 22, -8));
                Scatter(zone, random, 26, new("tree_default", 4.6f, 0.45f, 5), new("tree_detailed", 5, 0.45f, 5), new("plant_bushDetailed", 3.4f, 1, 1.2f),
                    new("pot_large", 2.6f, 0.8f, 0.7f), new("log_stack", 3.4f, 1.2f, 1), new("stump_oldTall", 2.6f, 0.6f, 1.6f));
                Cover(zone, random, 260, 7, 2.6f, new("flower_redA", 2.6f), new("flower_yellowA", 2.6f), new("flower_yellowB", 2.6f), new("flower_purpleC", 2.6f),
                    new("plant_bushLarge", 2.2f), new("grass_large", 2.4f), new("grass_leafsLarge", 2.4f), new("mushroom_redGroup", 2.4f));
                Furnish(zone, random, [new(Barrel, 1, 0.6f, 0), new("pot_large", 2.4f, 0.8f, 0.6f), new("plant_bushDetailed", 2.6f, 0.9f, 1),
                    new("tent_smallClosed", 3.4f, 1.3f, 2), new("log_stack", 3, 1.1f, 0.9f)], new("metalFence", 0.3f));
                Surround(zone, random, 26, 40, "tree_default", "tree_oak", "tree_fat", "tree_detailed");
                break;
            case 11:
                Mark(zone, random, (new("statue_head", 6, 2, 5), -17, 6), (new("statue_obelisk", 8, 1.3f, 7), 17, -10), (new("alienBones", 0.9f, 3.6f, 2.2f), 14, 16),
                    (new("statue_columnDamaged", 6, 0.9f, 4), -12, -78), (new("statue_column", 6, 0.8f, 5.6f), 13, -80));
                Scatter(zone, random, 44, new("rock_tallA", 3, 1.4f, 2.6f), new("rock_tallB", 3, 1.4f, 2.6f), new("rocksTallOre", 0.42f, 1.5f, 2.2f),
                    new("rocksOre", 0.36f, 1.4f, 1), new("rock_tallH", 3.2f, 1.3f, 2.6f), new("tree_thin_dark", 4, 0.4f, 4), new("cactus_tall", 3.6f, 0.6f, 2.6f));
                Cover(zone, random, 210, 6, 2.8f, new("rock_smallA", 2.2f), new("rock_smallE", 2.2f), new("rock_smallH", 1.8f), new("rock_smallFlatB", 2.4f),
                    new("mushroom_redGroup", 2.6f), new("plant_flatShort", 2.4f), new("flower_redA", 2.6f), new("cactus_short", 1.8f));
                Settle(zone, random, 3, "rock_smallG", "rock_smallH", "rock_tallE", "rock_largeA");
                Float(zone, random, 90, new("rock_tallD", 6), new("rock_tallI", 7), new("rock_tallG", 6), new("rock_largeB", 5));
                break;
            case 2:
                Furnish(zone, random, [.. s_machines, new("tree_small", 2.4f, 0.5f, 2.4f), new("plant_bushDetailed", 2.4f, 0.8f, 1), new("pot_large", 2, 0.7f, 0.5f)], new("metalFence", 0.3f));
                Surround(zone, random, 26, 34, "buildingOpen", "buildingCorner", "stationLarge", "satelliteDishLarge", "tree_default", "tree_oak", "tree_fat");
                break;
            case 7:
                Furnish(zone, random, [.. s_machines, new("metalStructure", 0.3f, 1.5f, 3), new("pipeStand", 0.32f, 1, 2.8f)], new("metalFence", 0.3f));
                Surround(zone, random, 20, 36, "metalStructure", "metalStructureCross", "satelliteDishLarge", "pipeStandStraightLiner", "stationLarge", "buildingOpen");
                break;
            default:
                Furnish(zone, random, [.. s_machines, new("robot", 0.6f, 0.8f, 0.9f), new("metalStructure", 0.3f, 1.5f, 3), new("pipeStand", 0.32f, 1, 2.8f)], new("metalFence", 0.3f));
                Surround(zone, random, 26, 34, "metalStructure", "metalStructureCross", "pipeStandStraightLiner", "stationLarge", "buildingCorridor", "spaceCraft5");
                break;
        }
    }

    /// <summary>
    /// Gets how far a place is from the way of the tale.
    /// </summary>
    public static float GetWayDistance(Zone zone, Vector3 place)
    {
        var (point, nearest) = (new Vector2(place.X, place.Z), float.MaxValue);
        for (var i = 0; i + 1 < zone.Way.Count; i++)
        {
            var line = zone.Way[i + 1] - zone.Way[i];
            var amount = MathHelper.Clamp(Vector2.Dot(point - zone.Way[i], line) / MathF.Max(0.01f, line.LengthSquared()), 0, 1);
            nearest = MathF.Min(nearest, Vector2.Distance(point, zone.Way[i] + (line * amount)));
        }

        return nearest;
    }

    /// <summary>
    /// Puts each large thing at the free place that is the nearest to the wanted one.
    /// </summary>
    private static void Mark(Zone zone, Random random, params (PropKind Kind, float X, float Z)[] marks)
    {
        foreach (var (kind, x, z) in marks)
        {
            var turn = random.NextSingle() * MathHelper.TwoPi;
            for (var i = 0; i < 260; i++)
            {
                // goes around the wanted place in a spiral
                var (angle, distance) = (i * 2.4f, 0.75f * MathF.Sqrt(i));
                var place = zone.Drop(x + (MathF.Cos(angle) * distance), z + (MathF.Sin(angle) * distance));
                if (IsFree(zone, place, kind.Radius))
                {
                    Add(zone, kind, place, turn, 1);
                    break;
                }
            }
        }
    }

    private static void Scatter(Zone zone, Random random, int count, params PropKind[] kinds)
    {
        var placed = 0;
        for (var i = 0; i < count * 14 && placed < count; i++)
        {
            var kind = kinds[random.Next(kinds.Length)];
            var place = GetRandomPlace(zone, random);
            if (IsFree(zone, place, kind.Radius))
            {
                Add(zone, kind, place, random.NextSingle() * MathHelper.TwoPi, 0.8f + (0.45f * random.NextSingle()));
                placed++;
            }
        }
    }

    /// <summary>
    /// Covers the ground with groups of small things, as plants grow.
    /// </summary>
    private static void Cover(Zone zone, Random random, int groups, int most, float reach, params PropKind[] kinds)
    {
        for (var i = 0; i < groups; i++)
        {
            // puts most groups along the way, where the hero sees them from near
            var center = i % 5 < 3 && zone.Way.Count > 1 ? GetPlaceNearWay(zone, random) : GetRandomPlace(zone, random);
            // keeps one or two kinds in a group, which looks more natural than a mix of all
            var (first, second) = (kinds[random.Next(kinds.Length)], kinds[random.Next(kinds.Length)]);
            for (var j = random.Next(1, most + 1); j > 0; j--)
            {
                var place = zone.Drop(center.X + ((random.NextSingle() - 0.5f) * 2 * reach), center.Z + ((random.NextSingle() - 0.5f) * 2 * reach));
                if (IsDry(zone, place) && !IsSteep(zone, place) && Vector3.Distance(place, zone.Arena) > zone.ArenaRadius * 0.92f && GetWayDistance(zone, place) > 1.3f && !IsInBlock(zone, place, 0.4f))
                {
                    var kind = j % 3 == 0 ? second : first;
                    if (kind.Model.StartsWith("crater", StringComparison.Ordinal) && GetWayDistance(zone, place) < 5)
                    {
                        // is too wide for the side of the way, where the hero would walk through its border
                        continue;
                    }

                    zone.Props.Add(new(kind.Model, place, random.NextSingle() * MathHelper.TwoPi, kind.Size * (0.75f + (0.5f * random.NextSingle()))));
                }
            }
        }
    }

    /// <summary>
    /// Dresses the cliffs around a world, where the hero cannot go.
    /// </summary>
    private static void Rim(Zone zone, Random random, int count, params PropKind[] kinds)
    {
        var placed = 0;
        for (var i = 0; i < count * 12 && placed < count; i++)
        {
            var place = GetRandomPlace(zone, random);
            if (!float.IsInfinity(place.Y) && place.Y > zone.GetGround(zone.Arena.X, zone.Arena.Z) + 9 && !IsSteep(zone, place) && GetWayDistance(zone, place) > 14)
            {
                var kind = kinds[random.Next(kinds.Length)];
                zone.Props.Add(new(kind.Model, place - new Vector3(0, 0.3f, 0), random.NextSingle() * MathHelper.TwoPi, kind.Size * (0.8f + (0.5f * random.NextSingle()))));
                placed++;
            }
        }
    }

    /// <summary>
    /// Puts things in the deep water, such as leaves that swim and rocks that stand out.
    /// </summary>
    private static void Float(Zone zone, Random random, int count, params PropKind[] kinds)
    {
        for (var i = 0; i < count; i++)
        {
            var place = GetRandomPlace(zone, random);
            var isLeaf = kinds[0].Model.StartsWith("lily", StringComparison.Ordinal);
            // keeps the leaves on the water that stays, because the rest of it leaves in the tale
            var level = isLeaf && zone.Water!.Gate is not null ? zone.Water.LowLevel : zone.Water!.Level;
            if (place.Y < level - 0.4f && GetWayDistance(zone, place) > 7 && !IsInBlock(zone, place with { Y = level }, 2))
            {
                var kind = kinds[random.Next(kinds.Length)];
                zone.Props.Add(new(kind.Model, place with { Y = isLeaf ? level + 0.04f : level - 1.2f }, random.NextSingle() * MathHelper.TwoPi, kind.Size * (0.7f + (0.6f * random.NextSingle()))));
            }
        }
    }

    /// <summary>
    /// Furnishes the decks along their two long sides, because the way goes through their middle.
    /// </summary>
    private static void Furnish(Zone zone, Random random, PropKind[] kinds, PropKind fence)
    {
        foreach (var block in zone.Blocks.Where(block => block.Stuff == Stuff.Deck && block.Gate is null).ToList())
        {
            var (min, max) = (block.Box.Min, block.Box.Max);
            if (max.X - min.X < 20 || max.Z - min.Z < 16)
            {
                continue;
            }

            foreach (var side in new[] { -1, 1 })
            {
                var edge = side < 0 ? min.X : max.X;
                for (var z = min.Z + 2; z < max.Z - 1.5f; z += 2.7f + (1.2f * random.NextSingle()))
                {
                    var kind = kinds[random.Next(kinds.Length)];
                    var place = new Vector3(edge - (side * (kind.Radius + 0.35f)), max.Y, z);
                    if (random.NextSingle() < 0.72f && IsFreeOnDeck(zone, place, kind.Radius))
                    {
                        // turns the front of a machine to the deck
                        Add(zone, kind, place, side * -MathHelper.PiOver2, 1);
                    }
                    else if (IsFreeOnDeck(zone, new(edge - (side * 0.3f), max.Y, z), 0.6f))
                    {
                        zone.Props.Add(new(fence.Model, new(edge - (side * 0.15f), max.Y, z), MathHelper.PiOver2, fence.Size));
                    }
                }
            }

            // hangs pipes and frames under the deck
            for (var i = 0; i < 5; i++)
            {
                var place = new Vector3(MathHelper.Lerp(min.X, max.X, 0.15f + (0.7f * random.NextSingle())), min.Y - 3.4f, MathHelper.Lerp(min.Z, max.Z, 0.12f + (0.76f * random.NextSingle())));
                zone.Props.Add(new(i % 2 == 0 ? "metalStructureCross" : "pipeStandStraightLiner", place, i * MathHelper.PiOver2, 0.42f));
            }
        }
    }

    /// <summary>
    /// Lets other platforms float on both sides of the way, with their houses and machines.
    /// </summary>
    private static void Surround(Zone zone, Random random, int count, float distance, params string[] models)
    {
        var (near, far) = (zone.Goals[0].Start, zone.Arena);
        for (var i = 0; i < count; i++)
        {
            var along = (i + (0.6f * random.NextSingle())) / count;
            var side = i % 2 == 0 ? 1 : -1;
            var center = Vector3.Lerp(near, far, along) + new Vector3(side * (distance + (30 * random.NextSingle())), -9 + (15 * random.NextSingle()), 0);
            if (zone.Rails.Exists(rail => rail.Points.Any(point => Vector3.Distance(point, center) < 19)) || zone.Blocks.Exists(block => Vector3.Distance(Vector3.Clamp(center, block.Box.Min, block.Box.Max), center) < 13))
            {
                continue;
            }

            zone.Islands.Add((center, 7 + (4 * random.NextSingle())));
            for (var j = 0; j < 4; j++)
            {
                var angle = (j * MathHelper.PiOver2) + random.NextSingle();
                var model = models[random.Next(models.Length)];
                var size = model.StartsWith("tree", StringComparison.Ordinal) ? 4.4f : 0.5f;
                zone.Props.Add(new(model, center + (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 4.2f), angle, size));
            }
        }
    }

    private static void Add(Zone zone, PropKind kind, Vector3 place, float turn, float scale)
    {
        if (kind.Model == Barrel)
        {
            // leaves the stalls out of the reach of a blast, so that nobody is hurt while buying
            if (zone.Stalls.TrueForAll(stall => Vector3.Distance(stall, place) > 6))
            {
                zone.Barrels.Add(place);
            }

            return;
        }

        zone.Props.Add(new(kind.Model, place, turn, kind.Size * scale));
        if (kind.Height > 0)
        {
            // is a little smaller than the picture, so that a corner that is not there never stops the hero
            var side = kind.Radius * 1.5f * scale;
            zone.AddBlock(place + new Vector3(0, kind.Height * scale, 0), new(side, (kind.Height * scale) + 0.5f, side), Stuff.Hidden, Color.White);
        }
    }

    private static Vector3 GetRandomPlace(Zone zone, Random random)
    {
        var (min, max) = zone.Extent;
        return zone.Drop(MathHelper.Lerp(min.X, max.X, random.NextSingle()), MathHelper.Lerp(min.Y, max.Y, random.NextSingle()));
    }

    private static Vector3 GetPlaceNearWay(Zone zone, Random random)
    {
        var index = random.Next(zone.Way.Count - 1);
        var point = Vector2.Lerp(zone.Way[index], zone.Way[index + 1], random.NextSingle());
        var angle = random.NextSingle() * MathHelper.TwoPi;
        var distance = 2.5f + (7 * random.NextSingle());
        return zone.Drop(point.X + (MathF.Cos(angle) * distance), point.Y + (MathF.Sin(angle) * distance));
    }

    /// <summary>
    /// Lays stones around the foot of the large rocks, which breaks their straight sides.
    /// </summary>
    private static void Settle(Zone zone, Random random, float size, params string[] models)
    {
        foreach (var block in zone.Blocks.Where(block => block.Stuff == Stuff.Rock && block.Box.Max.X - block.Box.Min.X > 2.5f).ToList())
        {
            var (min, max) = (block.Box.Min, block.Box.Max);
            for (var i = 0; i < 12; i++)
            {
                var along = random.NextSingle();
                var place = (i % 4) switch
                {
                    0 => new Vector2(MathHelper.Lerp(min.X, max.X, along), min.Z),
                    1 => new Vector2(MathHelper.Lerp(min.X, max.X, along), max.Z),
                    2 => new Vector2(min.X, MathHelper.Lerp(min.Z, max.Z, along)),
                    _ => new Vector2(max.X, MathHelper.Lerp(min.Z, max.Z, along))
                };
                var foot = zone.Drop(place.X, place.Y, -0.15f);
                if (!float.IsInfinity(foot.Y) && foot.Y < max.Y - 0.8f && foot.Y > min.Y - 2)
                {
                    zone.Props.Add(new(models[random.Next(models.Length)], foot, random.NextSingle() * MathHelper.TwoPi, size * (0.6f + (0.6f * random.NextSingle()))));
                }
            }
        }
    }

    private static bool IsFree(Zone zone, Vector3 place, float radius)
    {
        return IsDry(zone, place) && !IsSteep(zone, place) && Vector3.Distance(place, zone.Arena) > zone.ArenaRadius + 1 + radius && GetWayDistance(zone, place) > WayWidth + radius
            // leaves the border of an island free
            && !float.IsInfinity(zone.GetGround(place.X + radius + 1, place.Z)) && !float.IsInfinity(zone.GetGround(place.X - radius - 1, place.Z))
            && !float.IsInfinity(zone.GetGround(place.X, place.Z + radius + 1)) && !float.IsInfinity(zone.GetGround(place.X, place.Z - radius - 1))
            && !IsBusy(zone, place, 2.6f + radius) && !IsInBlock(zone, place, 1.4f + radius);
    }

    private static bool IsFreeOnDeck(Zone zone, Vector3 place, float radius)
    {
        // counts the ground of a fight without its corners
        return new Vector2(place.X - zone.Arena.X, place.Z - zone.Arena.Z).Length() > zone.ArenaRadius - 1 && !IsBusy(zone, place, 1.7f + radius)
            && !zone.Blocks.Exists(block => block.Box.Max.Y > place.Y + 0.2f && block.Box.Min.Y < place.Y + 3 && Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < 0.9f + radius)
            // leaves room for a jump from the deck beside it
            && !zone.Blocks.Exists(block => block.Box.Max.Y < place.Y + 4 && block.Box.Max.Y > place.Y - 4 && !IsOver(block, place) && Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < 6)
            && !zone.Movers.Exists(mover => Vector3.Distance(mover.From, place) < 7 || Vector3.Distance(mover.To, place) < 7)
            && !zone.Winds.Exists(wind => Vector3.Distance(Vector3.Clamp(place, wind.Box.Min, wind.Box.Max), place) < 5)
            && !zone.Rails.Exists(rail => rail.Points.Any(point => Vector3.Distance(point, place) < 4));
    }

    private static bool IsOver(Block block, Vector3 place)
    {
        return place.X > block.Box.Min.X && place.X < block.Box.Max.X && place.Z > block.Box.Min.Z && place.Z < block.Box.Max.Z;
    }

    private static bool IsDry(Zone zone, Vector3 place)
    {
        return !float.IsInfinity(place.Y) && place.Y > (zone.Water?.Level ?? -99) + 0.3f && zone.Ice?.Invoke(place.X, place.Z) != true;
    }

    private static bool IsSteep(Zone zone, Vector3 place)
    {
        return zone.IsTooSteep(place, Vector3.Right, 0.6f) || zone.IsTooSteep(place, Vector3.Left, 0.6f) || zone.IsTooSteep(place, Vector3.Forward, 0.6f) || zone.IsTooSteep(place, Vector3.Backward, 0.6f);
    }

    private static bool IsInBlock(Zone zone, Vector3 place, float gap)
    {
        return zone.Blocks.Exists(block => Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < gap);
    }

    private static bool IsBusy(Zone zone, Vector3 place, float gap)
    {
        return zone.Busy.Exists(other => new Vector2(other.X - place.X, other.Z - place.Z).Length() < gap && MathF.Abs(other.Y - place.Y) < 8)
            || zone.Rails.Exists(rail => rail.Points.Any(point => new Vector2(point.X - place.X, point.Z - place.Z).Length() < gap + 2 && MathF.Abs(point.Y - place.Y) < 8));
    }
}
