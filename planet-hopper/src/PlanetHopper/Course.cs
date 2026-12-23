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

    public Course()
    {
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
        Decorate();
        PlaceCoins();
    }

    public static float Bottom => -14;

    public Vector3 Start { get; } = new(0, 0, 11);

    public Vector3 Goal { get; } = new(0, 1.25f, -91.6f);

    /// <summary>
    /// Gets the place where the boss sleeps, between the edge and the ship.
    /// </summary>
    public Vector3 BossHome { get; } = new(0, 0, -83);

    /// <summary>
    /// Gets the foot of the stall, whose counter looks at +Z.
    /// </summary>
    public Vector3 Stall { get; } = new(-3, 2, -20.6f);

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
    public IReadOnlyList<(CreatureKind Kind, Vector3 Home)> Creatures { get; } =
    [
        (CreatureKind.Grumble, new Vector3(4, 0, 2)),
        (CreatureKind.Grumble, new Vector3(-3, 2, -24)), (CreatureKind.Puffcap, new Vector3(2, 4, -28)),
        (CreatureKind.Grumble, new Vector3(2.5f, 8, -50)),
        (CreatureKind.Grumble, new Vector3(-8, 0, -92)), (CreatureKind.Grumble, new Vector3(8, 0, -92)),
        (CreatureKind.Puffcap, new Vector3(-5, 0, -96))
    ];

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
                _pieces.Add(new Piece("space/terrain_low", ground, 2));
                for (var i = 0; i < height; i++)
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

    private void Decorate()
    {
        _solids.Add(new BoundingBox(Stall - new Vector3(1.3f, 0, 0.7f), Stall + new Vector3(1.3f, 2.4f, 0.7f)));
        AddProp("space/basemodule_B", new Vector3(-5.6f, 0, 8), 1.7f, 1.7f, 1.7f, MathHelper.PiOver2);
        AddProp("space/windturbine_tall", new Vector3(6.6f, 0, 12.4f), 2.4f, 0.6f, 4);
        AddProp("space/rocks_B", new Vector3(-6.4f, 2, -0.6f), 1.4f, 1, 1.3f);
        AddProp("space/basemodule_E", new Vector3(-6, 2, -27.6f), 1.7f, 1.7f, 2.6f);
        AddProp("space/drill_structure", new Vector3(-2, 2, -28.4f), 1.3f, 1.1f, 2.6f);
        AddProp("space/spacetruck", new Vector3(6, 2, -20.3f), 3, 0.9f, 1.4f, 0.5f);
        AddProp("space/windturbine_low", new Vector3(-4.6f, 8, -52.6f), 2.2f, 0.9f, 1.4f);
        AddProp("space/landingpad_large", new Vector3(0, 0, -91), 2.5f, 3.1f, 1.25f);
        AddProp("space/lander_A", Goal, 2.2f, 1.2f, 2.6f);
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

    private void PlaceCoins()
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
