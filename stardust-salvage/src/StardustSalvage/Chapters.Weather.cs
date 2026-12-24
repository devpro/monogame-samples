using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Builds the five worlds with their own weather. Each weather changes how the hero moves.
/// </summary>
public static partial class Chapters
{
    private static readonly (float X, float Z, float Radius, float Height)[] s_isles =
    [
        (0, 0, 22, 1.8f), (0, -52, 21, 1.8f), (-48, -40, 14, 1.8f), (47, -60, 14, 1.8f), (0, -132, 34, 1.8f)
    ];

    private static readonly (float X, float Z, float Radius, float Height)[] s_hills = [(0, 0, 24, 5), (-44, -34, 17, 5), (44, -34, 17, 5), (0, -70, 18, 5)];

    /// <summary>
    /// Builds the world of the sun: islands, with flowers that throw the hero up.
    /// </summary>
    private static Zone CreateIsles()
    {
        var look = new Look(
            new(158, 196, 204), new(74, 130, 176), 90, 330, new(0.6f, 0.6f, 0.6f), new(0.46f, 0.42f, 0.32f), new(-0.45f, -0.75f, -0.4f),
            new(188, 168, 124), new(146, 128, 102), new(240, 158, 110), false, false);
        var zone = new Zone(GetName(4), look, 1.5f, 1.8f)
        {
            Ground = GetIslesGround,
            Extent = (new(-72, -176), new(72, 34)),
            Arena = new(0, GetIslesGround(0, -132), -132),
            ArenaRadius = 26,
            Weather = Weather.Sun,
            Water = new(0, new(64, 148, 160)),
            Ship = new(-8, GetIslesGround(-8, 6), 6)
        };
        var (rock, wood) = (new Color(170, 144, 118), new Color(150, 112, 80));
        zone.AddBlock(new(0, 0.9f, -23.5f), new(4.4f, 6, 4.4f), Stuff.Rock, rock);
        zone.AddBlock(new(2, 1.1f, -30), new(4.4f, 6, 4.4f), Stuff.Rock, rock);
        foreach (var (x, z) in new[] { (-22f, -50f), (-28f, -47f), (-34f, -44f), (22f, -54f), (28f, -56f), (34f, -58f) })
        {
            zone.AddBlock(new(x, 1, z), new(4, 6, 4), Stuff.Rock, rock);
        }

        // puts the third cell on a rock that only the flower reaches
        zone.AddBlock(new(6, 9, -62), new(7, 12, 7), Stuff.Rock, rock);
        zone.Springs.Add(new(zone.Drop(-3, -60), 23));
        zone.AddBlock(new(0, 2, -87), new(6, 1, 42), Stuff.Deck, wood);
        zone.AddBlock(new(0, 10, -80), new(16, 9, 0.8f), Stuff.Glow, look.Accent, "reef");

        // builds the way of flowers to the treasure, behind the island in the west
        zone.Springs.Add(new(zone.Drop(-48, -47), 24));
        zone.AddBlock(new(-48, 8, -61), new(6, 15, 6), Stuff.Rock, rock);
        zone.Springs.Add(new(new(-48, 8, -61), 22));
        zone.AddBlock(new(-44, 14.5f, -74), new(7, 22, 7), Stuff.Rock, rock);
        zone.Treasure = new(-44, 14.5f, -74);

        zone.Stalls.AddRange([zone.Drop(8, 6), zone.Drop(-10, -62)]);
        zone.Cells.AddRange([zone.Drop(-50, -38, 1), zone.Drop(49, -61, 1), new(6, 10, -62)]);
        zone.Stars.AddRange([zone.Drop(-14, 4, 1), zone.Drop(53, -66, 1), new(-48, 9, -59)]);
        zone.AddCrates(0, (7, -6), (8.5f, -7), (-9, -8), (12, -48), (13, -50), (-12, -46), (-52, -34), (-53, -36), (44, -66), (45.5f, -67), (-20, -118), (20, -118), (-22, -140), (22, -140));
        zone.Barrels.AddRange([zone.Drop(8, -44), zone.Drop(-10, -54), zone.Drop(-45, -36), zone.Drop(44, -56)]);
        zone.AddFoes("beach", (FoeKind.Beetle, -3, 0, -46), (FoeKind.Beetle, 5, 0, -48), (FoeKind.Grunt, 0, 0, -55), (FoeKind.Grunt, 9, 0, -53));
        zone.AddFoes("west", (FoeKind.Grunt, -50, 0, -42), (FoeKind.Drone, -46, 0, -36), (FoeKind.Beetle, -44, 0, -42));
        zone.AddFoes("east", (FoeKind.Brute, 48, 0, -62), (FoeKind.Drone, 50, 0, -56));
        zone.Goals.Add(new(GoalKind.Reach, "Jump over the stones to the next island", zone.Drop(0, -40), zone.Drop(0, 8), Talk: "isles-start", Radius: 5));
        zone.Goals.Add(new(GoalKind.Cells, "Find the three sun cells", zone.Cells[0], zone.Drop(0, -38), Opens: "reef", Talk: "isles-cells"));
        zone.Goals.Add(new(GoalKind.Reach, "Walk over the long pier", zone.Drop(0, -110), zone.Drop(0, -64), Talk: "isles-gate", Radius: 5));
        zone.Goals.Add(new(GoalKind.Boss, "Calm King Clack", zone.Arena, zone.Drop(0, -111), Talk: "isles-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the isles", zone.Arena, zone.Drop(0, -111), Talk: "isles-end", Radius: 3));
        zone.Plant(TreeKind.Palm, 4, 26, 6.5f, new(0, 17), new(0, -24), new(0, -40), new(-3, -60), new(0, -66), new(0, -110), new(0, -52), new(-50, -38), new(-48, -48), new(-20, -50), new(50, -62));
        return zone;
    }

    private static float GetIslesGround(float x, float z)
    {
        return GetHills(s_isles, x, z, -6, 6, 10) + (0.12f * MathF.Sin(x * 0.4f) * MathF.Cos(z * 0.35f));
    }

    /// <summary>
    /// Builds the world of the rain: a valley under water, where the way appears when the water leaves.
    /// </summary>
    private static Zone CreateValley()
    {
        var look = new Look(
            new(116, 130, 138), new(76, 88, 102), 36, 170, new(0.56f, 0.58f, 0.62f), new(0.26f, 0.27f, 0.28f), new(-0.3f, -0.85f, -0.3f),
            new(92, 122, 88), new(98, 90, 82), new(112, 190, 196), false, false);
        var zone = new Zone(GetName(5), look, 1.7f, 2.1f)
        {
            Ground = GetValleyGround,
            Extent = (new(-90, -190), new(90, 46)),
            Arena = new(0, GetValleyGround(0, -152), -152),
            ArenaRadius = 27,
            Weather = Weather.Rain,
            Water = new(3, new(78, 110, 118), -2.5f, "drain"),
            Ship = new(-9, GetValleyGround(-9, 6), 6)
        };
        var (wall, roof, rock) = (new Color(132, 112, 98), new Color(118, 78, 72), new Color(108, 106, 104));

        // builds the streets of the village, whose roofs stand out of the water
        foreach (var (x, z, top) in new[]
        {
            (0f, -25f, 4f), (0f, -32f, 5.2f), (0f, -39f, 6.2f), (0f, -46f, 5.2f), (0f, -52.5f, 4f),
            (-19.8f, -15.3f, 4f), (-25.3f, -19.5f, 5f), (-30.8f, -23.8f, 4.2f), (19.8f, -15.3f, 4f), (25.3f, -19.5f, 5f), (30.8f, -23.8f, 4.2f)
        })
        {
            zone.AddBlock(new(x, top - 0.5f, z), new(4.2f, top + 2.5f, 4.2f), Stuff.Wall, wall);
            zone.AddBlock(new(x, top, z), new(5, 0.5f, 5), Stuff.Deck, roof);
        }

        // builds the drowned tower, which can only be climbed from the dry ground
        zone.AddBlock(new(-52, 0.1f, -76), new(5, 4, 5), Stuff.Rock, rock);
        zone.AddBlock(new(-58, 2.1f, -80), new(4.6f, 6, 4.6f), Stuff.Rock, rock);
        zone.AddBlock(new(-63, 4.1f, -74), new(4.6f, 8, 4.6f), Stuff.Rock, rock);
        zone.AddBlock(new(-58, 6.1f, -67), new(6, 10, 6), Stuff.Rock, rock);
        zone.Treasure = new(-58, 6.1f, -67);

        zone.AddHouse(zone.Drop(-8, -6), new(5, 3.4f, 5), wall, roof);
        zone.AddHouse(zone.Drop(12, -4), new(5, 3.4f, 5), wall, roof);
        zone.AddHouse(zone.Drop(48, -28), new(4.6f, 3.2f, 4.6f), wall, roof);
        zone.Stalls.AddRange([zone.Drop(8, 8), zone.Drop(10, -92)]);
        zone.Cells.AddRange([zone.Drop(-46, -36, 1), zone.Drop(46, -38, 1), zone.Drop(0, -73, 1)]);
        zone.Stars.AddRange([new(0, 7.2f, -39), zone.Drop(-50, -30, 1), zone.Drop(62, -70, 1)]);
        zone.AddCrates(
            0, (5, 14), (6.5f, 15), (-14, 2), (-40, -28), (-41, -29.5f), (40, -40), (41, -41), (-5, -76), (5, -76), (-24, -56), (26, -54), (27, -56), (60, -66), (64, -72), (-6, -98), (6, -98),
            (-20, -140), (20, -140), (-20, -164), (20, -164));
        zone.Barrels.AddRange([zone.Drop(-42, -38), zone.Drop(40, -32), zone.Drop(-18, -84), zone.Drop(18, -84)]);
        zone.AddFoes("west", (FoeKind.Grunt, -46, 0, -32), (FoeKind.Drone, -42, 0, -38), (FoeKind.Drone, -48, 0, -38));
        zone.AddFoes("east", (FoeKind.Beetle, 42, 0, -34), (FoeKind.Beetle, 46, 0, -34), (FoeKind.Grunt, 44, 0, -40));
        zone.AddFoes("hill", (FoeKind.Grunt, -4, 0, -68), (FoeKind.Brute, 2, 0, -72));
        zone.AddFoes(
            "floor", (FoeKind.Beetle, -10, 0, -92), (FoeKind.Beetle, 10, 0, -96), (FoeKind.Beetle, 0, 0, -94), (FoeKind.Grunt, -8, 0, -99), (FoeKind.Grunt, 8, 0, -99), (FoeKind.Drone, 0, 0, -100));
        zone.Goals.Add(new(GoalKind.Cells, "Find the three keys of the dam", zone.Cells[0], zone.Drop(0, 10), "hill", "drain", "valley-start"));
        zone.Goals.Add(new(GoalKind.Clear, "Clear the ground of the valley", zone.Drop(0, -94), zone.Drop(0, -72), "floor", Talk: "valley-drain"));
        zone.Goals.Add(new(GoalKind.Reach, "Follow the old river", zone.Drop(0, -124), zone.Drop(0, -96), Radius: 6));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Mudwick", zone.Arena, zone.Drop(0, -129), Talk: "valley-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the valley", zone.Arena, zone.Drop(0, -129), Talk: "valley-end", Radius: 3));
        zone.Plant(
            TreeKind.Willow, 5, 24, 6, new(0, 20), new(0, -24), new(0, -73), new(0, -130), new(0, -73), new(-46, -36), new(0, 0), new(46, -38), new(0, -73), new(-52, -78), new(-60, -78));
        return zone;
    }

    private static float GetValleyGround(float x, float z)
    {
        var land = MathF.Sqrt((x * x) + ((z + 36) * (z + 36))) - 78;
        var river = MathF.Max(MathF.Abs(x) - 9, MathF.Abs(z + 118) - 15);
        var marsh = MathF.Sqrt((x * x) + ((z + 152) * (z + 152))) - 30;
        var outside = MathF.Max(0, MathF.Min(land, MathF.Min(river, marsh)));
        var mud = 0.35f * MathF.Sin(x * 0.21f) * MathF.Cos(z * 0.17f) * Fade(x, z, 0, -152, 26, 34);
        return GetHills(s_hills, x, z, -2, 8, 12) + mud + MathF.Min(15 + (2 * MathF.Sin((x - z) * 0.2f)), outside * 2.4f);
    }

    /// <summary>
    /// Builds the world of the snow: a village, a frozen lake to slide on, and a mountain on the other side of a gap.
    /// </summary>
    private static Zone CreateFrost()
    {
        var look = new Look(
            new(164, 176, 194), new(100, 118, 152), 50, 220, new(0.54f, 0.56f, 0.62f), new(0.32f, 0.3f, 0.28f), new(0.5f, -0.65f, -0.35f),
            new(170, 180, 196), new(114, 122, 142), new(232, 160, 96), false, false);
        var zone = new Zone(GetName(6), look, 2.1f, 2.7f)
        {
            Ground = GetFrostGround,
            Extent = (new(-66, -290), new(66, 46)),
            Arena = new(0, GetFrostGround(0, -252), -252),
            ArenaRadius = 27,
            Weather = Weather.Snow,
            Ice = IsIcy,
            Ship = new(-8, GetFrostGround(-8, 18), 18)
        };
        var (wall, roof, ice) = (new Color(142, 108, 88), new Color(150, 162, 182), new Color(132, 164, 190));
        zone.AddHouse(zone.Drop(-14, 0), new(6, 3.6f, 6), wall, roof);
        zone.AddHouse(zone.Drop(15, 2), new(6, 3.6f, 6), wall, roof);
        zone.AddHouse(zone.Drop(-20, -16), new(6, 3.6f, 6), wall, roof);
        zone.AddHouse(zone.Drop(21, -18), new(6, 3.6f, 6), wall, roof);
        foreach (var (x, z) in new[] { (-9f, -56f), (10f, -64f), (-5f, -72f) })
        {
            zone.AddBlock(zone.Drop(x, z, 1.6f), new(3, 3, 3), Stuff.Rock, ice);
        }

        // builds the stairs of ice along the cliff in the west
        var foot = zone.GetGround(-34, -24);
        zone.AddBlock(new(-34, foot + 2, -24), new(4.6f, 5, 4.6f), Stuff.Rock, ice);
        zone.AddBlock(new(-40, foot + 4, -29), new(4.4f, 7, 4.4f), Stuff.Rock, ice);
        zone.AddBlock(new(-42, foot + 6, -37), new(4.4f, 9, 4.4f), Stuff.Rock, ice);
        zone.AddBlock(new(-37, foot + 8, -44), new(6, 11, 6), Stuff.Rock, ice);
        zone.Treasure = new(-37, foot + 8, -44);

        var (start, end) = (zone.Drop(0, -96, 0.7f), zone.Drop(0, -160, 1.4f));
        zone.Rails.Add(new(start, new(5, 3, -106), new(24, 9, -120), new(18, 15, -136), new(2, 13.5f, -150), end));
        zone.AddBlock(zone.Drop(-20, -184, 2), new(5, 5, 5), Stuff.Rock, ice);
        zone.AddBlock(zone.Drop(20, -178, 2), new(5, 5, 5), Stuff.Rock, ice);
        zone.AddBlock(new(0, 20, -214), new(26, 11, 1), Stuff.Glow, look.Accent, "pass");
        zone.Lamps.AddRange([new(zone.Drop(-20, -184, 2), "fire-1", "fires"), new(zone.Drop(20, -178, 2), "fire-2", "fires"), new(zone.Drop(0, -200), "fire-3", "fires")]);

        zone.Stalls.AddRange([zone.Drop(8, 16), zone.Drop(10, -166)]);
        zone.Stars.AddRange([zone.Drop(30, -40, 1), zone.Drop(-9, -56, 2.6f), zone.Drop(-28, -168, 1)]);
        zone.AddCrates(
            0, (6, 4), (7.5f, 3), (-8, -14), (24, -10), (25, -12), (-24, -8), (30, -44), (32, -36), (-28, -50), (-6, -92), (6, -92), (-10, -164), (28, -186), (26, -188), (-26, -190),
            (-20, -240), (20, -240), (-22, -262), (22, -262));
        zone.Barrels.AddRange([zone.Drop(-10, -22), zone.Drop(12, -26), zone.Drop(-14, -178), zone.Drop(14, -186)]);
        zone.AddFoes("village", (FoeKind.Grunt, -5, 0, -8), (FoeKind.Grunt, 6, 0, -10), (FoeKind.Beetle, -2, 0, -16), (FoeKind.Beetle, 3, 0, -18), (FoeKind.Brute, 0, 0, -24), (FoeKind.Drone, 10, 0, -20));
        zone.AddFoes("lake", (FoeKind.Drone, -8, 0, -64), (FoeKind.Drone, 8, 0, -58), (FoeKind.Beetle, 0, 0, -70), (FoeKind.Grunt, 4, 0, -90));
        zone.AddFoes("mountain", (FoeKind.Grunt, -18, 0, -178), (FoeKind.Beetle, -12, 0, -186), (FoeKind.Grunt, 18, 0, -184), (FoeKind.Drone, 12, 0, -176), (FoeKind.Brute, 0, 0, -194), (FoeKind.Drone, -4, 0, -198));
        zone.Goals.Add(new(GoalKind.Clear, "Save the village", zone.Drop(0, -14), zone.Drop(0, 18), "village", Talk: "frost-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Slide over the frozen lake", zone.Drop(0, -90), zone.Drop(0, -30), Talk: "frost-lake", Radius: 6));
        zone.Goals.Add(new(GoalKind.Reach, "Ride the ice rail to the mountain", zone.Drop(0, -164), zone.Drop(0, -90), Radius: 9));
        zone.Goals.Add(new(GoalKind.Light, "Light the three fires", zone.Drop(0, -200), zone.Drop(0, -164), "fires", "pass", "frost-fires"));
        zone.Goals.Add(new(GoalKind.Reach, "Go up the pass", zone.Drop(0, -228), zone.Drop(0, -202), Radius: 6));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Grumblefrost", zone.Arena, zone.Drop(0, -231), Talk: "frost-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the snow", zone.Arena, zone.Drop(0, -231), Talk: "frost-end", Radius: 3));
        zone.Plant(
            TreeKind.Pine, 6, 46, 7, new(0, 28), new(0, -96), new(0, -160), new(-20, -184), new(0, -200), new(20, -178), new(0, -164), new(0, -240), new(0, -30), new(-34, -24), new(-42, -37), new(-37, -44));
        return zone;
    }

    private static bool IsIcy(float x, float z)
    {
        return (x * x) + ((z + 62) * (z + 62)) < 23 * 23 || (x * x) + ((z + 252) * (z + 252)) < 12 * 12;
    }

    private static float GetFrostGround(float x, float z)
    {
        var isMountain = z < -125;
        if (z is < -100 and > -152)
        {
            return float.NegativeInfinity;
        }

        float outside;
        if (isMountain)
        {
            var plateau = MathF.Sqrt((x * x) + ((z + 180) * (z + 180))) - 36;
            var pass = MathF.Max(MathF.Abs(x) - 9, MathF.Abs(z + 220) - 16);
            var lair = MathF.Sqrt((x * x) + ((z + 252) * (z + 252))) - 30;
            outside = MathF.Min(plateau, MathF.Min(pass, lair));
        }
        else
        {
            outside = (MathF.Sqrt(((x * x) / (52 * 52)) + ((z + 36) * (z + 36) / (70 * 70))) - 1) * 52;
        }

        var hills = (0.8f * MathF.Sin((x * 0.11f) + 0.6f) * MathF.Cos(z * 0.09f)) + (0.35f * MathF.Sin((x + z) * 0.2f));
        var flat = MathF.Min(MathF.Min(Fade(x, z, 0, -62, 25, 34), Fade(x, z, 0, -96, 6, 14)), MathF.Min(Fade(x, z, 0, -252, 30, 38), Fade(x, z, 0, -160, 8, 16)));
        return (isMountain ? 10 : 0) + (hills * flat) + MathF.Min(14 + (2 * MathF.Sin((x + z) * 0.23f)), MathF.Max(0, outside) * 2.4f);
    }

    /// <summary>
    /// Builds the world of the storm: platforms over the clouds, with rising air between them.
    /// </summary>
    private static Zone CreateRigs()
    {
        var look = new Look(
            new(86, 94, 116), new(44, 48, 70), 60, 260, new(0.56f, 0.57f, 0.66f), new(0.3f, 0.31f, 0.36f), new(-0.4f, -0.75f, 0.35f),
            Color.White, Color.White, new(150, 190, 230), true, false);
        var zone = new Zone(GetName(7), look, 2.3f, 3)
        {
            Arena = new(0, 20, -262),
            ArenaRadius = 27,
            Weather = Weather.Storm,
            Ship = new(-7, 0, 5)
        };
        var (deck, wall) = (new Color(108, 114, 134), new Color(136, 116, 92));
        zone.AddBlock(new(0, 0, 0), new(24, 4, 24), Stuff.Deck, deck);
        zone.AddBlock(new(0, 0, -18.5f), new(5, 1, 14), Stuff.Deck, deck);
        zone.AddBlock(new(0, 1, -36), new(24, 4, 22), Stuff.Deck, deck);
        zone.AddBlock(new(-6, 2.4f, -36), new(4, 1.4f, 1.2f), Stuff.Wall, wall);
        zone.AddBlock(new(6, 2.4f, -34), new(4, 1.4f, 1.2f), Stuff.Wall, wall);
        AddWind(zone, 0, -53, 9, 10, -6, 18, 9);
        zone.AddBlock(new(0, 14, -70), new(24, 5, 22), Stuff.Deck, deck);
        AddWind(zone, 0, -89, 10, 12, 0, 21, 8);
        AddWind(zone, 0, -107, 10, 12, 0, 23, 8);
        zone.AddBlock(new(0, 16, -131), new(28, 5, 26), Stuff.Deck, deck);
        zone.AddBlock(new(-7, 17.5f, -132), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(7, 17.5f, -132), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 24, -143.6f), new(28, 8, 0.8f), Stuff.Glow, look.Accent, "mast");
        zone.AddBlock(new(0, 16, -151), new(7, 2, 14), Stuff.Deck, deck);
        zone.Rails.Add(new(new(0, 16.7f, -156), new(-4, 17.8f, -165), new(-24, 22, -182), new(-12, 28, -204), new(8, 26, -222), new(0, 21.6f, -240)));
        zone.AddBlock(new(0, 20, -262), new(58, 6, 56), Stuff.Deck, deck);

        // hides the treasure above the second deck, where only the wind goes
        AddWind(zone, -18, -70, 9, 9, 6, 28, 9);
        zone.AddBlock(new(-28, 25, -70), new(7, 3, 7), Stuff.Deck, wall);
        zone.AddBlock(new(-36, 27, -76), new(6, 3, 6), Stuff.Deck, wall);
        zone.Treasure = new(-36, 27, -76);
        zone.AddBlock(new(20, 3, -38), new(6, 3, 6), Stuff.Deck, wall);

        zone.Stalls.AddRange([new(8, 0, 4), new(9, 14, -64), new(-10, 16, -122)]);
        zone.Stars.AddRange([new(20, 4, -38), new(-28, 26, -70), new(24, 21, -286)]);
        zone.AddCrates(0, (-8, -7), (-9, -8.5f), (9, -8));
        zone.AddCrates(1, (-10, -28), (10, -28), (10, -45), (-10, -45));
        zone.AddCrates(14, (-9, -62), (-10, -63.5f), (9, -78), (-9, -78));
        zone.AddCrates(16, (12, -121), (11, -122.5f), (12, -141), (-12, -141));
        zone.AddCrates(20, (-24, -240), (24, -240), (-26, -262), (26, -262), (-24, -284), (22, -284));
        zone.Barrels.AddRange([new(3, 1, -31), new(-3, 1, -43), new(-8, 14, -72), new(4, 16, -128), new(-10, 16, -136), new(11, 16, -134)]);
        zone.AddFoes("rig", (FoeKind.Grunt, -6, 1, -41), (FoeKind.Grunt, 6, 1, -41), (FoeKind.Drone, -4, 1, -36), (FoeKind.Drone, 4, 1, -38), (FoeKind.Beetle, 0, 1, -40));
        zone.AddFoes("deck", (FoeKind.Grunt, -4, 14, -74), (FoeKind.Drone, 5, 14, -72), (FoeKind.Beetle, 2, 14, -76));
        zone.AddFoes(
            "mast", (FoeKind.Brute, -5, 16, -136), (FoeKind.Brute, 5, 16, -136), (FoeKind.Grunt, -10, 16, -138), (FoeKind.Grunt, 10, 16, -138), (FoeKind.Drone, -6, 16, -130), (FoeKind.Drone, 6, 16, -130));
        zone.Goals.Add(new(GoalKind.Clear, "Clear the first rig", new(0, 1, -38), new(0, 0, 6), "rig", Talk: "rigs-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Glide in the rising air", new(0, 14, -66), new(0, 1, -40), "deck", Talk: "rigs-wind", Radius: 7));
        zone.Goals.Add(new(GoalKind.Reach, "Fly from wind to wind", new(0, 16, -122), new(0, 14, -70), Radius: 7));
        zone.Goals.Add(new(GoalKind.Clear, "Win the mast", new(0, 16, -134), new(0, 16, -121), "mast", "mast", "rigs-mast"));
        zone.Goals.Add(new(GoalKind.Reach, "Ride into the storm", new(0, 20, -242), new(0, 16, -139), Radius: 9));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Skyrend", zone.Arena, new(0, 20, -241), Talk: "rigs-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the storm", zone.Arena, new(0, 20, -241), Talk: "rigs-end", Radius: 3));
        AddSkyline(zone, 31, 320, 1);
        return zone;
    }

    private static void AddWind(Zone zone, float x, float z, float width, float length, float bottom, float top, float speed)
    {
        zone.Winds.Add(new(new(new(x - (width / 2), bottom, z - (length / 2)), new(x + (width / 2), top, z + (length / 2))), speed));
    }

    /// <summary>
    /// Builds the world of the night: dark woods, where lamps make the bridges.
    /// </summary>
    private static Zone CreateWoods()
    {
        var look = new Look(
            new(48, 56, 92), new(18, 20, 44), 30, 150, new(0.42f, 0.45f, 0.62f), new(0.2f, 0.22f, 0.32f), new(0.4f, -0.8f, -0.3f),
            new(82, 108, 118), new(74, 72, 100), new(244, 196, 116), false, true);
        var zone = new Zone(GetName(8), look, 2.45f, 3.3f)
        {
            Ground = GetWoodsGround,
            Extent = (new(-36, -186), new(36, 32)),
            Arena = new(0, 0, -150),
            ArenaRadius = 27,
            Weather = Weather.Night,
            Ship = new(-8, GetWoodsGround(-8, 10), 10)
        };
        var rock = new Color(92, 88, 118);
        zone.AddBlock(new(0, 0.1f, -31), new(5, 0.5f, 18), Stuff.Glow, look.Accent, needs: "bridge");
        zone.AddBlock(new(0, 0.1f, -97.5f), new(5, 0.5f, 11), Stuff.Glow, look.Accent, needs: "grove-1");
        zone.AddBlock(new(0, 0.1f, -107), new(5, 0.5f, 8), Stuff.Glow, look.Accent, needs: "grove-2");
        zone.AddBlock(new(0, 0.1f, -117), new(5, 0.5f, 12), Stuff.Glow, look.Accent, needs: "grove-3");
        zone.AddBlock(zone.Drop(18, -72, 2), new(6, 5, 6), Stuff.Rock, rock);
        zone.AddBlock(zone.Drop(22, -65, 1), new(4, 4, 4), Stuff.Rock, rock);
        zone.AddBlock(zone.Drop(-10, -52, 2.4f), new(5, 5, 4), Stuff.Rock, rock);

        // makes one more bridge for a hero who finds the lamp behind the rock
        zone.AddBlock(zone.Drop(16, 11, 3), new(5, 6, 5), Stuff.Rock, rock);
        zone.AddBlock(new(31, 0.1f, 0), new(18, 0.5f, 4), Stuff.Glow, look.Accent, needs: "secret");
        zone.AddBlock(new(45, 0.4f, 0), new(11, 7, 11), Stuff.Rock, rock);
        zone.Treasure = new(46, 0.4f, 0);
        zone.Lamps.AddRange(
        [
            new(zone.Drop(4, -17), "bridge", "first"), new(zone.Drop(-20, -62), "grove-1", "grove"), new(zone.Drop(18, -72, 2), "grove-2", "grove"), new(zone.Drop(-6, -84), "grove-3", "grove"),
            new(zone.Drop(16, 16), "secret", "secret")
        ]);

        zone.Stalls.AddRange([zone.Drop(8, 6), zone.Drop(9, -48)]);
        zone.Stars.AddRange([zone.Drop(-10, -52, 3.4f), new(48, 1.4f, 3), zone.Drop(24, -80, 1)]);
        zone.AddCrates(0, (-12, -4), (-13, -5.5f), (12, -8), (-22, -70), (-23, -68), (14, -56), (15, -57.5f), (12, -84), (-18, -138), (18, -138), (-20, -160), (20, -160), (0, -174));
        zone.Barrels.AddRange([zone.Drop(-8, -10), zone.Drop(-14, -66), zone.Drop(6, -66)]);
        zone.AddFoes("edge", (FoeKind.Beetle, -4, 0, -10), (FoeKind.Beetle, 4, 0, -11), (FoeKind.Drone, 0, 0, -14));
        zone.AddFoes(
            "grove", (FoeKind.Grunt, -16, 0, -58), (FoeKind.Beetle, -20, 0, -66), (FoeKind.Drone, -14, 0, -64), (FoeKind.Brute, 12, 0, -72), (FoeKind.Grunt, 12, 0, -66), (FoeKind.Grunt, 0, 0, -80), (FoeKind.Beetle, -6, 0, -78),
            (FoeKind.Drone, 2, 0, -84));
        zone.Goals.Add(new(GoalKind.Light, "Strike the lamp beside the gap", zone.Drop(4, -17), zone.Drop(0, 10), "first", Talk: "woods-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Cross the bridge of light", zone.Drop(0, -44), zone.Drop(0, -16), Radius: 5));
        zone.Goals.Add(new(GoalKind.Light, "Light the three lamps of the grove", zone.Drop(-20, -62), zone.Drop(0, -46), "grove", Talk: "woods-grove"));
        zone.Goals.Add(new(GoalKind.Reach, "Follow the light", zone.Drop(0, -126), zone.Drop(0, -84), Radius: 5));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Hush", zone.Arena, zone.Drop(0, -127), Talk: "woods-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the woods", zone.Arena, zone.Drop(0, -127), Talk: "woods-end", Radius: 3));
        zone.Plant(
            TreeKind.Glow, 8, 34, 6, new(0, 20), new(0, -46), new(-20, -62), new(-6, -84), new(18, -76), new(0, -90), new(0, -130), new(0, 0), new(24, 0), new(16, 16), new(8, 12));
        foreach (var (place, size, _) in zone.Trees)
        {
            zone.Lights.Add((place + new Vector3(0, size * 0.75f, 0), new Color(70, 130, 140), size * 1.3f));
        }

        return zone;
    }

    private static float GetWoodsGround(float x, float z)
    {
        var edge = 1.5f * MathF.Sin(MathF.Atan2(x, z) * 7);
        var isLand = MathF.Sqrt((x * x) + (z * z)) < 25 + (MathF.Abs(x) > 6 && MathF.Abs(z) > 6 ? edge : 0)
            || MathF.Sqrt((x * x) + ((z + 66) * (z + 66))) < 29 || MathF.Sqrt((x * x) + ((z + 150) * (z + 150))) < 31;
        if (!isLand)
        {
            return float.NegativeInfinity;
        }

        var hills = 0.9f * MathF.Sin((x * 0.16f) + 1) * MathF.Sin(z * 0.13f);
        // keeps the ends of the bridges and the arena flat
        var flat = MathF.Min(
            MathF.Min(Fade(x, z, 0, -24, 5, 13), Fade(x, z, 0, -38, 5, 13)),
            MathF.Min(MathF.Min(Fade(x, z, 0, -93, 5, 13), Fade(x, z, 0, -150, 32, 40)), Fade(x, z, 24, 0, 5, 12)));
        return hills * flat;
    }

    /// <summary>
    /// Gets the height of round hills over a flat floor. Each one is flat on top, and falls over the given width.
    /// </summary>
    private static float GetHills((float X, float Z, float Radius, float Height)[] hills, float x, float z, float floor, float top, float width)
    {
        var highest = floor;
        foreach (var (centerX, centerZ, radius, height) in hills)
        {
            highest = MathF.Max(highest, MathHelper.Lerp(height, floor, Fade(x, z, centerX, centerZ, radius - top, radius - top + width)));
        }

        return highest;
    }
}
