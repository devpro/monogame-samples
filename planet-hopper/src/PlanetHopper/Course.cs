using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// A model of the course. The position is the middle of its foot, and the yaw is in radians.
/// </summary>
public sealed record Piece(string Model, Vector3 Position, float Scale, float Yaw = 0);

/// <summary>
/// A platform that shakes under the hero, falls, then comes back.
/// </summary>
public sealed class FallingPlatform(Vector3 top)
{
    public const float HalfWidth = 1.45f;
    public const float Thickness = 0.65f;

    private const float ShakeTime = 0.7f;
    private const float ReturnTime = 3.2f;

    private float _time;

    /// <summary>
    /// Gets the middle of the upper side, when the platform is at rest.
    /// </summary>
    public Vector3 Top { get; } = top;

    public bool IsTouched { get; private set; }

    public bool IsShaking => IsTouched && _time < ShakeTime;

    public float Drop => _time < ShakeTime ? 0 : 14 * (_time - ShakeTime) * (_time - ShakeTime);

    public BoundingBox Bounds => new(
        Top - new Vector3(HalfWidth, Drop + Thickness, HalfWidth), Top + new Vector3(HalfWidth, -Drop, HalfWidth));

    public void Touch()
    {
        IsTouched = true;
    }

    public void Update(float elapsed)
    {
        _time = IsTouched ? _time + elapsed : 0;
        if (_time > ReturnTime)
        {
            (_time, IsTouched) = (0, false);
        }
    }
}

/// <summary>
/// A column of air that lifts a hero that glides.
/// </summary>
public sealed record Wind(BoundingBox Area)
{
    public const float Speed = 7;
}

/// <summary>
/// A wind that blows aside, and carries a hero that glides, or a current under the water.
/// </summary>
public sealed record Stream(BoundingBox Area, Vector3 Push);

/// <summary>
/// A jellyfish on the sea, which throws a hero that falls on it. The position is the top of its bell.
/// </summary>
public sealed record Jellyfish(Vector3 Position)
{
    public const float Radius = 1.4f;
    public const float Speed = 16;
}

/// <summary>
/// The islands, from the start to the ship. The way goes to -Z.
/// </summary>
public sealed partial class Course
{
    private const float TileSize = 4;
    private const float Step = 2;

    private readonly List<Piece> _pieces = [];
    private readonly List<BoundingBox> _solids = [];
    private readonly List<FallingPlatform> _platforms = [];
    private readonly List<Vector3> _tops = [];
    private readonly List<Vector3> _crates = [];
    private readonly List<Vector3> _coins = [];

    private readonly List<Wind> _winds = [];
    private readonly List<Jellyfish> _jellyfish = [];
    private readonly List<Stream> _streams = [];
    private readonly List<Ferry> _ferries = [];
    private readonly List<Raft> _rafts = [];
    private readonly List<MoonStone> _stones = [];
    private readonly List<Bell> _bells = [];
    private readonly List<Gate> _gates = [];
    private readonly List<Geyser> _geysers = [];
    private readonly List<SnowDoor> _snowDoors = [];
    private readonly List<Snowball> _snowballs = [];
    private readonly List<(CreatureKind Kind, Vector3 Home)> _creatures = [];

    public Course(LevelKind kind = LevelKind.Garden)
    {
        Action build = kind switch
        {
            LevelKind.FerryRoad => BuildFerryRoad,
            LevelKind.GeyserField => BuildGeyserField,
            LevelKind.FirstWind => BuildGale,
            LevelKind.WindRoad => BuildWindRoad,
            LevelKind.MothNest => BuildMothNest,
            LevelKind.FarStones => BuildMoon,
            LevelKind.TwinMoons => BuildTwinMoons,
            LevelKind.SilentQuarry => BuildSilentQuarry,
            LevelKind.LongClimb => BuildSnow,
            LevelKind.SnowballSlope => BuildSnowballSlope,
            LevelKind.GiantDoor => BuildGiantDoor,
            LevelKind.JellyBay => BuildSea,
            LevelKind.SlowTide => BuildSlowTide,
            LevelKind.CrabThrone => BuildCrabThrone,
            LevelKind.FirstDive => BuildFirstDive,
            LevelKind.BellGates => BuildBellGates,
            LevelKind.DarkLantern => BuildDarkLantern,
            _ => BuildRust
        };
        build();
        SeaLevel = Depth;

        _solids.Add(new BoundingBox(Stall - new Vector3(1.3f, 0, 0.7f), Stall + new Vector3(1.3f, 2.4f, 0.7f)));
        // puts the ship on its pad
        AddProp("space/landingpad_large", Goal - new Vector3(0, 1.25f, -0.6f), 2.5f, 3.1f, 1.25f);
        AddProp("space/lander_A", Goal, 2.2f, 1.2f, 2.6f);
    }

    // is the depth where a creature is lost
    public static float Bottom => -14;

    /// <summary>
    /// Gets the depth of the void, or of the sea at its middle height.
    /// </summary>
    public float Depth { get; private set; } = Bottom;

    /// <summary>
    /// Gets how far the tide goes over and under the depth.
    /// </summary>
    public float Tide { get; private set; }

    /// <summary>
    /// Gets the height at this moment where the hero comes back to an island: the void, or the sea.
    /// </summary>
    public float SeaLevel { get; private set; }

    /// <summary>
    /// Gets or sets how high a boss has called the sea over its level.
    /// </summary>
    public float Flood { get; set; }

    /// <summary>
    /// Gets the height of the surface when the hero can swim under it.
    /// </summary>
    public float? Surface { get; private set; }

    /// <summary>
    /// Gets if the stones of the amber moon are solid, instead of the blue ones.
    /// </summary>
    public bool IsAmberMoon { get; private set; }

    public IReadOnlyList<Stream> Streams => _streams;

    public IReadOnlyList<Ferry> Ferries => _ferries;

    public IReadOnlyList<Raft> Rafts => _rafts;

    public IReadOnlyList<MoonStone> MoonStones => _stones;

    public IReadOnlyList<Bell> Bells => _bells;

    public IReadOnlyList<Gate> Gates => _gates;

    public IReadOnlyList<Geyser> Geysers => _geysers;

    public IReadOnlyList<Snowball> Snowballs => _snowballs;

    public IEnumerable<Block> Blocks => [.. _ferries, .. _rafts, .. _stones, .. _gates];

    public IReadOnlyList<Jellyfish> Jellyfish => _jellyfish;

    public Vector3 Start { get; private set; }

    public Vector3 Goal { get; private set; }

    /// <summary>
    /// Gets the place where the boss sleeps, between the edge and the ship, if the planet has one.
    /// </summary>
    public Vector3? BossHome { get; private set; }

    /// <summary>
    /// Gets the foot of the stall, whose counter looks at +Z.
    /// </summary>
    public Vector3 Stall { get; private set; }

    public IReadOnlyList<Wind> Winds => _winds;

    public IReadOnlyList<Piece> Pieces => _pieces;

    public IReadOnlyList<BoundingBox> Solids => _solids;

    /// <summary>
    /// Gets the middle of the upper side of each tile of the islands.
    /// </summary>
    public IReadOnlyList<Vector3> Tops => _tops;

    public IReadOnlyList<FallingPlatform> Platforms => _platforms;

    /// <summary>
    /// Gets the places of the crates, on the ground.
    /// </summary>
    public IReadOnlyList<Vector3> Crates => _crates;

    public IReadOnlyList<Vector3> Coins => _coins;

    /// <summary>
    /// Gets the kinds and the homes of the creatures.
    /// </summary>
    public IReadOnlyList<(CreatureKind Kind, Vector3 Home)> Creatures => _creatures;

    /// <summary>
    /// Finds the air or the water at a place.
    /// </summary>
    public Air GetAir(Vector3 position)
    {
        // holds a glide at its height in a wind that blows aside
        const float streamLift = 0.6f;
        var push = _streams.Where(stream => stream.Area.Contains(position) != ContainmentType.Disjoint).Aggregate(Vector3.Zero, (sum, stream) => sum + stream.Push);
        var isInWind = _winds.Any(wind => wind.Area.Contains(position) != ContainmentType.Disjoint);
        return new Air(isInWind ? Wind.Speed : push != Vector3.Zero ? streamLift : 0, push, Surface);
    }

    /// <summary>
    /// Moves everything that moves by itself. The time is the one of the flight.
    /// </summary>
    public void Update(float time, float elapsed)
    {
        SeaLevel = GetSea(time) + Flood;
        foreach (var ferry in _ferries)
        {
            ferry.Update(time);
        }

        foreach (var raft in _rafts)
        {
            raft.Update(SeaLevel);
        }

        foreach (var platform in _platforms)
        {
            platform.Update(elapsed);
        }

        foreach (var gate in _gates)
        {
            gate.Update(elapsed);
        }

        foreach (var geyser in _geysers)
        {
            geyser.Update(time, elapsed);
        }

        foreach (var snowball in _snowballs)
        {
            snowball.Update(elapsed);
        }

        _snowballs.RemoveAll(snowball => snowball.IsOver);
        _snowballs.AddRange(_snowDoors.Select(door => door.Update(elapsed)).OfType<Snowball>());
    }

    /// <summary>
    /// Finds the height of the sea at a time, without the flood of a boss. The flight starts at low tide.
    /// </summary>
    public float GetSea(float time)
    {
        const float period = 14;
        return Depth - (Tide * MathF.Cos(time * MathHelper.TwoPi / period));
    }

    /// <summary>
    /// Makes the other moon shine, whose stones become solid.
    /// </summary>
    public void SwapMoons()
    {
        IsAmberMoon = _stones.Count > 0 && !IsAmberMoon;
    }

    public void Break(Snowball snowball)
    {
        _snowballs.Remove(snowball);
    }

    private void AddJellyfish(Vector3 place)
    {
        _jellyfish.Add(new Jellyfish(place with { Y = Depth + 0.8f }));
    }

    /// <summary>
    /// Adds a wind over a square, up to a height.
    /// </summary>
    private void AddWind(Vector3 foot, float halfWidth, float top)
    {
        _winds.Add(new Wind(new BoundingBox(foot - new Vector3(halfWidth, 8, halfWidth), new Vector3(foot.X + halfWidth, top, foot.Z + halfWidth))));
    }

    private void AddStream(Vector3 low, Vector3 high, Vector3 push)
    {
        _streams.Add(new Stream(new BoundingBox(low, high), push));
    }

    private void AddLights(params Vector3[] places)
    {
        _pieces.AddRange(places.Select(place => new Piece("space/lights", place, 1.6f)));
    }

    private void AddIsland(Vector3 origin, params string[] rows)
    {
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] == '.')
                {
                    continue;
                }

                var height = rows[row][column] - '0';
                var ground = origin + new Vector3(column * TileSize, 0, row * TileSize);
                // stacks the blocks without an overlap, because two walls in the same place flicker
                var isEven = height % 2 == 0;
                if (isEven)
                {
                    _pieces.Add(new Piece("space/terrain_low", ground, 2));
                }

                for (var i = isEven ? 1 : 0; i < height; i += 2)
                {
                    _pieces.Add(new Piece("space/terrain_tall", ground + new Vector3(0, i * Step, 0), 2));
                }

                _tops.Add(ground + new Vector3(0, height * Step, 0));
                // hangs a smaller rock under the island, so that it does not look like a flat board
                _pieces.Add(new Piece("space/terrain_low", ground + new Vector3(0, -1.9f, 0), 1.45f + ((column + row) % 3 * 0.15f)));
                var half = new Vector3(TileSize / 2, 0, TileSize / 2);
                _solids.Add(new BoundingBox(ground - half - new Vector3(0, Step, 0), ground + half + new Vector3(0, height * Step, 0)));
            }
        }
    }

    private void AddPlatform(Vector3 top)
    {
        const float scale = 1.3f;
        const float thickness = 0.55f * scale;
        _pieces.Add(new Piece("platformer/platform", top - new Vector3(0, thickness, 0), scale));
        _solids.Add(new BoundingBox(top - new Vector3(scale, thickness, scale), top + new Vector3(scale, 0, scale)));
    }

    /// <summary>
    /// Adds a model that stops the hero, with its half width and its height.
    /// </summary>
    private void AddProp(string model, Vector3 position, float scale, float halfWidth, float height, float yaw = 0)
    {
        _pieces.Add(new Piece(model, position, scale, yaw));
        _solids.Add(new BoundingBox(position - new Vector3(halfWidth, 0, halfWidth), position + new Vector3(halfWidth, height, halfWidth)));
    }

    private void AddArc(Vector3 from, Vector3 to, float height, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var amount = (i + 0.5f) / count;
            _coins.Add(Vector3.Lerp(from, to, amount) + new Vector3(0, 0.5f + (MathF.Sin(amount * MathF.PI) * height), 0));
        }
    }
}
