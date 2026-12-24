using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Builds the worlds of the tale.
/// The number of a world never changes, because the saved games use it, so the order of the tale is a list of its own.
/// </summary>
public static partial class Chapters
{
    /// <summary>
    /// The number of the world where the tale ends.
    /// </summary>
    public const int Final = 3;

    private static readonly int[] s_order = [0, 1, 9, 4, 5, 2, 10, 6, 7, 11, 8, Final];

    private static readonly Color s_steel = new(92, 98, 118);
    private static readonly Color s_dark = new(62, 62, 82);

    public static int Count => s_order.Length;

    /// <summary>
    /// Gets the numbers of the worlds, in the order of the tale.
    /// </summary>
    public static IReadOnlyList<int> Order => s_order;

    /// <summary>
    /// Gets the place of a world in the tale, from zero.
    /// </summary>
    public static int GetRank(int chapter)
    {
        return Array.IndexOf(s_order, chapter);
    }

    /// <summary>
    /// Gets the world that follows. The first one follows the last one.
    /// </summary>
    public static int GetNext(int chapter)
    {
        return s_order[(GetRank(chapter) + 1) % s_order.Length];
    }

    public static string GetName(int chapter)
    {
        return chapter switch
        {
            0 => "Lantern Yard",
            1 => "Ember Dunes",
            2 => "Halcyon Heights",
            4 => "Palmira Isles",
            5 => "Gullmere Valley",
            6 => "Frostbell",
            7 => "The Tempest Rigs",
            8 => "Murmur Woods",
            9 => "Featherfall",
            10 => "Merryweather Fair",
            11 => "Kettle Peak",
            _ => "The Perfect World"
        };
    }

    /// <summary>
    /// Names the weather of a world, for the map.
    /// </summary>
    public static string GetWeather(int chapter)
    {
        return chapter switch
        {
            0 => "Evening",
            1 => "Dust",
            2 => "Clouds",
            4 => "Sun",
            5 => "Rain",
            6 => "Snow",
            7 => "Storm",
            8 => "Night",
            9 => "Calm, and very light",
            10 => "A warm evening",
            11 => "Embers",
            _ => "None, he forbids it"
        };
    }

    public static Zone Create(int chapter)
    {
        var zone = chapter switch
        {
            0 => CreateYard(),
            1 => CreateDunes(),
            2 => CreateHeights(),
            4 => CreateIsles(),
            5 => CreateValley(),
            6 => CreateFrost(),
            7 => CreateRigs(),
            8 => CreateWoods(),
            9 => CreateMoon(),
            10 => CreateFair(),
            11 => CreatePeak(),
            _ => CreateFoundry()
        };
        zone.Ship = chapter switch
        {
            // leaves the middle of the deck free, where the way goes
            0 => zone.Drop(0, 10, 0.25f) - new Vector3(5.6f, 0, 0),
            1 => zone.Drop(0, 62, 0.25f) + new Vector3(-3.5f, 0, 1.5f),
            2 or 3 => new(-7, 0, 6.5f),
            _ => zone.Ship
        };
        // makes the body and the engines of the ship solid, but lets the hero pass under the end of a wing
        zone.AddBlock(zone.Ship + new Vector3(0.6f, 3.2f, 0), new(6.4f, 3.4f, 2.2f), Stuff.Hidden, Color.White);
        zone.AddBlock(zone.Ship + new Vector3(-1.2f, 2.7f, 0), new(3, 2.9f, 5.8f), Stuff.Hidden, Color.White);
        zone.Quest = Quest.Create(chapter, zone);
        Scenery.Fill(zone, chapter);
        foreach (var stall in zone.Stalls)
        {
            // is as high as the roof, so that nobody walks through the counter or stands on it
            zone.AddBlock(stall + new Vector3(0, 3.16f, 0), new(2.6f, 3.2f, 1.2f), Stuff.Hidden, Color.White);
        }

        zone.Update(0, []);
        return zone;
    }

    private static Zone CreateYard()
    {
        var look = new Look(
            new(150, 116, 128), new(42, 44, 84), 40, 170, new(0.56f, 0.54f, 0.62f), new(0.46f, 0.38f, 0.32f), new(-0.5f, -0.75f, -0.45f),
            new(104, 122, 104), new(92, 82, 96), new(226, 162, 84), false, true);
        var zone = new Zone(GetName(0), look, 1, 1) { Ground = GetYardGround, Extent = (new(-48, -48), new(48, 48)) };
        zone.AddBlock(zone.Drop(0, 10, 0.25f) - new Vector3(3, 0, 0), new(19, 0.6f, 13), Stuff.Deck, s_steel);
        // builds the workshop, a home made of containers
        zone.AddBlock(zone.Drop(-14, 18, 4), new(8, 6, 7), Stuff.Wall, new(150, 96, 74));
        zone.AddBlock(zone.Drop(-14, 18, 6.6f), new(5, 2.6f, 5), Stuff.Wall, new(92, 122, 126));
        zone.AddBlock(zone.Drop(-22, 14, 3), new(7, 5, 6), Stuff.Wall, new(116, 104, 132));
        zone.AddBlock(zone.Drop(20, 16, 2.6f), new(5, 4.5f, 9), Stuff.Wall, new(92, 122, 126));
        zone.AddBlock(zone.Drop(0, -26, 0.9f), new(9, 2, 9), Stuff.Deck, s_steel);
        foreach (var (x, z) in new[] { (-14f, -14f), (13f, -16f), (-17f, -30f), (18f, -28f), (30f, 2f), (-32f, 4f) })
        {
            zone.AddBlock(zone.Drop(x, z, 1.5f), new(3.2f, 3.5f, 2.6f), Stuff.Rock, new(104, 94, 108));
        }

        zone.Stalls.Add(zone.Drop(9, 20));
        zone.AddCrates(0, (14, 4), (15.6f, 5), (17, 3), (15, 1.5f), (18.4f, 5), (-5, 21), (-27, 20), (25, 20), (-20, -22), (22, -18));
        zone.Stars.Add(zone.Drop(-14, 18, 7.8f));
        zone.Stars.Add(zone.Drop(0, -40, 1));

        // leaves broken pieces of the moon beside the edge, up to the first treasure
        zone.AddBlock(new(46, 0.8f, 9), new(4.5f, 3, 4.5f), Stuff.Rock, new(104, 94, 108));
        zone.AddBlock(new(52, 2.6f, 5), new(4, 3, 4), Stuff.Rock, new(104, 94, 108));
        zone.AddBlock(new(58, 4.4f, 0), new(5, 3.5f, 5), Stuff.Rock, new(104, 94, 108));
        zone.Treasure = new(58, 4.4f, 0);
        zone.AddFoes("targets", (FoeKind.Target, -20, 2.2f, 0), (FoeKind.Target, -25, 3, -5), (FoeKind.Target, -18, 2.6f, -7));
        zone.AddFoes(
            "raid", (FoeKind.Grunt, -6, 0, -19), (FoeKind.Grunt, 6, 0, -19), (FoeKind.Grunt, 0, 0, -34), (FoeKind.Beetle, -10, 0, -28), (FoeKind.Beetle, 10, 0, -28),
            (FoeKind.Grunt, 10, 0, -22));
        var (start, ship, hearth) = (zone.Drop(0, 34), zone.Drop(2, 13, 0.3f), zone.Drop(0, -26, 1));
        zone.Goals.Add(new(GoalKind.Reach, "Meet Dot at the ship", ship, start, Talk: "yard-start"));
        zone.Goals.Add(new(GoalKind.Smash, "Break five crates with the hammer", zone.Drop(16, 3.4f), ship, Talk: "yard-crates"));
        zone.Goals.Add(new(GoalKind.Clear, "Shoot the three targets", zone.Drop(-20, -4, 2), ship, "targets", Talk: "yard-shoot"));
        zone.Goals.Add(new(GoalKind.Clear, "Save the hearth from the thieves", hearth, zone.Drop(0, 0), "raid", Talk: "yard-raid"));
        zone.Goals.Add(new(GoalKind.Reach, "Go to the ship and leave", ship, zone.Drop(0, -14), Talk: "yard-leave"));
        zone.Way = [new(0, 36), new(1, 13), new(16, 3), new(38, 8), new(44, 9), new(16, 3), new(1, 10), new(0, 0), new(-20, -4), new(0, 0), new(0, -40)];
        return zone;
    }

    private static float GetYardGround(float x, float z)
    {
        var distance = MathF.Sqrt((x * x) + (z * z));
        if (distance > 44 + (2 * MathF.Sin(MathF.Atan2(z, x) * 5)))
        {
            return float.NegativeInfinity;
        }

        var hills = (1.1f * MathF.Sin(x * 0.12f) * MathF.Cos(z * 0.1f)) + (0.5f * MathF.Sin((x * 0.23f) + (z * 0.17f)));
        var flat = MathF.Min(Fade(x, z, 0, 10, 10, 18), Fade(x, z, 0, -26, 9, 17));
        return hills * flat;
    }

    private static Zone CreateDunes()
    {
        var look = new Look(
            new(214, 172, 132), new(104, 128, 158), 60, 260, new(0.6f, 0.56f, 0.54f), new(0.5f, 0.42f, 0.3f), new(0.55f, -0.65f, -0.4f),
            new(196, 154, 108), new(150, 98, 78), new(96, 176, 172), false, false);
        var zone = new Zone(GetName(1), look, 1.3f, 1.5f)
        {
            Ground = GetDunesGround,
            Extent = (new(-98, -186), new(98, 96)),
            Arena = new(0, 0, -140),
            ArenaRadius = 29
        };
        var rock = new Color(164, 106, 82);
        zone.AddBlock(zone.Drop(0, 62, 0.25f), new(14, 0.6f, 14), Stuff.Deck, s_steel);

        // builds the camp of the soldiers, with a cell on its tower
        zone.AddBlock(zone.Drop(-54, 6, 3), new(9, 5, 9), Stuff.Deck, s_steel);
        zone.AddBlock(zone.Drop(-47, 6, 1.5f), new(5, 3, 5), Stuff.Deck, s_dark);
        zone.AddBlock(zone.Drop(-38, 14, 1.4f), new(1.2f, 3, 7), Stuff.Wall, s_dark);
        zone.AddBlock(zone.Drop(-40, -4, 1.4f), new(1.2f, 3, 7), Stuff.Wall, s_dark);
        zone.AddBlock(zone.Drop(-60, 18, 4), new(6, 6, 5), Stuff.Wall, new(122, 82, 86));

        // builds the den of the beetles, a ring of rocks
        for (var i = 0; i < 9; i++)
        {
            var angle = 0.9f + (i * 0.58f);
            zone.AddBlock(zone.Drop(52 + (15 * MathF.Sin(angle)), 14 + (15 * MathF.Cos(angle)), 3 + (i % 3)), new(5.5f, 7, 5.5f), Stuff.Rock, rock);
        }

        zone.AddBlock(zone.Drop(54, 14, 1.2f), new(5, 2.5f, 5), Stuff.Rock, rock);

        // builds the way up to the old antenna
        zone.AddBlock(new(8, 2, -30), new(7, 5, 7), Stuff.Rock, rock);
        zone.AddBlock(new(15, 4, -36), new(6, 7, 6), Stuff.Rock, rock);
        zone.AddBlock(new(9, 6.2f, -43), new(6, 9, 6), Stuff.Rock, rock);
        zone.AddBlock(new(0, 8.3f, -47), new(6, 11, 6), Stuff.Rock, rock);
        zone.AddBlock(new(6, 10.2f, -56), new(12, 13, 10), Stuff.Rock, rock);
        zone.AddBlock(new(0, 13, -94), new(40, 20, 3), Stuff.Glow, look.Accent, "canyon");
        foreach (var (x, z, size) in new[] { (-24f, 40f, 5f), (26f, 44f, 6f), (-60f, -30f, 7f), (58f, -26f, 6f), (-20f, -20f, 5f), (34f, -48f, 7f), (-36f, -56f, 6f), (28f, 2f, 4f), (-72f, 44f, 6f) })
        {
            zone.AddBlock(zone.Drop(x, z, size * 0.7f), new(size, size * 1.4f, size * 0.9f), Stuff.Rock, rock);
        }

        // hides the treasure on top of the red stairs, away from the antenna
        var foot = zone.GetGround(50, -42);
        zone.AddBlock(new(50, foot + 2, -42), new(5, 5, 5), Stuff.Rock, rock);
        zone.AddBlock(new(56, foot + 4, -48), new(4.5f, 7, 4.5f), Stuff.Rock, rock);
        zone.AddBlock(new(50, foot + 6, -54), new(4.5f, 9, 4.5f), Stuff.Rock, rock);
        zone.AddBlock(new(43, foot + 8, -58), new(5.5f, 11, 5.5f), Stuff.Rock, rock);
        zone.Treasure = new(43, foot + 8, -58);

        zone.Stalls.Add(zone.Drop(10, 58));
        zone.Stalls.Add(zone.Drop(-10, -70));
        zone.Cells.AddRange([zone.Drop(-54, 6, 4), zone.Drop(54, 14, 2.2f), new(6, 11.2f, -56)]);
        zone.Stars.AddRange([zone.Drop(-60, 18, 5), zone.Drop(-76, -36, 1), zone.Drop(74, 40, 1)]);
        zone.AddCrates(
            0, (-6, 50), (-8, 49), (12, 34), (13.5f, 35), (-42, 20), (-44, 21), (-50, -4), (-62, 8), (-63, 10), (44, 32), (60, 18), (59, 20), (47, 6), (-18, -28),
            (24, -30), (26, -31), (12, -66), (13.5f, -67), (-58, -36), (62, -32), (-4, -76), (4, -76), (-14, -126), (14, -126), (-20, -150), (20, -150));
        zone.Barrels.AddRange([zone.Drop(-44, 12), zone.Drop(-46, -2), zone.Drop(-56, 14), zone.Drop(44, 20), zone.Drop(-16, -60), zone.Drop(20, -20)]);
        zone.AddFoes("dunes", (FoeKind.Beetle, -4, 0, 28), (FoeKind.Beetle, 6, 0, 26), (FoeKind.Grunt, 0, 0, 4), (FoeKind.Grunt, 10, 0, 2), (FoeKind.Grunt, -12, 0, -48), (FoeKind.Drone, -4, 0, -60), (FoeKind.Beetle, -24, 0, -40), (FoeKind.Beetle, -26, 0, -44));
        zone.AddFoes("camp", (FoeKind.Grunt, -44, 0, 8), (FoeKind.Grunt, -44, 0, 2), (FoeKind.Grunt, -54, 3.1f, 8), (FoeKind.Brute, -50, 0, 14), (FoeKind.Drone, -52, 0, -4));
        zone.AddFoes("den", (FoeKind.Beetle, 46, 0, 10), (FoeKind.Beetle, 50, 0, 20), (FoeKind.Beetle, 56, 0, 8), (FoeKind.Beetle, 60, 0, 15), (FoeKind.Beetle, 52, 0, 6));
        zone.AddFoes("antenna", (FoeKind.Drone, 14, 5, -40), (FoeKind.Drone, 2, 9, -50), (FoeKind.Drone, 8, 11, -60));
        var (start, gate) = (zone.Drop(0, 56, 0.3f), zone.Drop(0, -80));
        zone.Goals.Add(new(GoalKind.Reach, "Look over the dunes", zone.Drop(0, 36), start, Talk: "dunes-start", Radius: 6));
        zone.Goals.Add(new(GoalKind.Cells, "Find the three power cells", zone.Cells[0], zone.Drop(0, 38), Opens: "canyon", Talk: "dunes-cells"));
        zone.Goals.Add(new(GoalKind.Reach, "Go through the canyon", zone.Drop(0, -104), gate, Talk: "dunes-gate", Radius: 6));
        zone.Goals.Add(new(GoalKind.Boss, "Stop Old Sawtooth", zone.Drop(0, -140), zone.Drop(0, -106), Talk: "dunes-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the dunes", zone.Drop(0, -140), zone.Drop(0, -116), Talk: "dunes-end", Radius: 3));
        zone.Way =
        [
            new(0, 62), new(0, 30), new(-34, 6), new(-54, 6), new(-30, 5), new(0, 20), new(14, 20), new(38, 33), new(54, 32), new(54, 14), new(54, 32), new(38, 30), new(14, 16), new(4, -20), new(8, -30),
            new(15, -36), new(9, -43), new(0, -47), new(6, -56), new(8, -30), new(44, -36), new(56, -48), new(43, -58), new(8, -28), new(-8, -34), new(-8, -62), new(0, -80), new(0, -140)
        ];
        return zone;
    }

    private static float GetDunesGround(float x, float z)
    {
        // measures how far a place is from the open land, the canyon and the arena, so that the cliffs follow them
        var land = MathF.Sqrt((x * x) + (z * z)) - 80;
        var canyon = MathF.Max(MathF.Abs(x) - 8, MathF.Abs(z + 95) - 24);
        var arena = MathF.Sqrt((x * x) + ((z + 140) * (z + 140))) - 31;
        var outside = MathF.Max(0, MathF.Min(land, MathF.Min(canyon, arena)));
        var dunes = (1.5f * MathF.Sin((x * 0.075f) + (0.8f * MathF.Sin(z * 0.05f)))) + (0.9f * MathF.Sin((z * 0.11f) + (x * 0.03f)));
        var flat = MathF.Min(
            MathF.Min(Fade(x, z, 0, 62, 10, 22), Fade(x, z, 0, -140, 34, 60)),
            MathF.Min(MathF.Min(Fade(x, z, -50, 6, 14, 26), Fade(x, z, 52, 14, 14, 26)), Fade(x, z, 7, -42, 18, 30)));
        var cliff = MathF.Min(15 + (2 * MathF.Sin((x + z) * 0.21f)), outside * 2.4f);
        return (dunes * flat) + cliff;
    }

    private static Zone CreateHeights()
    {
        var look = new Look(
            new(196, 148, 150), new(76, 88, 142), 70, 300, new(0.58f, 0.55f, 0.62f), new(0.5f, 0.4f, 0.34f), new(-0.5f, -0.6f, 0.45f),
            Color.White, Color.White, new(232, 160, 110), true, true);
        var zone = new Zone(GetName(2), look, 1.9f, 2.4f) { Arena = new(0, 12, -420), ArenaRadius = 25 };
        var (deck, wall) = (new Color(142, 138, 158), new Color(108, 104, 138));
        zone.AddBlock(new(0, 0, 0), new(24, 4, 24), Stuff.Deck, deck);
        zone.AddBlock(new(0, 0, -19), new(5, 1, 14), Stuff.Deck, deck);
        zone.AddBlock(new(0, 1, -36), new(22, 4, 20), Stuff.Deck, deck);
        zone.AddBlock(new(-5, 2.4f, -35), new(4, 1.4f, 1.2f), Stuff.Wall, wall);
        zone.AddBlock(new(6, 2.4f, -39), new(4, 1.4f, 1.2f), Stuff.Wall, wall);
        zone.AddBlock(new(20, 3, -36), new(8, 3, 8), Stuff.Deck, wall);
        zone.Movers.Add(new(new(0, 1, -50.5f), new(0, 5, -61.5f), new(5.5f, 5.5f), 9));
        zone.AddBlock(new(0, 5, -76), new(22, 4, 20), Stuff.Deck, deck);
        zone.AddBlock(new(-7, 8, -80), new(5, 3, 5), Stuff.Wall, wall);
        zone.Rails.Add(new(new(7, 5.7f, -78), new(8, 6.4f, -88), new(20, 9, -112), new(38, 8, -142), new(28, 13, -174), new(6, 14, -198), new(0, 13.4f, -209)));
        zone.AddBlock(new(0, 12, -222), new(36, 5, 32), Stuff.Deck, deck);
        zone.AddBlock(new(-8, 13.5f, -224), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(8, 13.5f, -224), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 13.5f, -231), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 20, -238.5f), new(8, 8, 0.8f), Stuff.Glow, look.Accent, "plaza");
        zone.AddBlock(new(0, 12, -246), new(5, 1, 16), Stuff.Deck, deck);
        zone.AddBlock(new(0, 13.6f, -258), new(8, 3, 8), Stuff.Deck, wall);
        zone.AddBlock(new(7, 16, -266), new(6, 3, 6), Stuff.Deck, wall);
        zone.AddBlock(new(0, 18.4f, -273), new(6, 3, 6), Stuff.Deck, wall);
        zone.AddBlock(new(-7, 20.8f, -280), new(6, 3, 6), Stuff.Deck, wall);
        zone.AddBlock(new(0, 23, -294), new(22, 5, 20), Stuff.Deck, deck);
        zone.AddBlock(new(18, 25, -292), new(6, 3, 6), Stuff.Deck, wall);
        zone.AddBlock(new(0, 30, -304.5f), new(24, 7, 0.8f), Stuff.Glow, look.Accent, "signal");
        zone.AddBlock(new(0, 23, -309), new(10, 2, 8), Stuff.Deck, deck);
        zone.Rails.Add(new(new(0, 23.7f, -308), new(-4, 24.4f, -318), new(-22, 25, -340), new(-10, 20, -364), new(10, 16, -384), new(0, 13.6f, -399)));
        zone.AddBlock(new(0, 12, -420), new(54, 6, 52), Stuff.Deck, deck);
        zone.AddBlock(new(-23.5f, 13.6f, -218), new(5, 3, 5), Stuff.Deck, wall);
        zone.AddBlock(new(-31, 15.4f, -223), new(4.5f, 3, 4.5f), Stuff.Deck, wall);
        zone.AddBlock(new(-38, 17.2f, -218), new(6, 3, 6), Stuff.Deck, wall);
        zone.Treasure = new(-38, 17.2f, -218);
        zone.Stalls.AddRange([new(8, 0, 4), new(-13, 12, -212), new(8, 23, -288)]);
        zone.Stars.AddRange([new(20, 4, -36), new(-7, 9, -80), new(18, 26, -292)]);
        zone.AddCrates(1, (-9, -29), (-7.5f, -28.5f), (9, -43), (18, -34), (22, -38));
        zone.AddCrates(0, (-8, -8), (-9, -9.5f), (9, -8));
        zone.AddCrates(5, (-9, -69), (9, -70), (0, -83));
        zone.AddCrates(12, (-15, -232), (-14, -234), (15, -232), (14, -234), (14, -210), (-20, -400), (20, -400), (-22, -440), (22, -440), (-22, -402), (22, -402));
        zone.AddCrates(23, (-9, -300), (-8, -301.5f), (-9, -287));
        // moves up the crates of the small island, which is higher than the deck beside it
        zone.Crates[3] = new(18, 3, -34);
        zone.Crates[4] = new(22, 3, -38);
        zone.Barrels.AddRange([new(3, 1, -32), new(-8, 1, -42), new(6, 12, -219), new(-5, 12, -233), new(11, 12, -229), new(4, 23, -298)]);
        zone.AddFoes("deck", (FoeKind.Grunt, -5, 1, -39), (FoeKind.Grunt, 6, 1, -42), (FoeKind.Grunt, 0, 1, -43), (FoeKind.Drone, 0, 1, -38));
        zone.AddFoes("landing", (FoeKind.Drone, -4, 5, -76), (FoeKind.Drone, 4, 5, -80), (FoeKind.Grunt, 0, 5, -82));
        zone.AddFoes("plaza", (FoeKind.Grunt, -8, 12, -227), (FoeKind.Grunt, 8, 12, -227), (FoeKind.Grunt, 0, 12, -234), (FoeKind.Brute, 4, 12, -230), (FoeKind.Drone, -10, 12, -220), (FoeKind.Drone, 10, 12, -220), (FoeKind.Beetle, -12, 12, -232), (FoeKind.Beetle, 12, 12, -232));
        zone.AddFoes("signal", (FoeKind.Beetle, -6, 23, -298), (FoeKind.Beetle, 6, 23, -298), (FoeKind.Drone, 0, 23, -300), (FoeKind.Drone, -6, 23, -292), (FoeKind.Brute, 0, 23, -298));
        zone.Goals.Add(new(GoalKind.Clear, "Clear the first deck", new(0, 1, -38), new(0, 0, 6), "deck", Talk: "heights-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Cross to the next deck", new(0, 5, -74), new(0, 1, -40), Talk: "heights-lift", Radius: 7));
        zone.Goals.Add(new(GoalKind.Reach, "Jump on the rail and ride it", new(0, 12, -214), new(2, 5, -72), Talk: "heights-rail", Radius: 9));
        zone.Goals.Add(new(GoalKind.Clear, "Win the plaza", new(0, 12, -226), new(0, 12, -211), "plaza", "plaza"));
        zone.Goals.Add(new(GoalKind.Reach, "Climb to the signal tower", new(0, 23, -290), new(0, 12, -234), Talk: "heights-climb", Radius: 6));
        zone.Goals.Add(new(GoalKind.Clear, "Clear the signal tower", new(0, 23, -296), new(-3, 23, -287), "signal", "signal"));
        zone.Goals.Add(new(GoalKind.Reach, "Ride the last rail", new(0, 12, -406), new(0, 23, -300), Radius: 12));
        zone.Goals.Add(new(GoalKind.Boss, "Bring down the Auditor", new(0, 12, -420), new(0, 12, -404), Talk: "heights-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the hearth of the heights", new(0, 12, -420), new(0, 12, -404), Talk: "heights-end", Radius: 3));
        AddSkyline(zone, 11, 460, 2);
        return zone;
    }

    private static Zone CreateFoundry()
    {
        var look = new Look(
            new(94, 72, 96), new(26, 24, 46), 40, 210, new(0.6f, 0.55f, 0.62f), new(0.42f, 0.34f, 0.32f), new(0.3f, -0.8f, -0.4f),
            Color.White, Color.White, new(120, 208, 150), true, true);
        var zone = new Zone(GetName(3), look, 2.6f, 3.6f) { Arena = new(0, 21, -298), ArenaRadius = 27 };
        var (deck, wall) = (new Color(104, 98, 118), new Color(132, 92, 92));
        zone.AddBlock(new(0, 0, 0), new(24, 5, 24), Stuff.Deck, deck);
        zone.Movers.Add(new(new(-5, 0, -15.6f), new(5, 0, -15.6f), new(5.5f, 5), 7));
        zone.Movers.Add(new(new(5, 0.5f, -22.4f), new(-5, 0.5f, -22.4f), new(5.5f, 5), 7));
        zone.AddBlock(new(0, 1, -38), new(26, 5, 22), Stuff.Deck, deck);
        zone.AddBlock(new(-6, 2.5f, -40), new(4, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(6, 2.5f, -40), new(4, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 9, -49.4f), new(26, 8, 0.8f), Stuff.Glow, look.Accent, "line");
        zone.AddBlock(new(0, 1, -62), new(12, 4, 26), Stuff.Deck, deck);
        zone.AddBlock(new(-14, 3, -62), new(6, 4, 8), Stuff.Deck, wall);
        zone.Movers.Add(new(new(0, 1, -78.4f), new(0, 9, -78.4f), new(6, 5.6f), 8));
        zone.AddBlock(new(0, 9, -96), new(28, 6, 28), Stuff.Deck, deck);
        zone.AddBlock(new(-7, 10.5f, -96), new(1.4f, 1.5f, 5), Stuff.Wall, wall);
        zone.AddBlock(new(7, 10.5f, -96), new(1.4f, 1.5f, 5), Stuff.Wall, wall);
        zone.AddBlock(new(0, 10.5f, -102), new(5, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 17, -110.4f), new(28, 8, 0.8f), Stuff.Glow, look.Accent, "guard");
        zone.AddBlock(new(0, 9, -115), new(14, 3, 9), Stuff.Deck, deck);
        zone.AddBlock(new(12, 11.5f, -119), new(5, 3, 5), Stuff.Deck, wall);
        zone.Rails.Add(new(new(0, 9.7f, -114), new(2, 10.6f, -124), new(20, 14, -146), new(32, 19, -172), new(16, 25, -204), new(0, 24, -224), new(0, 22.6f, -236)));
        zone.AddBlock(new(0, 21, -244), new(28, 6, 24), Stuff.Deck, deck);
        zone.AddBlock(new(-7, 22.5f, -246), new(4, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(7, 22.5f, -246), new(4, 1.5f, 1.4f), Stuff.Wall, wall);
        zone.AddBlock(new(0, 30, -256.4f), new(28, 9, 0.8f), Stuff.Glow, look.Accent, "core");
        zone.AddBlock(new(0, 21, -263), new(7, 2, 14), Stuff.Deck, deck);
        zone.AddBlock(new(0, 21, -298), new(58, 8, 56), Stuff.Deck, deck);
        zone.AddBlock(new(-19.5f, 10.6f, -92), new(5, 3, 5), Stuff.Deck, wall);
        zone.AddBlock(new(-27, 12.4f, -97), new(4.5f, 3, 4.5f), Stuff.Deck, wall);
        zone.AddBlock(new(-34, 14.2f, -92), new(6, 3, 6), Stuff.Deck, wall);
        zone.Treasure = new(-34, 14.2f, -92);
        zone.Stalls.AddRange([new(8, 0, 4), new(-10, 9, -86), new(-10, 21, -237)]);
        zone.Stars.AddRange([new(-14, 4, -62), new(12, 12.5f, -119), new(12, 22, -254)]);
        zone.AddCrates(0, (-8, -7), (-9, -8.5f), (9, -7), (8, -8.5f));
        zone.AddCrates(1, (-11, -30), (11, -30), (11, -46), (-11, -46), (4.6f, -52), (-4.6f, -60), (4.6f, -72));
        zone.AddCrates(9, (12, -85), (11, -86.5f), (12, -107), (-12, -107), (-5, -117));
        zone.AddCrates(21, (12, -235), (11, -236.5f), (-12, -253), (12, -251), (-25, -274), (25, -274), (-26, -276), (26, -276), (-25, -322), (25, -322), (-26, -320), (26, -320));
        zone.Barrels.AddRange([new(4, 1, -35), new(-3, 1, -44), new(-3, 1, -57), new(3, 1, -66), new(10, 9, -98), new(-4, 9, -106), new(4, 21, -248), new(-10, 21, -249)]);
        zone.AddFoes("line", (FoeKind.Grunt, -6, 1, -43), (FoeKind.Grunt, 6, 1, -43), (FoeKind.Grunt, 0, 1, -46), (FoeKind.Brute, 0, 1, -42), (FoeKind.Drone, 5, 1, -38));
        zone.AddFoes("belt", (FoeKind.Beetle, -3, 1, -62), (FoeKind.Beetle, 3, 1, -64), (FoeKind.Beetle, 0, 1, -68), (FoeKind.Beetle, -2, 1, -72));
        zone.AddFoes("guard", (FoeKind.Brute, -5, 9, -100), (FoeKind.Brute, 5, 9, -100), (FoeKind.Grunt, -10, 9, -104), (FoeKind.Grunt, 10, 9, -104), (FoeKind.Drone, 0, 9, -98), (FoeKind.Drone, 8, 9, -92), (FoeKind.Grunt, 0, 9, -106));
        zone.AddFoes("rail", (FoeKind.Drone, 26, 17, -160), (FoeKind.Drone, 26, 22, -186));
        zone.AddFoes("core", (FoeKind.Beetle, -8, 21, -250), (FoeKind.Beetle, 8, 21, -250), (FoeKind.Grunt, -9, 21, -252), (FoeKind.Grunt, 9, 21, -252), (FoeKind.Brute, 0, 21, -250), (FoeKind.Drone, -4, 21, -246), (FoeKind.Drone, 4, 21, -246), (FoeKind.Grunt, 0, 21, -254));
        zone.Goals.Add(new(GoalKind.Clear, "Stop the line of robots", new(0, 1, -40), new(0, 0, 6), "line", "line", "foundry-start"));
        zone.Goals.Add(new(GoalKind.Reach, "Take the lift", new(0, 9, -88), new(0, 1, -52), Radius: 6));
        zone.Goals.Add(new(GoalKind.Clear, "Beat the guard", new(0, 9, -98), new(0, 9, -85), "guard", "guard", "foundry-guard"));
        zone.Goals.Add(new(GoalKind.Reach, "Ride to the core", new(0, 21, -238), new(0, 9, -106), Radius: 9));
        zone.Goals.Add(new(GoalKind.Clear, "Open the way to the core", new(0, 21, -248), new(0, 21, -236), "core", "core", "foundry-core"));
        zone.Goals.Add(new(GoalKind.Reach, "Enter the core", new(0, 21, -276), new(0, 21, -250), Radius: 7));
        zone.Goals.Add(new(GoalKind.Boss, "End the plan of Magnate Grasp", new(0, 21, -298), new(0, 21, -276), Talk: "foundry-boss"));
        zone.Goals.Add(new(GoalKind.Reach, "Set the hearths free", new(0, 21, -298), new(0, 21, -280), Talk: "foundry-end", Radius: 3));
        AddSkyline(zone, 23, 340, 1);
        return zone;
    }

    private static void AddSkyline(Zone zone, int seed, float length, int kind)
    {
        var random = new Random(seed);
        for (var i = 0; i < 44; i++)
        {
            var side = i % 2 == 0 ? 1 : -1;
            var place = new Vector3(side * (62 + (random.NextSingle() * 90)), -46 - (random.NextSingle() * 14), 30 - (i * length / 44) - (random.NextSingle() * 10));
            zone.Sights.Add((place, 40 + (random.NextSingle() * 60), kind));
        }
    }

    private static float Fade(float x, float z, float centerX, float centerZ, float near, float far)
    {
        var distance = MathF.Sqrt(((x - centerX) * (x - centerX)) + ((z - centerZ) * (z - centerZ)));
        return MathHelper.SmoothStep(0, 1, MathHelper.Clamp((distance - near) / (far - near), 0, 1));
    }
}
