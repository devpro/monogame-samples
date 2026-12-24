using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The Vale: a village, a pond, a tower, a wood, and the graves behind the ridge.
/// </summary>
public sealed class Valley : Land
{
    private readonly bool _isFeast;

    public Valley(bool isFeast = false)
    {
        _isFeast = isFeast;
        // always grows the same trees, because the player learns the way
        var random = new Random(11);
        AddVillage();
        AddPond();
        AddTower();
        AddWood();
        AddGraveyard(random);
        AddTrees(random);
        AddMountains(random);
        if (isFeast)
        {
            AddFeast();
        }

        Close();
    }

    public static Vector2 Well { get; } = new(0, 52);

    public static Vector2 Choir { get; } = new(-24, -42);

    public override LandKind Kind => _isFeast ? LandKind.Feast : LandKind.Vale;

    public override Vector2 Start => new(0, 61);

    public override Vector2 Square => Well;

    public override Vector2 Lake => new(56, 6);

    public override Vector2 Gate => new(8, RidgeY);

    public override Vector2 Arena => new(8, -106);

    public override FighterKind BossKind => FighterKind.Choirmaster;

    public override IReadOnlyList<Landmark> Marks => _isFeast ? Landmarks.OfFeast : Landmarks.OfValley;

    public override IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Hearthmere, "Hearthmere", new Vector2(0, 54), 25),
        new(Place.Millpond, "The Millpond", new Vector2(46, 8), 25),
        new(Place.Watchtower, "The Fallen Watchtower", new Vector2(-56, 10), 17),
        new(Place.MurmurWood, "Murmur Wood", new Vector2(-10, -42), 29),
        new(Place.Stillgrave, "Stillgrave", new Vector2(8, -103), 24)
    ];

    public override IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 62), new(0, 46), new(-2, 30), new(2, 10), new(-1, -8), new(-6, -26), new(-2, -46), new(5, -62), new(8, -78), new(8, -106)],
        [new(-1, 26), new(14, 20), new(26, 14), new(35, 8)],
        [new(1, 14), new(-16, 17), new(-34, 13), new(-50, 9)],
        [new(-5, -34), new(-14, -40), new(-22, -42)]
    ];

    public override IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; } =
    [
        (FighterKind.Minion, 1, 19), (FighterKind.Minion, -3, -7), (FighterKind.Minion, 3, -11),
        (FighterKind.Minion, 31, 1), (FighterKind.Minion, 41, -7), (FighterKind.Rogue, 33, -4), (FighterKind.Warrior, 69, 24),
        (FighterKind.Minion, 63, 32),
        (FighterKind.Minion, -47, 6), (FighterKind.Minion, -50, 13), (FighterKind.Rogue, -53, 7), (FighterKind.Warrior, -58, 10),
        (FighterKind.Mage, -60, 14),
        (FighterKind.Rogue, -8, -36), (FighterKind.Minion, -3, -41), (FighterKind.Minion, -17, -40), (FighterKind.Minion, -27, -46),
        (FighterKind.Warrior, -26, -39), (FighterKind.Mage, -30, -43), (FighterKind.Rogue, 21, -35), (FighterKind.Rogue, 26, -41),
        (FighterKind.Mage, 19, -42), (FighterKind.Warrior, 3, -54), (FighterKind.Minion, 7, -53), (FighterKind.Minion, -42, -56),
        (FighterKind.Rogue, -46, -49),
        (FighterKind.Warrior, -21, -109), (FighterKind.Mage, -26, -107), (FighterKind.Rogue, -18, -114), (FighterKind.Minion, -28, -113),
        (FighterKind.Warrior, 33, -99), (FighterKind.Rogue, 36, -93), (FighterKind.Mage, 38, -98)
    ];

    public override float GetHeight(Vector2 point)
    {
        var flat = 1f;
        foreach (var (center, radius) in new[] { (new Vector2(0, 54), 20f), (Arena, 19f), (Choir, 8f) })
        {
            flat *= Smooth((Vector2.Distance(point, center) - radius) / 12);
        }

        var height = ((Noise(point / 26) * 3.2f) - 1.2f) * flat;
        height += Noise((point / 9) + new Vector2(40, 7)) * 0.7f * flat;
        height += 6.5f * (1 - Smooth((Vector2.Distance(point, new Vector2(-56, 10)) - 9) / 20));
        var lake = Vector2.Distance(point, Lake);
        height = MathHelper.Lerp(-3.4f, height, Smooth((lake - LakeRadius + 7) / 8));
        // raises the wall of rock between the wood and the graves, with a pass for the path
        var ridge = MathF.Exp(-MathF.Pow((point.Y - RidgeY) / 5, 2)) * Smooth((MathF.Abs(point.X - Gate.X) - 2.5f) / 7);
        height += ridge * (9 + (3 * Noise(point / 6)));
        var border = GetBorder(point);
        return height + (MathF.Max(0, border - 0.8f) * 62) + (border > 0.85f ? Noise(point / 7) * (border - 0.85f) * 40 : 0);
    }

    public override float GetDanger(Vector2 place)
    {
        return place.Y < RidgeY ? 1.5f : place.Y < -12 ? 1.2f : 1;
    }

    public override Look GetLook(Vector2 place, Chapter chapter, int count)
    {
        if (_isFeast)
        {
            return Look.Feast;
        }

        if (chapter >= Chapter.TheWayHome)
        {
            // clears the sky of the whole valley, and most of all the one of the graves
            return Look.Home;
        }

        return place.Y < RidgeY + 4 ? Look.Graves
            : place.Y < -14 ? Look.Wood
            : Vector2.Distance(place, Lake) < 34 ? Look.Pond
            : place.X < -34 ? Look.Tower : Look.Fields;
    }

    public override Color GetGroundColor(Vector2 place)
    {
        var height = GetHeight(place);
        var noise = Noise(place / 5);
        var meadow = Vector3.Lerp(new Vector3(0.36f, 0.47f, 0.24f), new Vector3(0.45f, 0.53f, 0.28f), noise);
        var leaves = Vector3.Lerp(new Vector3(0.5f, 0.38f, 0.2f), new Vector3(0.6f, 0.45f, 0.22f), noise);
        var ashes = Vector3.Lerp(new Vector3(0.33f, 0.34f, 0.31f), new Vector3(0.4f, 0.39f, 0.35f), noise);
        var color = Vector3.Lerp(meadow, leaves, Smooth((-place.Y - 8) / 16) * (1 - (0.4f * Noise(place / 11))));
        color = Vector3.Lerp(color, ashes, Smooth((RidgeY + 5 - place.Y) / 10));
        var square = 1 - Smooth((Vector2.Distance(place, Well) - 5.5f) / 3);
        var path = MathF.Max(square, 1 - Smooth((GetPathDistance(place) - 1.1f) / 1.3f));
        color = Vector3.Lerp(color, new Vector3(0.6f, 0.51f, 0.38f) * (0.9f + (0.15f * noise)), path * 0.85f);
        color = Vector3.Lerp(color, new Vector3(0.62f, 0.56f, 0.42f), 1 - Smooth((height - WaterLevel - 0.15f) / 0.9f));
        // shows the bare rock where it is steep
        return new Color(Vector3.Lerp(color, new Vector3(0.45f, 0.43f, 0.42f), Smooth((height - 7.5f) / 5)));
    }

    private void AddVillage()
    {
        // makes the houses much larger, because the pack is made for a map seen from above
        Add("medieval/building_well_blue", Well.X, Well.Y, 0, 4.2f, 1.7f);
        Add("medieval/building_tavern_blue", -15, 47, 90, 6.5f, 4.2f);
        Add("medieval/building_blacksmith_blue", 15, 45, -90, 6, 3.8f);
        Add("medieval/building_home_A_blue", -13, 62, 110, 6.5f, 3);
        Add("medieval/building_home_B_blue", 13, 61, -110, 6.2f, 3.1f);
        Add("medieval/building_church_blue", 0, 76, 180, 7, 4);
        Add("medieval/building_market_blue", -7, 37, 60, 4.2f, 3);
        Add("medieval/building_home_B_blue", 21, 53, -90, 6, 3);
        Add("medieval/building_windmill_blue", 24, 36, -120, 7, 3.6f);
        Add("medieval/building_grain", 30, 46, 0, 5);
        Add("medieval/building_home_A_blue", -23, 55, 90, 6, 2.8f);
        foreach (var (x, y) in new[] { (-9f, 45.5f), (11.5f, 50f), (-9.8f, 43.8f), (11f, 38f) })
        {
            Add("medieval/barrel", x, y, x * 40, 5.5f, 0.6f);
        }

        Add("medieval/crate_A_big", -10.5f, 41, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_small", -11.4f, 42.6f, 50, 5.5f, 0.5f);
        Add("medieval/sack", 11, 41.4f, 0, 5.5f, 0.5f);
        Add("medieval/weaponrack", 9.6f, 43.4f, -90, 5.5f, 0.7f);
        Add("medieval/wheelbarrow", 25, 43, 30, 5, 0.8f);
        Add("halloween/bench", -4.4f, 55, 60, 1, 0.8f);
        Add("halloween/bench", 4.4f, 55, -60, 1, 0.8f);
        Add("halloween/post_lantern", 3.4f, 33, 180, 1, 0.3f);
        Add("halloween/post_lantern", -5, 66, 90, 1, 0.3f);
        Add("halloween/post_lantern", 7, 47, 200, 1, 0.3f);
        Add("halloween/pumpkin_orange_small", 26, 50, 0, 1, 0.3f);
        Add("halloween/pumpkin_orange", 28, 52, 70, 1, 0.5f);
        Add("halloween/pumpkin_orange_small", 30, 51, 130, 1, 0.3f);
    }

    private void AddFeast()
    {
        foreach (var (x, y, turn) in new[] { (-7.4f, 51.5f, 90), (-1.4f, 43.6f, 0), (6.4f, 58.6f, 90) })
        {
            Add("dungeon/table_long_decorated_A", x, y, turn, 1.05f, 1.6f);
        }
    }

    private void AddPond()
    {
        Add("medieval/building_watermill_blue", 52, 26, 180, 7, 3.6f);
        Add("medieval/tent", 34, -8, 60, 6, 1.7f);
        Add("medieval/barrel", 36, -11, 0, 5.5f, 0.6f);
        Add("medieval/resource_lumber", 44, 27, 20, 5, 1.2f);
        for (var i = 0; i < 16; i++)
        {
            var angle = (i * MathHelper.TwoPi / 16) + (0.17f * (i % 3));
            var place = Lake + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (LakeRadius - 4 - (i % 4)));
            Add(i % 2 == 0 ? "medieval/waterlily_A" : "medieval/waterplant_B", place.X, place.Y, i * 50, i % 2 == 0 ? 6 : 8, 0, WaterLevel);
        }
    }

    private void AddTower()
    {
        Add("medieval/building_destroyed", -62, 6, 40, 7, 4.4f);
        Add("medieval/building_tower_base_blue", -62, 18, 200, 5, 2.9f);
        Add("medieval/resource_stone", -52, 2, 0, 5, 1.1f);
        Add("medieval/resource_stone", -66, 13, 80, 5, 1.1f);
        Add("medieval/tent", -53, 19, 200, 6, 1.7f);
        Add("medieval/crate_B_big", -49.5f, 17, 30, 5.5f, 0.8f);
        Add("skeletons/Skeleton_Shield_Large_A", -55.5f, 4, 30, 1, 0, 0.6f);
        Add("halloween/skull", -50, 4.5f, 60, 0.6f);
    }

    private void AddWood()
    {
        // sets the places of the old choir in a ring, with one that is empty
        for (var i = 0; i < 12; i++)
        {
            var angle = i * MathHelper.TwoPi / 12;
            if (i != 0)
            {
                Add(i % 3 == 0 ? "halloween/grave_A" : "halloween/gravestone", Choir.X + (MathF.Cos(angle) * 7.5f), Choir.Y + (MathF.Sin(angle) * 7.5f),
                    90 - MathHelper.ToDegrees(angle), 0.9f, 0.7f);
            }
        }

        Add("halloween/lantern_standing", Choir.X + 8.6f, Choir.Y + 1.8f);
        Add("halloween/bench", 1.5f, -30, -70, 1, 0.8f);
        Add("halloween/post_lantern", -8.4f, -29.5f, 90, 1, 0.3f);
        Add("halloween/post_lantern", 5.6f, -50, 200, 1, 0.3f);
    }

    private void AddGraveyard(Random random)
    {
        Add("halloween/crypt", Arena.X, Arena.Y - 16, 0, 1.3f, 5.2f);
        foreach (var side in new[] { -1, 1 })
        {
            Add("halloween/pillar", Arena.X + (side * 7), Arena.Y - 11, 0, 1, 0.7f);
            Add("halloween/shrine_candles", Arena.X + (side * 9.5f), Arena.Y - 9, 0, 1, 0.7f);
            Add("halloween/tree_dead_large", Arena.X + (side * 17), Arena.Y + 9, side * 70, 1.5f, 0.6f);
            Add("halloween/tree_dead_large", Arena.X + (side * 19), Arena.Y - 9, side * 150, 1.7f, 0.6f);
            Add("halloween/tree_dead_medium", Arena.X + (side * 10), Arena.Y + 17, side * 40, 1.4f, 0.5f);
            Add("halloween/post_lantern", Arena.X + (side * 3.6f), Arena.Y + 15, side * 90, 1, 0.3f);
            Add("halloween/fence", Arena.X + (side * 5.5f), Arena.Y + 20, 0, 1, 0);
            Add("halloween/fence", Arena.X + (side * 9.5f), Arena.Y + 20, 0, 1, 0);
            for (var i = 0; i < 5; i++)
            {
                // keeps the middle free, because the last fight needs room
                var x = Arena.X + (side * (15 + (4 * (i % 2)) + random.NextSingle()));
                var name = i % 3 == 0 ? "halloween/grave_B" : i % 3 == 1 ? "halloween/grave_A" : "halloween/gravemarker_A";
                Add(name, x, Arena.Y - 5 + (i * 3.8f), (side * -20) + (random.NextSingle() * 20), 1, 0.9f);
            }
        }

        Add("halloween/coffin", Arena.X + 13, Arena.Y - 13, 30, 1, 1.6f);
        Add("halloween/skull_candle", Arena.X - 5, Arena.Y - 10, 0, 0.7f, 0.4f);
        Add("halloween/skull_candle", Arena.X + 5, Arena.Y - 10, 0, 0.7f, 0.4f);
    }

    private void AddTrees(Random random)
    {
        var trees = new List<Vector2>();
        for (var i = 0; i < 9000; i++)
        {
            var point = new Vector2(
                ((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            var area = FindArea(point);
            var isWood = area?.Place == Place.MurmurWood || (point.Y is < -12 and > -70 && MathF.Abs(point.X) < 62);
            var isGrave = point.Y < RidgeY;
            var spacing = isWood ? 6.2f : isGrave ? 9 : 10.5f;
            var margin = area is null || area.Place == Place.MurmurWood ? 3.4f : 100;
            if (margin > 50 || GetPathDistance(point) < margin || Vector2.Distance(point, Choir) < 12 || !IsOpen(point, true)
                || Vector2.Distance(point, Lake) < LakeRadius + 3 || MathF.Abs(point.Y - RidgeY) < 9
                // looks at the first marks, so that the same trees stand there on the last evening
                || Landmarks.OfValley.Any(mark => Vector2.Distance(mark.Position, point) < 6)
                || trees.Exists(tree => Vector2.DistanceSquared(tree, point) < spacing * spacing)
                || Props.Any(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 3))
            {
                continue;
            }

            trees.Add(point);
            var size = 0.85f + (random.NextSingle() * 0.35f);
            var turn = random.Next(360);
            if (isGrave)
            {
                Add(random.Next(2) == 0 ? "halloween/tree_dead_large" : "halloween/tree_dead_medium", point.X, point.Y, turn, 1.3f * size, 0.5f);
            }
            else if (isWood)
            {
                var color = Noise(point / 14) > 0.5f ? "orange" : "yellow";
                Add($"halloween/tree_pine_{color}_{(random.Next(3) == 0 ? "medium" : "large")}", point.X, point.Y, turn, 1.05f * size, 0.6f);
            }
            else if (random.Next(5) == 0)
            {
                Add("medieval/rock_single_E", point.X, point.Y, turn, 7 * size, 1.4f);
            }
            else
            {
                Add(random.Next(2) == 0 ? "medieval/tree_single_A" : "medieval/tree_single_B", point.X, point.Y, turn, 5.4f * size, 0.6f);
            }
        }
    }
}
