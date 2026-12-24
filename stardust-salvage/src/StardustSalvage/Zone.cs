using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum Stuff
{
    Rock,
    Deck,
    Wall,
    Glow,

    /// <summary>
    /// Is solid but not drawn as a box, because something else is drawn there, such as a tree.
    /// </summary>
    Hidden
}

public enum Weather
{
    Clear,
    Sun,
    Rain,
    Snow,
    Storm,
    Night,
    Lanterns,
    Embers
}

public enum TreeKind
{
    Palm,
    Willow,
    Pine,
    Glow
}

public enum GoalKind
{
    Reach,
    Smash,
    Clear,
    Cells,
    Light,
    Boss
}

/// <summary>
/// A solid box of the scenery. A gate is one that goes away when its goal is reached, and a bridge of light is one that appears.
/// </summary>
public sealed record Block(BoundingBox Box, Stuff Stuff, Color Color, string? Gate = null, string? Needs = null);

/// <summary>
/// A flower that throws the hero up.
/// </summary>
public sealed record Spring(Vector3 Place, float Speed)
{
    public const float Reach = 1.5f;
}

/// <summary>
/// A place where the air rises, and lifts a hero who glides.
/// </summary>
public sealed record Wind(BoundingBox Box, float Speed);

/// <summary>
/// The water of a world. It goes down to its second level when the gate is open.
/// </summary>
public sealed record Water(float Level, Color Color, float LowLevel = 0, string? Gate = null);

/// <summary>
/// A lamp that a blow or a shot lights. It opens what has its name.
/// </summary>
public sealed record LampSpot(Vector3 Place, string Name, string Group);

/// <summary>
/// A platform that goes from one place to another and back. The places are the middles of its top.
/// A cabin of a wheel goes around instead, from its lowest place up to its highest one and down on the other side.
/// </summary>
public sealed record Mover(Vector3 From, Vector3 To, Vector2 Size, float Period, float Phase = 0, bool IsWheel = false)
{
    private const float Thickness = 0.8f;

    /// <summary>
    /// Gets the middle of the wheel.
    /// </summary>
    public Vector3 Hub => (From + To) / 2;

    public Vector3 GetPlace(float time)
    {
        if (IsWheel)
        {
            var angle = (time * MathHelper.TwoPi / Period) + Phase;
            var radius = (To.Y - From.Y) / 2;
            return Hub + new Vector3(MathF.Sin(angle) * radius, -MathF.Cos(angle) * radius, 0);
        }

        // waits a little at both ends, so that the jump is easy
        var wave = MathHelper.Clamp(0.5f - (0.68f * MathF.Cos(time * MathHelper.TwoPi / Period)), 0, 1);
        return Vector3.Lerp(From, To, MathHelper.SmoothStep(0, 1, wave));
    }

    public BoundingBox GetBox(float time)
    {
        var place = GetPlace(time);
        var half = new Vector3(Size.X / 2, 0, Size.Y / 2);
        return new BoundingBox(place - half - new Vector3(0, Thickness, 0), place + half);
    }
}

public sealed record Spawn(FoeKind Kind, Vector3 Place, string Group);

/// <summary>
/// One goal of a chapter. The hero comes back to its start after a defeat. The talk is told when the goal is given.
/// </summary>
public sealed record Goal(GoalKind Kind, string Text, Vector3 Place, Vector3 Start, string Group = "", string? Opens = null, string? Talk = null, float Radius = 4);

/// <summary>
/// The light and the colors of a world.
/// </summary>
public sealed record Look(
    Color Horizon, Color Zenith, float FogStart, float FogEnd, Vector3 Ambient, Vector3 Sun, Vector3 SunWay, Color Ground, Color Slope, Color Accent, bool HasClouds, bool HasStars);

/// <summary>
/// One world: its ground, its solid blocks, what waits there and the goals.
/// </summary>
public sealed class Zone(string name, Look look, float wealth, float strength)
{
    private const float DrainSpeed = 1.6f;

    private readonly List<BoundingBox> _solids = [];
    private float _time;

    public string Name { get; } = name;

    public Look Look { get; } = look;

    /// <summary>
    /// Gets how rich the enemies and the crates are.
    /// </summary>
    public float Wealth { get; } = wealth;

    /// <summary>
    /// Gets how many times stronger the enemies are than the ones of the first world.
    /// </summary>
    public float Strength { get; } = strength;

    /// <summary>
    /// Gets or sets the height of the ground, or null for a world of platforms only.
    /// </summary>
    public Func<float, float, float>? Ground { get; init; }

    /// <summary>
    /// Gets the part of the ground to draw.
    /// </summary>
    public (Vector2 Min, Vector2 Max) Extent { get; init; }

    public float Heading { get; init; }

    public Vector3 Arena { get; init; }

    public float ArenaRadius { get; init; }

    public List<Block> Blocks { get; } = [];

    public List<Mover> Movers { get; } = [];

    public List<Rail> Rails { get; } = [];

    public List<Spawn> Spawns { get; } = [];

    public List<Vector3> Crates { get; } = [];

    public List<Vector3> Barrels { get; } = [];

    public List<Vector3> Stalls { get; } = [];

    public List<Vector3> Cells { get; } = [];

    public List<Vector3> Stars { get; } = [];

    /// <summary>
    /// Gets or sets the place of the treasure, at the end of the side path.
    /// </summary>
    public Vector3 Treasure { get; set; }

    public Weather Weather { get; init; }

    /// <summary>
    /// Gets how heavy things are. One is normal, and a jump goes higher with less.
    /// </summary>
    public float Gravity { get; init; } = 1;

    /// <summary>
    /// Gets or sets what a friend asks for in this world.
    /// </summary>
    public Quest Quest { get; set; } = null!;

    public Water? Water { get; init; }

    /// <summary>
    /// Gets the height of the water now, or minus infinity in a dry world.
    /// </summary>
    public float WaterLevel { get; private set; } = float.NegativeInfinity;

    /// <summary>
    /// Gets the function that tells where the ground is slippery.
    /// </summary>
    public Func<float, float, bool>? Ice { get; init; }

    /// <summary>
    /// Gets the place where the ship stands.
    /// </summary>
    public Vector3 Ship { get; set; } = new(0, 0, 9);

    public List<Spring> Springs { get; } = [];

    public List<Wind> Winds { get; } = [];

    public List<LampSpot> Lamps { get; } = [];

    /// <summary>
    /// Gets the lights that shine on the ground around them.
    /// </summary>
    public List<(Vector3 Place, Color Color, float Reach)> Lights { get; } = [];

    public List<(Vector3 Place, float Size, TreeKind Kind)> Trees { get; } = [];

    /// <summary>
    /// Gets the roofs of the houses, which are only looked at.
    /// </summary>
    public List<(Vector3 Foot, Vector3 Size, Color Color)> Roofs { get; } = [];

    /// <summary>
    /// Gets the things that dress the world, such as plants and machines.
    /// </summary>
    public List<Prop> Props { get; } = [];

    /// <summary>
    /// Gets the platforms that float beside the way, with the half of their width. They are only looked at.
    /// </summary>
    public List<(Vector3 Place, float Size)> Islands { get; } = [];

    /// <summary>
    /// Gets the line that the tale follows on the ground, where nothing stands in the way.
    /// </summary>
    public IReadOnlyList<Vector2> Way { get; set; } = [];

    /// <summary>
    /// Gets the places where something of the game stands.
    /// </summary>
    public List<Vector3> Busy => [.. Crates, .. Barrels, .. Stalls, .. Cells, .. Stars, .. Spawns.Select(spawn => spawn.Place), .. Springs.Select(spring => spring.Place),
        .. Lamps.Select(lamp => lamp.Place), .. Goals.Select(goal => goal.Start), .. Quest is null ? [] : Quest.Places.Append(Quest.Place), Treasure, Ship];

    public List<Goal> Goals { get; } = [];

    /// <summary>
    /// Gets the places of the tall things that are only looked at, with their size.
    /// </summary>
    public List<(Vector3 Place, float Size, int Kind)> Sights { get; } = [];

    public HashSet<string> OpenGates { get; } = [];

    /// <summary>
    /// Gets every box that stops the hero now.
    /// </summary>
    public IReadOnlyList<BoundingBox> Solids => _solids;

    /// <summary>
    /// Places the solid boxes for a moment, with the ones that a boss adds.
    /// </summary>
    public void Update(float time, IEnumerable<BoundingBox> others)
    {
        _solids.Clear();
        foreach (var block in Blocks)
        {
            if (IsThere(block))
            {
                _solids.Add(block.Box);
            }
        }

        foreach (var mover in Movers)
        {
            _solids.Add(mover.GetBox(time));
        }

        _solids.AddRange(others);
        if (Water is not null)
        {
            var level = Water.Gate is not null && OpenGates.Contains(Water.Gate) ? Water.LowLevel : Water.Level;
            // lets the water go down slowly in a game, but starts at the right level
            WaterLevel = time <= 0 ? level : MathF.Max(level, WaterLevel - (DrainSpeed * (time - _time)));
        }

        _time = time;
    }

    /// <summary>
    /// Tells if a block is solid now.
    /// </summary>
    public bool IsThere(Block block)
    {
        return (block.Gate is null || !OpenGates.Contains(block.Gate)) && (block.Needs is null || OpenGates.Contains(block.Needs));
    }

    public Wind? GetWind(Vector3 place)
    {
        return Winds.Find(wind => wind.Box.Contains(place) != ContainmentType.Disjoint);
    }

    public float GetGround(float x, float z)
    {
        return Ground?.Invoke(x, z) ?? float.NegativeInfinity;
    }

    /// <summary>
    /// Gets the highest floor under a place, or minus infinity over the void.
    /// </summary>
    public float GetFloor(Vector3 place, float reach = 0.6f)
    {
        var floor = GetGround(place.X, place.Z);
        foreach (var solid in _solids)
        {
            if (solid.Max.Y <= place.Y + reach && solid.Max.Y > floor
                && place.X > solid.Min.X && place.X < solid.Max.X && place.Z > solid.Min.Z && place.Z < solid.Max.Z)
            {
                floor = solid.Max.Y;
            }
        }

        return floor;
    }

    public bool IsTooSteep(Vector3 place, Vector3 way, float steepest)
    {
        const float step = 0.5f;
        if (Ground is null)
        {
            return false;
        }

        var ahead = GetGround(place.X + (way.X * step), place.Z + (way.Z * step));
        return ahead > place.Y + (steepest * step);
    }

    /// <summary>
    /// Tells if a point is inside the ground or a block.
    /// </summary>
    public bool IsInside(Vector3 point)
    {
        if (point.Y < GetGround(point.X, point.Z))
        {
            return true;
        }

        foreach (var solid in _solids)
        {
            if (solid.Contains(point) != ContainmentType.Disjoint)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the distance that is free along a line, up to its length.
    /// </summary>
    public float GetFreeWay(Vector3 from, Vector3 way, float length, float margin = 0)
    {
        var ray = new Ray(from, way);
        var free = length;
        foreach (var solid in _solids)
        {
            var wide = new BoundingBox(solid.Min - new Vector3(margin), solid.Max + new Vector3(margin));
            // ignores a box around the start, which cannot hide it
            if (wide.Contains(from) == ContainmentType.Disjoint && ray.Intersects(wide) is { } hit)
            {
                free = MathF.Min(free, hit);
            }
        }

        if (Ground is not null)
        {
            for (var distance = 1f; distance < free; distance += 1)
            {
                var point = from + (way * distance);
                if (GetGround(point.X, point.Z) + margin > point.Y)
                {
                    return distance - 1;
                }
            }
        }

        return free;
    }

    public bool IsClear(Vector3 from, Vector3 to)
    {
        var way = to - from;
        var length = way.Length();
        return length < 0.01f || GetFreeWay(from, way / length, length) >= length - 0.01f;
    }

    /// <summary>
    /// Puts a place on the ground below it.
    /// </summary>
    public Vector3 Drop(float x, float z, float lift = 0)
    {
        return new Vector3(x, GetGround(x, z) + lift, z);
    }

    public void AddBlock(Vector3 top, Vector3 size, Stuff stuff, Color color, string? gate = null, string? needs = null)
    {
        var half = new Vector3(size.X / 2, 0, size.Z / 2);
        Blocks.Add(new Block(new BoundingBox(top - half - new Vector3(0, size.Y, 0), top + half), stuff, color, gate, needs));
    }

    /// <summary>
    /// Builds a small house with a roof.
    /// </summary>
    public void AddHouse(Vector3 foot, Vector3 size, Color wall, Color roof)
    {
        AddBlock(foot + new Vector3(0, size.Y, 0), size + new Vector3(0, 1.5f, 0), Stuff.Wall, wall);
        Roofs.Add((foot + new Vector3(0, size.Y, 0), new Vector3(size.X * 1.25f, size.Y * 0.6f, size.Z * 1.25f), roof));
    }

    public void AddTree(Vector3 foot, float size, TreeKind kind)
    {
        Trees.Add((foot, size, kind));
        AddBlock(foot + new Vector3(0, size * 0.8f, 0), new Vector3(0.6f, (size * 0.8f) + 0.5f, 0.6f), Stuff.Hidden, Color.White);
    }

    /// <summary>
    /// Plants trees where nothing else stands. The way stays free, so that nobody runs into a trunk.
    /// </summary>
    public void Plant(TreeKind kind, int seed, int count, float size, params Vector2[] way)
    {
        var random = new Random(seed);
        var busy = Busy;
        Way = way;
        for (var i = 0; i < count * 12 && Trees.Count < count; i++)
        {
            var place = Drop(MathHelper.Lerp(Extent.Min.X, Extent.Max.X, random.NextSingle()), MathHelper.Lerp(Extent.Min.Y, Extent.Max.Y, random.NextSingle()));
            var isFree = place.Y > (Water?.Level ?? -99) + 0.5f && !IsTooSteep(place, Vector3.Right, 0.6f) && !IsTooSteep(place, Vector3.Forward, 0.6f)
                && !IsTooSteep(place, Vector3.Left, 0.6f) && !IsTooSteep(place, Vector3.Backward, 0.6f)
                && Vector3.Distance(place, Arena) > ArenaRadius + 1 && Ice?.Invoke(place.X, place.Z) != true
                && !busy.Exists(other => new Vector2(other.X - place.X, other.Z - place.Z).Length() < 3.5f)
                && !Blocks.Exists(block => Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < 2.6f)
                && !IsNearWay(new Vector2(place.X, place.Z), way);
            if (isFree)
            {
                AddTree(place, size * (0.75f + (0.5f * random.NextSingle())), kind);
            }
        }
    }

    private static bool IsNearWay(Vector2 place, Vector2[] way)
    {
        for (var i = 0; i + 1 < way.Length; i++)
        {
            var line = way[i + 1] - way[i];
            var amount = MathHelper.Clamp(Vector2.Dot(place - way[i], line) / MathF.Max(0.01f, line.LengthSquared()), 0, 1);
            if (Vector2.Distance(place, way[i] + (line * amount)) < 4)
            {
                return true;
            }
        }

        return false;
    }

    public void AddFoes(string group, params (FoeKind Kind, float X, float Y, float Z)[] foes)
    {
        foreach (var (kind, x, y, z) in foes)
        {
            Spawns.Add(new Spawn(kind, Ground is null ? new Vector3(x, y, z) : Drop(x, z, y), group));
        }
    }

    /// <summary>
    /// Adds enemies at their exact height, for a deck over the ground.
    /// </summary>
    public void AddFoesAt(string group, params (FoeKind Kind, float X, float Y, float Z)[] foes)
    {
        Spawns.AddRange(foes.Select(foe => new Spawn(foe.Kind, new Vector3(foe.X, foe.Y, foe.Z), group)));
    }

    public void AddCrates(float y, params (float X, float Z)[] places)
    {
        Crates.AddRange(places.Select(place => Ground is null ? new Vector3(place.X, y, place.Z) : Drop(place.X, place.Z, y)));
    }
}
