using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum Stuff
{
    Rock,
    Deck,
    Wall,
    Glow
}

public enum GoalKind
{
    Reach,
    Smash,
    Clear,
    Cells,
    Boss
}

/// <summary>
/// A solid box of the scenery. A gate is one that goes away when its goal is reached.
/// </summary>
public sealed record Block(BoundingBox Box, Stuff Stuff, Color Color, string? Gate = null);

/// <summary>
/// A platform that goes from one place to another and back. The places are the middles of its top.
/// </summary>
public sealed record Mover(Vector3 From, Vector3 To, Vector2 Size, float Period)
{
    private const float Thickness = 0.8f;

    public Vector3 GetPlace(float time)
    {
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
    private readonly List<BoundingBox> _solids = [];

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
            if (block.Gate is null || !OpenGates.Contains(block.Gate))
            {
                _solids.Add(block.Box);
            }
        }

        foreach (var mover in Movers)
        {
            _solids.Add(mover.GetBox(time));
        }

        _solids.AddRange(others);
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

    public void AddBlock(Vector3 top, Vector3 size, Stuff stuff, Color color, string? gate = null)
    {
        var half = new Vector3(size.X / 2, 0, size.Z / 2);
        Blocks.Add(new Block(new BoundingBox(top - half - new Vector3(0, size.Y, 0), top + half), stuff, color, gate));
    }

    public void AddFoes(string group, params (FoeKind Kind, float X, float Y, float Z)[] foes)
    {
        foreach (var (kind, x, y, z) in foes)
        {
            Spawns.Add(new Spawn(kind, Ground is null ? new Vector3(x, y, z) : Drop(x, z, y), group));
        }
    }

    public void AddCrates(float y, params (float X, float Z)[] places)
    {
        Crates.AddRange(places.Select(place => Ground is null ? new Vector3(place.X, y, place.Z) : Drop(place.X, place.Z, y)));
    }
}
