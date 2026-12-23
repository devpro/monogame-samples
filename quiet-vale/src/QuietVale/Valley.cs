using Microsoft.Xna.Framework;

namespace QuietVale;

public enum Place
{
    Hearthmere,
    Millpond,
    Watchtower,
    MurmurWood,
    Stillgrave
}

public sealed record Area(Place Place, string Name, Vector2 Center, float Radius);

/// <summary>
/// One model of the landscape. A solid radius of zero lets everybody walk through it.
/// </summary>
public sealed record Prop(string Model, Vector2 Position, float Turn, float Scale, float Solid = 0, float Lift = 0);

/// <summary>
/// The land: its heights, its paths, its scenery, and where one can walk. North is toward negative Y.
/// </summary>
public sealed class Valley
{
    public const float HalfWidth = 88;
    public const float North = -138;
    public const float South = 92;
    public const float WaterLevel = -1.1f;
    public const float RidgeY = -78;
    public const float LakeRadius = 17;

    private const float CellSize = 8;
    private const float GateHalfWidth = 2.4f;

    private readonly Dictionary<Point, List<Prop>> _solids = [];
    private readonly List<Prop> _props = [];

    public Valley()
    {
        // always grows the same trees, because the player learns the way
        var random = new Random(11);
        AddVillage();
        AddPond();
        AddTower();
        AddWood();
        AddGraveyard(random);
        AddTrees(random);
        AddMountains(random);
        foreach (var prop in _props.Where(prop => prop.Solid > 0))
        {
            var reach = prop.Solid + 1.5f;
            for (var x = (int)MathF.Floor((prop.Position.X - reach) / CellSize); x <= (int)MathF.Floor((prop.Position.X + reach) / CellSize); x++)
            {
                for (var y = (int)MathF.Floor((prop.Position.Y - reach) / CellSize); y <= (int)MathF.Floor((prop.Position.Y + reach) / CellSize); y++)
                {
                    if (!_solids.TryGetValue(new Point(x, y), out var list))
                    {
                        _solids[new Point(x, y)] = list = [];
                    }

                    list.Add(prop);
                }
            }
        }
    }

    public static Vector2 Gate { get; } = new(8, RidgeY);

    public static Vector2 Well { get; } = new(0, 52);

    public static Vector2 Lake { get; } = new(56, 6);

    public static Vector2 Choir { get; } = new(-24, -42);

    public static Vector2 Arena { get; } = new(8, -106);

    public static IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Hearthmere, "Hearthmere", new Vector2(0, 54), 25),
        new(Place.Millpond, "The Millpond", new Vector2(46, 8), 25),
        new(Place.Watchtower, "The Fallen Watchtower", new Vector2(-56, 10), 17),
        new(Place.MurmurWood, "Murmur Wood", new Vector2(-10, -42), 29),
        new(Place.Stillgrave, "Stillgrave", new Vector2(8, -103), 24)
    ];

    public static IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 62), new(0, 46), new(-2, 30), new(2, 10), new(-1, -8), new(-6, -26), new(-2, -46), new(5, -62), new(8, -78), new(8, -106)],
        [new(-1, 26), new(14, 20), new(26, 14), new(35, 8)],
        [new(1, 14), new(-16, 17), new(-34, 13), new(-50, 9)],
        [new(-5, -34), new(-14, -40), new(-22, -42)]
    ];

    public IReadOnlyList<Prop> Props => _props;

    public static float GetHeight(Vector2 point)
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

    /// <summary>
    /// Gets the distance to the middle of the nearest path.
    /// </summary>
    public static float GetPathDistance(Vector2 point)
    {
        var best = float.MaxValue;
        foreach (var path in Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                var way = path[i] - path[i - 1];
                var amount = MathHelper.Clamp(Vector2.Dot(point - path[i - 1], way) / way.LengthSquared(), 0, 1);
                best = MathF.Min(best, Vector2.Distance(point, path[i - 1] + (way * amount)));
            }
        }

        // bends the border of the path, which looks drawn with a ruler otherwise
        return best + ((Noise(point / 3) - 0.5f) * 1.2f);
    }

    public static Area? FindArea(Vector2 point)
    {
        return Areas.FirstOrDefault(area => Vector2.Distance(area.Center, point) < area.Radius);
    }

    /// <summary>
    /// Gets a smooth random number from 0 to 1, always the same at the same place.
    /// </summary>
    public static float Noise(Vector2 point)
    {
        var (x, y) = ((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y));
        var (u, v) = (Smooth(point.X - x), Smooth(point.Y - y));
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(x, y), Hash(x + 1, y), u),
            MathHelper.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
    }

    public static float Smooth(float amount)
    {
        var value = MathHelper.Clamp(amount, 0, 1);
        return value * value * (3 - (2 * value));
    }

    /// <summary>
    /// Moves a body, which slides along what stops it.
    /// </summary>
    public Vector2 Move(Vector2 from, Vector2 step, float radius, bool isGateOpen)
    {
        var to = PushOut(from + step, radius);
        if (IsOpen(to, isGateOpen))
        {
            return to;
        }

        var alongX = PushOut(from + new Vector2(step.X, 0), radius);
        var alongY = PushOut(from + new Vector2(0, step.Y), radius);
        return IsOpen(alongX, isGateOpen) ? alongX : IsOpen(alongY, isGateOpen) ? alongY : from;
    }

    /// <summary>
    /// Tells if the ground itself can be walked, without the scenery.
    /// </summary>
    public static bool IsOpen(Vector2 point, bool isGateOpen)
    {
        var ridge = MathF.Abs(point.Y - RidgeY);
        return GetBorder(point) < 0.86f && Vector2.Distance(point, Lake) > LakeRadius - 1.5f
            && (ridge > 6 || MathF.Abs(point.X - Gate.X) < GateHalfWidth) && (isGateOpen || ridge > 1);
    }

    /// <summary>
    /// Tells if a body stands somewhere without touching the scenery.
    /// </summary>
    public bool IsFree(Vector2 point, float radius, bool isGateOpen = true)
    {
        return IsOpen(point, isGateOpen) && PushOut(point, radius) == point;
    }

    /// <summary>
    /// Tells if nothing of the scenery stands between two places.
    /// </summary>
    public bool IsClear(Vector2 from, Vector2 to)
    {
        const float step = 0.4f;
        var count = (int)(Vector2.Distance(from, to) / step) + 1;
        return Enumerable.Range(0, count + 1).Select(i => Vector2.Lerp(from, to, i / (float)count)).All(place => PushOut(place, 0.9f) == place);
    }

    /// <summary>
    /// Gets how far a point is from the middle of the valley: 1 is on the crest around it.
    /// </summary>
    private static float GetBorder(Vector2 point)
    {
        var x = point.X / HalfWidth;
        var y = (point.Y - ((North + South) / 2)) / ((South - North) / 2);
        // is squarer than an ellipse, so that the corners can be used
        return MathF.Pow(MathF.Pow(MathF.Abs(x), 2.6f) + MathF.Pow(MathF.Abs(y), 2.6f), 1 / 2.6f);
    }

    private static float Hash(int x, int y)
    {
        var value = unchecked((uint)((x * 374761393) + (y * 668265263)));
        value = unchecked((value ^ (value >> 13)) * 1274126177);
        return ((value ^ (value >> 16)) & 0xFFFF) / 65535f;
    }

    private Vector2 PushOut(Vector2 point, float radius)
    {
        if (!_solids.TryGetValue(new Point((int)MathF.Floor(point.X / CellSize), (int)MathF.Floor(point.Y / CellSize)), out var solids))
        {
            return point;
        }

        foreach (var solid in solids)
        {
            var away = point - solid.Position;
            var free = solid.Solid + radius;
            if (away.LengthSquared() < free * free)
            {
                point = solid.Position + (away.LengthSquared() > 0.0001f ? Vector2.Normalize(away) * free : new Vector2(free, 0));
            }
        }

        return point;
    }

    private void Add(string model, float x, float y, float turn = 0, float scale = 1, float solid = 0, float lift = 0)
    {
        _props.Add(new Prop(model, new Vector2(x, y), MathHelper.ToRadians(turn), scale, solid, lift));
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
                || Landmarks.All.Any(mark => Vector2.Distance(mark, point) < 6)
                || trees.Exists(tree => Vector2.DistanceSquared(tree, point) < spacing * spacing)
                || _props.Exists(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 3))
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

    private void AddMountains(Random random)
    {
        for (var i = 0; i < 46; i++)
        {
            var angle = i * MathHelper.TwoPi / 46;
            var side = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var middle = new Vector2(0, (North + South) / 2);
            var reach = 1f;
            while (GetBorder(middle + (side * reach)) < 1.08f)
            {
                reach += 1;
            }

            var place = middle + (side * reach);
            Add($"medieval/mountain_{"ABC"[random.Next(3)]}", place.X, place.Y, random.Next(360), 10 + (random.NextSingle() * 6), 0, 5);
        }
    }
}
