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
public sealed class Course
{
    private const float TileSize = 4;
    private const float Step = 2;

    private readonly List<Piece> _pieces = [];
    private readonly List<BoundingBox> _solids = [];
    private readonly List<FallingPlatform> _platforms = [];
    private readonly List<Vector3> _crates = [];
    private readonly List<Vector3> _coins = [];

    private readonly List<Wind> _winds = [];
    private readonly List<Jellyfish> _jellyfish = [];
    private readonly List<(CreatureKind Kind, Vector3 Home)> _creatures = [];

    public Course(PlanetKind kind = PlanetKind.Rust)
    {
        switch (kind)
        {
            case PlanetKind.Gale:
                BuildGale();
                break;
            case PlanetKind.Moon:
                BuildMoon();
                break;
            case PlanetKind.Snow:
                BuildSnow();
                break;
            case PlanetKind.Sea:
                BuildSea();
                break;
            default:
                BuildRust();
                break;
        }

        _solids.Add(new BoundingBox(Stall - new Vector3(1.3f, 0, 0.7f), Stall + new Vector3(1.3f, 2.4f, 0.7f)));
        // puts the ship on its pad
        AddProp("space/landingpad_large", Goal - new Vector3(0, 1.25f, -0.6f), 2.5f, 3.1f, 1.25f);
        AddProp("space/lander_A", Goal, 2.2f, 1.2f, 2.6f);
    }

    // is the depth where a creature is lost
    public static float Bottom => -14;

    /// <summary>
    /// Gets the depth where the hero comes back to an island: the void, or the sea.
    /// </summary>
    public float Depth { get; private set; } = Bottom;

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
    /// Finds the speed of the wind at a place, or zero.
    /// </summary>
    public float GetWind(Vector3 position)
    {
        return _winds.Any(wind => wind.Area.Contains(position) != ContainmentType.Disjoint) ? Wind.Speed : 0;
    }

    private void BuildRust()
    {
        (Start, Goal, BossHome, Stall) = (new Vector3(0, 0, 11), new Vector3(0, 1.25f, -91.6f), new Vector3(0, 0, -83), new Vector3(-3, 2, -20.6f));
        // describes each island from north to south, where a digit is a height and a dot is empty
        AddIsland(new Vector3(-6, 0, 0), "1000", "1000", "0000", ".000");
        AddPlatform(new Vector3(0, 0.6f, -5.5f));
        AddPlatform(new Vector3(3, 1.4f, -10));
        AddPlatform(new Vector3(0, 2, -14.5f));
        AddIsland(new Vector3(-6, 2, -28), "00122", "00012", "0000.");
        _platforms.Add(new FallingPlatform(new Vector3(8, 6, -33.5f)));
        _platforms.Add(new FallingPlatform(new Vector3(5, 6.6f, -38)));
        _platforms.Add(new FallingPlatform(new Vector3(1, 7.2f, -42.2f)));
        AddIsland(new Vector3(-4, 8, -52), "000", "000");
        AddIsland(new Vector3(-12, 0, -96), "0001000", "0000000", "0000000", "0000000", "0000000", "..000..");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 0, 2)),
            (CreatureKind.Grumble, new Vector3(-3, 2, -24)), (CreatureKind.Puffcap, new Vector3(2, 4, -28)),
            (CreatureKind.Grumble, new Vector3(2.5f, 8, -50)),
            (CreatureKind.Grumble, new Vector3(-8, 0, -92)), (CreatureKind.Grumble, new Vector3(8, 0, -92)),
            (CreatureKind.Puffcap, new Vector3(-5, 0, -96))]);
        DecorateRust();
        PlaceRustCoins();
    }

    private void BuildGale()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 7.25f, -109.6f), new Vector3(-3.4f, 8, -18.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddWind(new Vector3(0, 0, -7), 2.6f, 9.5f);
        AddIsland(new Vector3(-4, 8, -18), "0000", "0000");
        AddWind(new Vector3(0, 0, -29), 2.6f, 11);
        AddWind(new Vector3(0, 0, -41), 2.6f, 11);
        AddIsland(new Vector3(-4, 8, -56), "010", "000");
        AddWind(new Vector3(0, 2, -64), 2.6f, 20.5f);
        AddIsland(new Vector3(-4, 18, -76), "000", "000");
        AddIsland(new Vector3(-8, 6, -112), "00100", "00000", "00000", ".000.");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(6, 8, -16)), (CreatureKind.Puffcap, new Vector3(0, 10, -56)),
            (CreatureKind.Grumble, new Vector3(-3.5f, 18, -75)), (CreatureKind.Grumble, new Vector3(-6, 6, -104)),
            (CreatureKind.Grumble, new Vector3(6, 6, -104)), (CreatureKind.Puffcap, new Vector3(7, 6, -111))]);

        AddProp("space/windturbine_tall", new Vector3(-4.8f, 0, 0), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_tall", new Vector3(8.8f, 8, -18.8f), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_low", new Vector3(4.4f, 8, -56), 2.2f, 0.9f, 1.4f);
        AddProp("space/windturbine_tall", new Vector3(4.8f, 18, -76.8f), 2.6f, 0.6f, 4);
        AddProp("space/basemodule_E", new Vector3(-7.6f, 6, -111.6f), 1.7f, 1.7f, 2.6f);
        AddProp("space/rocks_B", new Vector3(4.6f, 0, 1), 1.3f, 1, 1.2f);
        _pieces.Add(new Piece("space/lights", new Vector3(-5.2f, 8, -50.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5.2f, 8, -50.8f), 1.6f));

        _crates.AddRange([
            new Vector3(4.6f, 0, 7), new Vector3(5, 0, 8.4f), new Vector3(-4.8f, 0, 5), new Vector3(8.6f, 8, -13.4f), new Vector3(7.4f, 8, -13),
            new Vector3(-5, 8, -54), new Vector3(4.8f, 18, -71), new Vector3(8.8f, 6, -106), new Vector3(-8.8f, 6, -106)]);

        // shows the way up in the wind, then the glide between two winds
        AddArc(new Vector3(0, 2, -7), new Vector3(0, 8.4f, -7), 0, 6);
        AddArc(new Vector3(0, 9.5f, -21), new Vector3(0, 8, -27), 1.5f, 4);
        AddArc(new Vector3(0, 9.6f, -31), new Vector3(0, 7, -39), 1.2f, 5);
        AddArc(new Vector3(0, 10, -43), new Vector3(0, 8, -50), 1.2f, 4);
        AddArc(new Vector3(0, 9, -64), new Vector3(0, 19.4f, -64), 0, 9);
        AddArc(new Vector3(0, 18.6f, -80), new Vector3(0, 9, -100), 1.5f, 8);
    }

    private void BuildMoon()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 5), new Vector3(0, 15.25f, -148.6f), new Vector3(-6, 12, -60.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000");
        AddPlatform(new Vector3(0, 2.4f, -13));
        AddPlatform(new Vector3(6, 5.6f, -27));
        AddPlatform(new Vector3(-2, 9, -41));
        AddIsland(new Vector3(-6, 12, -60), "0130", "0000");
        _platforms.Add(new FallingPlatform(new Vector3(0, 13, -76)));
        _platforms.Add(new FallingPlatform(new Vector3(-6, 16, -90)));
        _platforms.Add(new FallingPlatform(new Vector3(2, 19, -104)));
        AddIsland(new Vector3(-4, 20, -124), "000", "000");
        AddIsland(new Vector3(-8, 14, -152), "30003", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 12, -56)), (CreatureKind.Puffcap, new Vector3(2, 18, -60)),
            (CreatureKind.Grumble, new Vector3(-3, 20, -122)), (CreatureKind.Puffcap, new Vector3(3.6f, 20, -125)),
            (CreatureKind.Grumble, new Vector3(-4.6f, 14, -144)), (CreatureKind.Grumble, new Vector3(4.6f, 14, -144))]);

        AddProp("space/basemodule_E", new Vector3(-3.6f, 0, -0.2f), 1.6f, 1.6f, 2.5f);
        AddProp("space/spacetruck", new Vector3(4.4f, 0, 0), 3, 0.9f, 1.4f, 0.4f);
        AddProp("space/basemodule_B", new Vector3(5.8f, 12, -60), 1.6f, 1.6f, 1.6f);
        AddProp("space/drill_structure", new Vector3(-4, 20, -125), 1.3f, 1.1f, 2.6f);
        AddProp("space/rocks_B", new Vector3(8, 14, -144), 1.3f, 1, 1.2f);
        _pieces.Add(new Piece("space/lights", new Vector3(5, 0, 5), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 14, -142), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 14, -142), 1.6f));

        // hides some crates on the towers, which only a high jump reaches
        _crates.AddRange([
            new Vector3(-4.8f, 0, 4), new Vector3(-5, 0, 5.4f), new Vector3(3.2f, 18, -61), new Vector3(-7, 12, -55.4f), new Vector3(4.8f, 20, -119.4f),
            new Vector3(-8.6f, 20, -153), new Vector3(-7.2f, 20, -153.2f), new Vector3(8.6f, 20, -153), new Vector3(7.2f, 20, -153.2f)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, 2.4f, -13), 3.4f, 5);
        AddArc(new Vector3(0, 2.4f, -13), new Vector3(6, 5.6f, -27), 3.4f, 5);
        AddArc(new Vector3(6, 5.6f, -27), new Vector3(-2, 9, -41), 3.4f, 5);
        AddArc(new Vector3(-2, 9, -41), new Vector3(0, 12, -54), 3.4f, 5);
        AddArc(new Vector3(0, 13, -76), new Vector3(-6, 16, -90), 3.4f, 5);
        AddArc(new Vector3(-6, 16, -90), new Vector3(2, 19, -104), 3.4f, 5);
        AddArc(new Vector3(0, 20.5f, -127), new Vector3(0, 14.5f, -140), 3, 5);
    }

    private void BuildSnow()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 17.75f, -102.6f), new Vector3(-5, 7, -29.4f));
        AddIsland(new Vector3(-4, 0, 0), "100", "000", "000");
        AddIsland(new Vector3(0, 1.8f, -7), "0");
        AddIsland(new Vector3(-5, 3.6f, -13), "0");
        AddIsland(new Vector3(0, 5.4f, -19), "0");
        AddIsland(new Vector3(-6, 7, -32), "0110", "0000");
        AddIsland(new Vector3(0, 7, -46), "0", "0", "0");
        _platforms.Add(new FallingPlatform(new Vector3(4, 8.5f, -53)));
        _platforms.Add(new FallingPlatform(new Vector3(0, 10, -58.5f)));
        AddIsland(new Vector3(-6, 11.5f, -72), "2112", "0000");
        AddIsland(new Vector3(0, 13.3f, -80), "0");
        AddIsland(new Vector3(0, 15, -87), "0");
        AddIsland(new Vector3(-8, 16.5f, -106), "20002", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 0, 1)), (CreatureKind.Puffcap, new Vector3(2, 9, -32)),
            (CreatureKind.Grumble, new Vector3(5, 7, -28)), (CreatureKind.Puffcap, new Vector3(6, 15.5f, -72)),
            (CreatureKind.Grumble, new Vector3(-4, 11.5f, -69)), (CreatureKind.Grumble, new Vector3(-4.6f, 16.5f, -98)),
            (CreatureKind.Grumble, new Vector3(4.6f, 16.5f, -98))]);

        AddProp("space/basemodule_E", new Vector3(4, 0, 7.6f), 1.6f, 1.6f, 2.5f);
        AddProp("space/rocks_B", new Vector3(-6.4f, 7, -32.6f), 1.3f, 1, 1.2f);
        AddProp("space/windturbine_low", new Vector3(6.4f, 7, -32.6f), 2, 0.8f, 1.3f);
        AddProp("space/rocks_B", new Vector3(6.6f, 11.5f, -67.4f), 1.2f, 0.9f, 1.1f);
        _pieces.Add(new Piece("space/lights", new Vector3(-1.5f, 7, -47.5f), 1.4f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 16.5f, -96.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 16.5f, -96.8f), 1.6f));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-5, 0, 7.4f), new Vector3(-4, 2, -0.6f), new Vector3(-2, 9, -32.6f), new Vector3(6.8f, 7, -26.8f),
            new Vector3(-6, 15.5f, -72.6f), new Vector3(-8, 20.5f, -106.6f), new Vector3(8, 20.5f, -106.6f), new Vector3(-9, 16.5f, -97.4f)]);

        AddArc(new Vector3(0, 0, 0), new Vector3(0, 1.8f, -7), 1.6f, 4);
        AddArc(new Vector3(0, 1.8f, -7), new Vector3(-5, 3.6f, -13), 1.6f, 4);
        AddArc(new Vector3(-5, 3.6f, -13), new Vector3(0, 5.4f, -19), 1.6f, 4);
        AddArc(new Vector3(0, 5.4f, -19), new Vector3(0, 7, -27), 1.6f, 4);
        AddArc(new Vector3(0, 7, -38), new Vector3(0, 7, -46), 0, 5);
        AddArc(new Vector3(4, 8.5f, -53), new Vector3(0, 10, -58.5f), 1.6f, 4);
        AddArc(new Vector3(0, 13.5f, -73), new Vector3(0, 13.3f, -80), 1.6f, 4);
        AddArc(new Vector3(0, 15, -88), new Vector3(0, 16.5f, -97), 1.8f, 4);
    }

    private void BuildSea()
    {
        // keeps the surface under the grass, and hides the feet of the islands
        Depth = -2.2f;
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 1.25f, -121.6f), new Vector3(-5, 1, -29.4f));
        AddIsland(new Vector3(-4, 0, 0), "001", "000", "000");
        AddJellyfish(new Vector3(0, 0, -9));
        AddJellyfish(new Vector3(0, 0, -17));
        AddIsland(new Vector3(-6, 1, -32), "0012", "0000");
        AddJellyfish(new Vector3(0, 0, -41));
        AddJellyfish(new Vector3(4, 0, -48));
        AddJellyfish(new Vector3(0, 0, -55));
        AddIsland(new Vector3(-4, 3, -68), "000", "000");
        AddWind(new Vector3(0, 0, -77), 2.6f, 11);
        AddIsland(new Vector3(-4, 8, -90), "020", "000");
        AddJellyfish(new Vector3(0, 0, -108));
        AddIsland(new Vector3(-8, 0, -126), "20002", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(-3, 0, 1)), (CreatureKind.Grumble, new Vector3(4, 1, -28)),
            (CreatureKind.Puffcap, new Vector3(6, 5, -32)), (CreatureKind.Grumble, new Vector3(-3.6f, 3, -67)),
            (CreatureKind.Puffcap, new Vector3(0, 12, -90)), (CreatureKind.Grumble, new Vector3(-4.6f, 0, -118)),
            (CreatureKind.Grumble, new Vector3(4.6f, 0, -118))]);

        AddProp("space/basemodule_B", new Vector3(-4, 0, 7.6f), 1.6f, 1.6f, 1.6f);
        AddProp("space/windturbine_tall", new Vector3(4.8f, 3, -68.8f), 2.2f, 0.6f, 3.8f);
        AddProp("space/rocks_B", new Vector3(-6.6f, 1, -32.8f), 1.2f, 0.9f, 1.1f);
        AddProp("space/solarpanel", new Vector3(4.6f, 8, -90), 2, 0.8f, 0.8f);
        _pieces.Add(new Piece("space/lights", new Vector3(-5.2f, 8, -85), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5.2f, 8, -85), 1.6f));

        _crates.AddRange([
            new Vector3(4.8f, 0, 6), new Vector3(5, 0, 7.4f), new Vector3(4, 2, -0.6f), new Vector3(2, 3, -32.6f), new Vector3(-5, 3, -64),
            new Vector3(-4.6f, 8, -91), new Vector3(-8, 4, -126.6f), new Vector3(8, 4, -126.6f), new Vector3(9, 0, -117.4f)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, -1, -9), 2, 3);
        AddArc(new Vector3(0, -1, -9), new Vector3(0, -1, -17), 3.6f, 5);
        AddArc(new Vector3(0, -1, -17), new Vector3(0, 1, -26), 3.6f, 5);
        AddArc(new Vector3(0, -1, -41), new Vector3(4, -1, -48), 3.6f, 5);
        AddArc(new Vector3(4, -1, -48), new Vector3(0, -1, -55), 3.6f, 5);
        AddArc(new Vector3(0, 3.6f, -77), new Vector3(0, 10, -77), 0, 6);
        AddArc(new Vector3(0, 8.6f, -93), new Vector3(0, 2, -114), 1.4f, 7);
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

    private void DecorateRust()
    {
        AddProp("space/basemodule_B", new Vector3(-5.6f, 0, 8), 1.7f, 1.7f, 1.7f, MathHelper.PiOver2);
        AddProp("space/windturbine_tall", new Vector3(6.6f, 0, 12.4f), 2.4f, 0.6f, 4);
        AddProp("space/rocks_B", new Vector3(-6.4f, 2, -0.6f), 1.4f, 1, 1.3f);
        AddProp("space/basemodule_E", new Vector3(-6, 2, -27.6f), 1.7f, 1.7f, 2.6f);
        AddProp("space/drill_structure", new Vector3(-2, 2, -28.4f), 1.3f, 1.1f, 2.6f);
        AddProp("space/spacetruck", new Vector3(6, 2, -20.3f), 3, 0.9f, 1.4f, 0.5f);
        AddProp("space/windturbine_low", new Vector3(-4.6f, 8, -52.6f), 2.2f, 0.9f, 1.4f);
        AddProp("space/windturbine_tall", new Vector3(-12.6f, 0, -96.6f), 2.6f, 0.6f, 4);
        AddProp("space/basemodule_B", new Vector3(9, 0, -96), 1.7f, 1.7f, 1.7f);
        _pieces.Add(new Piece("space/lights", new Vector3(3.4f, 8, -52.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-3.4f, 8, -46.9f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 0, -75), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 0, -75), 1.6f));
        _pieces.Add(new Piece("space/rock_B", new Vector3(12.6f, 0, -89), 1.8f));

        _crates.AddRange([
            new Vector3(5, 0, 7), new Vector3(6.2f, 0, 7.4f), new Vector3(5.6f, 0, 8.6f), new Vector3(-5.6f, 2, 4),
            new Vector3(-6.4f, 2, -20.4f), new Vector3(-5, 2, -20.6f), new Vector3(9.2f, 6, -24.8f),
            new Vector3(3.8f, 8, -48), new Vector3(-12, 0, -92), new Vector3(-11, 0, -91), new Vector3(12, 0, -92.5f)]);
    }

    private void PlaceRustCoins()
    {
        AddArc(new Vector3(0, 0, 7), new Vector3(0, 0, 3), 0, 4);
        AddArc(new Vector3(0, 0, -1.6f), new Vector3(0, 0.6f, -5.5f), 1.4f, 3);
        AddArc(new Vector3(0, 0.6f, -5.5f), new Vector3(3, 1.4f, -10), 1.5f, 4);
        AddArc(new Vector3(3, 1.4f, -10), new Vector3(0, 2, -14.5f), 1.5f, 4);
        AddArc(new Vector3(8, 6, -33.5f), new Vector3(5, 6.6f, -38), 1.6f, 4);
        AddArc(new Vector3(5, 6.6f, -38), new Vector3(1, 7.2f, -42.2f), 1.6f, 4);
        // shows the way of the glide, which goes down slowly
        AddArc(new Vector3(0, 8.6f, -56), new Vector3(0, 2.4f, -72), 1.2f, 8);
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
