using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Builds the worlds far from the great roads: a moon without weight, a fun fair and a volcano.
/// </summary>
public static partial class Chapters
{
    private static readonly (float X, float Z, float Radius)[] s_craters =
    [
        (17, 12, 6), (-15, 9, 5), (-14, -14, 4.5f), (19, -9, 5), (-6, 21, 3), (15, -68, 5), (-15, -50, 4), (10, -45, 3), (-14, -72, 4), (22, -150, 5), (-23, -134, 4.5f),
        (5, -166, 4)
    ];

    private static readonly (float X, float Z, float Radius, float Height)[] s_lavaRocks = [(0, 0, 25, 2), (0, -68, 23, 2), (0, -176, 30, 2)];

    /// <summary>
    /// Builds the moon where nothing is heavy, so that a jump goes over a house.
    /// </summary>
    private static Zone CreateMoon()
    {
        var look = new Look(
            new(116, 112, 152), new(28, 28, 62), 70, 280, new(0.52f, 0.52f, 0.62f), new(0.46f, 0.43f, 0.38f), new(-0.5f, -0.65f, -0.45f),
            new(152, 148, 172), new(98, 92, 126), new(118, 196, 196), false, true);
        var zone = new Zone(GetName(9), look, 1.4f, 1.65f)
        {
            Ground = GetMoonGround,
            Extent = (new(-36, -176), new(36, 32)),
            Arena = new(0, 0, -142),
            ArenaRadius = 26,
            Gravity = 0.5f,
            Ship = new(-8, GetMoonGround(-8, 9), 9)
        };
        var rock = new Color(164, 156, 188);
        zone.AddBlock(new(-12, 4.8f, -62), new(6, 8, 6), Stuff.Rock, rock);
        zone.AddBlock(new(13, 4.8f, -58), new(6, 8, 6), Stuff.Rock, rock);
        zone.AddBlock(new(36, 4, -62), new(8, 5, 8), Stuff.Rock, rock);
        zone.AddBlock(new(0, 0.1f, -97), new(6, 0.5f, 32), Stuff.Glow, look.Accent, needs: "path");

        // lets pieces of the moon float in the west, up to the treasure
        zone.AddBlock(new(-37, 3, 2), new(8, 5, 8), Stuff.Rock, rock);
        zone.AddBlock(new(-49, 8, -8), new(7, 5, 7), Stuff.Rock, rock);
        zone.AddBlock(new(-61, 13, 0), new(8, 5, 8), Stuff.Rock, rock);
        zone.Treasure = new(-62, 13, 0);

        zone.Stalls.AddRange([zone.Drop(9, 7), zone.Drop(8, -76)]);
        zone.Cells.AddRange([new(-12, 5.8f, -62), new(13, 5.8f, -58), new(37, 5, -62)]);
        zone.Stars.AddRange([new(-49, 9, -8), zone.Drop(24, 4, 1), zone.Drop(-19, -64, 1)]);
        zone.AddCrates(0, (13, -4), (14.5f, -5), (-11, -5), (-8, -46), (-9.5f, -47), (6, -52), (18, -70), (-18, -142), (18, -142), (-14, -158), (14, -158));
        zone.Barrels.AddRange([zone.Drop(-7, -10), zone.Drop(4, -58), zone.Drop(-6, -68)]);
        zone.AddFoes("land", (FoeKind.Beetle, -5, 0, -12), (FoeKind.Beetle, 6, 0, -14), (FoeKind.Drone, 0, 0, -18));
        zone.AddFoes("rocks", (FoeKind.Grunt, -4, 0, -52), (FoeKind.Grunt, 5, 0, -66), (FoeKind.Drone, 0, 0, -58), (FoeKind.Drone, -9, 0, -68), (FoeKind.Beetle, 8, 0, -50));
        zone.Goals.Add(new(GoalKind.Reach, "Jump over the wide gap", zone.Drop(0, -45), zone.Drop(0, 12), Talk: "moon-start", Radius: 5));
        zone.Goals.Add(new(GoalKind.Cells, "Find the three moon crystals", zone.Cells[0], zone.Drop(0, -43), Opens: "path", Talk: "moon-cells"));
        zone.Goals.Add(new(GoalKind.Reach, "Cross the bridge of light", zone.Drop(0, -118), zone.Drop(0, -76), Talk: "moon-bridge", Radius: 5));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Boingo", zone.Arena, zone.Drop(0, -119), Talk: "moon-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the moon", zone.Arena, zone.Drop(0, -119), Talk: "moon-end", Radius: 3));
        zone.Way = [new(0, 18), new(0, -26), new(0, -44), new(-6, -60), new(0, -60), new(8, -56), new(22, -61), new(0, -62), new(0, -84), new(0, -142)];
        return zone;
    }

    private static float GetMoonGround(float x, float z)
    {
        var edge = 1.4f * MathF.Sin(MathF.Atan2(x, z) * 6);
        var isLand = MathF.Sqrt((x * x) + (z * z)) < 26 + (MathF.Abs(x) > 7 && MathF.Abs(z) > 7 ? edge : 0)
            || MathF.Sqrt((x * x) + ((z + 60) * (z + 60))) < 24 || MathF.Sqrt((x * x) + ((z + 142) * (z + 142))) < 31;
        if (!isLand)
        {
            return float.NegativeInfinity;
        }

        var hills = 0.7f * MathF.Sin((x * 0.14f) + 2) * MathF.Sin((z * 0.12f) + 0.5f);
        var flat = MathF.Min(MathF.Min(Fade(x, z, 0, -25, 5, 13), Fade(x, z, 0, -37, 5, 13)), MathF.Min(Fade(x, z, 0, -83, 5, 13), Fade(x, z, 0, -142, 32, 40)));
        var height = hills * flat;
        foreach (var (centerX, centerZ, radius) in s_craters)
        {
            // digs a bowl with a raised border
            var away = MathF.Sqrt(((x - centerX) * (x - centerX)) + ((z - centerZ) * (z - centerZ))) / radius;
            var border = (away - 1) * 3.2f;
            height += (0.5f * MathF.Exp(-border * border)) - (away < 1 ? 0.24f * radius * (1 - (away * away)) : 0);
        }

        return height;
    }

    /// <summary>
    /// Builds the fun fair in the evening: tents on the grass, a large wheel to ride, a stage in the sky and a rail like a roller coaster.
    /// </summary>
    private static Zone CreateFair()
    {
        var look = new Look(
            new(188, 138, 142), new(62, 58, 108), 60, 270, new(0.6f, 0.55f, 0.58f), new(0.44f, 0.35f, 0.3f), new(-0.55f, -0.55f, -0.4f),
            new(106, 126, 94), new(110, 88, 92), new(236, 178, 104), false, true);
        var zone = new Zone(GetName(10), look, 2, 2.55f)
        {
            Ground = GetFairGround,
            Extent = (new(-36, -274), new(36, 34)),
            Arena = new(0, 4, -240),
            ArenaRadius = 27,
            Weather = Weather.Lanterns,
            Ship = new(-8, GetFairGround(-8, 11), 11)
        };
        var (red, cream, blue, gold) = (new Color(176, 84, 84), new Color(214, 192, 160), new Color(88, 132, 152), new Color(204, 152, 82));
        var (deck, wood) = (new Color(142, 112, 92), new Color(168, 126, 92));
        foreach (var (x, z, size, wall, roof) in new[]
        {
            (-13f, -3f, 5.5f, cream, red), (14f, -9f, 5f, red, cream), (-13f, -17f, 5f, blue, cream), (13f, -19f, 4.6f, cream, gold), (17f, 10f, 5f, gold, blue),
            (-20f, 8f, 4.6f, red, gold)
        })
        {
            zone.AddHouse(zone.Drop(x, z), new(size, 3.2f, size), wall, roof);
        }

        // builds the wheel, whose cabins go from the grass up to the stage
        zone.AddBlock(new(0, 0.3f, -26), new(7, 1.4f, 6), Stuff.Deck, wood);
        AddWheel(zone, new(0, 0.3f, -32), 13, 6, 26);
        zone.AddBlock(new(0, 13, -53), new(34, 5, 36), Stuff.Deck, deck);
        zone.AddBlock(new(-8, 14.6f, -50), new(5, 1.6f, 1.6f), Stuff.Wall, red);
        zone.AddBlock(new(8, 14.6f, -56), new(5, 1.6f, 1.6f), Stuff.Wall, blue);
        zone.AddBlock(new(0, 21, -70.6f), new(34, 8, 0.8f), Stuff.Glow, look.Accent, "stage");
        zone.AddBlock(new(0, 13, -76), new(8, 2, 10), Stuff.Deck, wood);
        zone.Rails.Add(new(
            new(0, 13.7f, -79), new(4, 15, -90), new(24, 23, -108), new(34, 14, -130), new(18, 7, -148), new(-10, 17, -160), new(-28, 21, -176), new(-20, 10, -194),
            new(0, 5.6f, -213)));

        // builds a small wheel in the east, which goes to the treasure
        zone.AddBlock(new(33, 0.3f, 1), new(18, 2, 4), Stuff.Deck, wood);
        AddWheel(zone, new(37, 0.3f, -4), 11, 4, 20);
        zone.AddBlock(new(37, 11, -9), new(7, 2, 4.5f), Stuff.Deck, wood);
        zone.AddBlock(new(46, 12.6f, -12), new(6, 3, 6), Stuff.Deck, deck);
        zone.Treasure = new(46.5f, 12.6f, -12);

        zone.Stalls.AddRange([zone.Drop(8, 9), new(-12, 13, -40)]);
        zone.Stars.AddRange([new(37, 12, -9), zone.Drop(-21, -14, 1), new(14, 14, -67)]);
        zone.AddCrates(0, (6, -14), (7.5f, -15), (-6, -20), (19, -2), (-24, 0), (-18, -240), (18, -240), (-16, -254), (16, -254));
        zone.Crates.AddRange([new(14, 13, -40), new(12.5f, 13, -41), new(-14, 13, -62), new(-13, 13, -63.5f), new(13, 13, -61)]);
        zone.Barrels.AddRange([zone.Drop(-6, -13), zone.Drop(20, -13), new(5, 13, -47), new(-5, 13, -60), new(11, 13, -64)]);
        zone.AddFoes(
            "gallery", (FoeKind.Target, -9, 3, -14), (FoeKind.Target, -5, 5, -18), (FoeKind.Target, -1.5f, 3, -20), (FoeKind.Target, 3, 5.5f, -19),
            (FoeKind.Target, 7, 3.4f, -17), (FoeKind.Target, 9, 6, -12));
        zone.AddFoesAt(
            "stage", (FoeKind.Grunt, -7, 13, -53), (FoeKind.Grunt, 7, 13, -53), (FoeKind.Beetle, -3, 13, -58), (FoeKind.Beetle, 3, 13, -58), (FoeKind.Drone, -10, 13, -58),
            (FoeKind.Drone, 10, 13, -50),
            (FoeKind.Brute, 0, 13, -64));
        zone.Goals.Add(new(GoalKind.Clear, "Shoot the six targets of the gallery", zone.Drop(0, -18, 3), zone.Drop(0, 14), "gallery", Talk: "fair-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Ride the large wheel to the stage", new(0, 13, -40), zone.Drop(0, -14), Talk: "fair-wheel", Radius: 5));
        zone.Goals.Add(new(GoalKind.Clear, "Win back the stage", new(0, 13, -56), new(0, 13, -39), "stage", "stage", "fair-stage"));
        zone.Goals.Add(new(GoalKind.Reach, "Ride the roller coaster", zone.Drop(0, -218), new(0, 13, -66), Radius: 9));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Madame Trumpo", zone.Arena, zone.Drop(0, -217), Talk: "fair-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the fair", zone.Arena, zone.Drop(0, -217), Talk: "fair-end", Radius: 3));
        zone.Way = [new(0, 20), new(0, -26), new(0, -10), new(8, -3), new(22, 1), new(26, 1)];
        // hangs warm lamps over the grass
        foreach (var (x, z) in new[] { (-6f, 4f), (6f, -6f), (-7f, -9f), (10f, 14f), (-14f, 16f), (20f, 3f), (-18f, -8f), (3f, 22f) })
        {
            zone.Lights.Add((zone.Drop(x, z, 3.4f), new Color(150, 108, 58), 7));
        }

        return zone;
    }

    /// <summary>
    /// Builds a wheel of cabins. The first one that comes to the bottom goes to the top.
    /// </summary>
    private static void AddWheel(Zone zone, Vector3 foot, float top, int cabins, float period)
    {
        for (var i = 0; i < cabins; i++)
        {
            zone.Movers.Add(new(foot, foot with { Y = top }, new(4.4f, 4.4f), period, i * MathHelper.TwoPi / cabins, true));
        }
    }

    private static float GetFairGround(float x, float z)
    {
        var edge = 1.2f * MathF.Sin(MathF.Atan2(x, z) * 8);
        if (MathF.Sqrt((x * x) + (z * z)) < 27 + (MathF.Abs(x) > 8 && MathF.Abs(z) > 8 ? edge : 0))
        {
            var hills = 0.5f * MathF.Sin((x * 0.17f) + 1) * MathF.Sin((z * 0.15f) + 1);
            return hills * MathF.Min(Fade(x, z, 0, -25, 6, 13), Fade(x, z, 26, 1, 6, 12));
        }

        return MathF.Sqrt((x * x) + ((z + 240) * (z + 240))) < 31 ? 4 : float.NegativeInfinity;
    }

    /// <summary>
    /// Builds the volcano: black rocks in a lake of lava, with a raft, hot air that rises and a slide into the crater.
    /// </summary>
    private static Zone CreatePeak()
    {
        var look = new Look(
            new(126, 84, 88), new(44, 38, 62), 60, 260, new(0.6f, 0.56f, 0.6f), new(0.46f, 0.36f, 0.3f), new(0.4f, -0.7f, -0.45f),
            new(92, 90, 108), new(74, 68, 86), new(236, 164, 100), false, true);
        var zone = new Zone(GetName(11), look, 2.38f, 3.15f)
        {
            Ground = GetPeakGround,
            Extent = (new(-44, -220), new(44, 34)),
            Arena = new(0, 2, -176),
            ArenaRadius = 24,
            Weather = Weather.Embers,
            Water = new(0, new(226, 122, 62)),
            Ship = new(-8, GetPeakGround(-8, 9), 9)
        };
        var (rock, deck) = (new Color(106, 100, 120), new Color(132, 118, 128));
        zone.Movers.Add(new(new(0, 0.7f, -26), new(0, 0.7f, -43), new(6, 6), 10));
        zone.AddBlock(new(0, 2, -19.7f), new(5, 1, 6), Stuff.Deck, deck);
        zone.AddBlock(new(0, 1.2f, -48.2f), new(5, 1, 3.8f), Stuff.Deck, deck);

        // ends the land with a jetty, which shows where to jump
        zone.AddBlock(new(0, 2.2f, -86.5f), new(5, 1, 7), Stuff.Deck, deck);

        // builds the rim, which only the hot air reaches
        AddWind(zone, 0, -96, 10, 11, 0, 21, 9);
        zone.AddBlock(new(0, 14, -115), new(28, 20, 26), Stuff.Deck, deck);
        zone.AddBlock(new(-7, 15.5f, -112), new(5, 1.5f, 1.4f), Stuff.Wall, rock);
        zone.AddBlock(new(7, 15.5f, -112), new(5, 1.5f, 1.4f), Stuff.Wall, rock);
        zone.AddBlock(new(0, 22, -121.4f), new(28, 8, 0.8f), Stuff.Glow, look.Accent, "rim");
        zone.Rails.Add(new(new(0, 14.7f, -125.5f), new(2, 15.6f, -132), new(13, 12, -140), new(10, 7, -148), new(0, 3.6f, -155)));

        // leaves cold stones in the west, up to the treasure
        zone.AddBlock(new(-28, 3.6f, -66), new(5, 8, 5), Stuff.Rock, rock);
        zone.AddBlock(new(-35, 5.6f, -71), new(4.6f, 10, 4.6f), Stuff.Rock, rock);
        zone.AddBlock(new(-41, 7.6f, -65), new(4.6f, 12, 4.6f), Stuff.Rock, rock);
        zone.AddBlock(new(-38, 9.4f, -57), new(6, 14, 6), Stuff.Rock, rock);
        zone.Treasure = new(-38, 9.4f, -57);

        zone.Stalls.AddRange([zone.Drop(8, 7), new(-10, 14, -106)]);
        zone.Stars.AddRange([zone.Drop(-15, -8, 1), new(-41, 8.6f, -65), zone.Drop(14, -78, 1)]);
        zone.AddCrates(0, (12, -6), (13.5f, -7), (-12, -4), (-13, 14), (-12, -58), (-13, -60), (13, -62), (14, -64), (-16, -170), (16, -170), (-14, -188), (14, -188));
        zone.Crates.AddRange([new(10, 14, -106), new(11.5f, 14, -107), new(-11, 14, -118)]);
        zone.Barrels.AddRange([zone.Drop(6, -60), zone.Drop(-8, -72), zone.Drop(9, -74), new(3, 14, -116), new(-10, 14, -114)]);
        zone.AddFoes("shore", (FoeKind.Beetle, -4, 0, -10), (FoeKind.Beetle, 5, 0, -12));
        zone.AddFoes(
            "forge", (FoeKind.Grunt, -7, 0, -66), (FoeKind.Grunt, 7, 0, -68), (FoeKind.Beetle, -3, 0, -70), (FoeKind.Beetle, 3, 0, -72), (FoeKind.Drone, 0, 0, -66),
            (FoeKind.Brute, 0, 0, -76));
        zone.AddFoesAt("rim", (FoeKind.Brute, -5, 14, -116), (FoeKind.Brute, 5, 14, -116), (FoeKind.Grunt, 0, 14, -118), (FoeKind.Drone, -7, 14, -109),
            (FoeKind.Drone, 7, 14, -109));
        zone.Goals.Add(new(GoalKind.Reach, "Ride the raft over the lava", zone.Drop(0, -54), zone.Drop(0, 12), Talk: "peak-start", Radius: 5));
        zone.Goals.Add(new(GoalKind.Clear, "Clear the old forge", zone.Drop(0, -68), zone.Drop(0, -53), "forge", Talk: "peak-forge"));
        zone.Goals.Add(new(GoalKind.Reach, "Rise in the hot air", new(0, 14, -106), zone.Drop(0, -78), Talk: "peak-air", Radius: 6));
        zone.Goals.Add(new(GoalKind.Clear, "Win the rim", new(0, 14, -112), new(0, 14, -104.5f), "rim", "rim"));
        zone.Goals.Add(new(GoalKind.Reach, "Slide into the crater", zone.Drop(0, -160), new(0, 14, -116), Radius: 9));
        zone.Goals.Add(new(GoalKind.Boss, "Calm Cindertail", zone.Arena, zone.Drop(0, -157), Talk: "peak-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the volcano", zone.Arena, zone.Drop(0, -157), Talk: "peak-end", Radius: 3));
        zone.Way = [new(0, 18), new(0, -22), new(0, -47), new(0, -60), new(-18, -66), new(0, -66), new(0, -90)];
        return zone;
    }

    private static float GetPeakGround(float x, float z)
    {
        var bumps = 0.35f * MathF.Sin(x * 0.3f) * MathF.Sin(z * 0.27f);
        var flat = MathF.Min(Fade(x, z, 0, -176, 26, 34), MathF.Min(Fade(x, z, 0, -22, 5, 12), Fade(x, z, 0, -47, 5, 12)));
        return GetHills(s_lavaRocks, x, z, -6, 6, 10) + (bumps * flat);
    }
}
