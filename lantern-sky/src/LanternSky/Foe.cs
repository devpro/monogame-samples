using Microsoft.Xna.Framework;

namespace LanternSky;

public enum FoeKind
{
    /// <summary>A copy of the ship, which flies around it and fires.</summary>
    Copy,

    /// <summary>A large and slow one, which fires three shots at once.</summary>
    Warden,

    /// <summary>One that never fires, and flees with a flame.</summary>
    Thief
}

/// <summary>
/// A copy of the ship that the Hush made out of the dark.
/// </summary>
public sealed class Foe(FoeKind kind)
{
    public FoeKind Kind => kind;

    public required Vector3 Position { get; set; }

    public required int Lantern { get; init; }

    public required float Phase { get; set; }

    /// <summary>
    /// Gets if it only helps a boss, so that the lantern does not wait for it.
    /// </summary>
    public bool IsHelper { get; init; }

    public Vector3 Velocity { get; set; } = Vector3.Forward;

    public float Health { get; set; } = kind switch { FoeKind.Copy => 5, FoeKind.Warden => 20, _ => 15 };

    public float Size => kind switch { FoeKind.Copy => 1, FoeKind.Warden => 2, _ => 0.9f };

    /// <summary>Gets how near a shot must pass to hit.</summary>
    public float Reach => kind == FoeKind.Warden ? 13 : 8.5f;

    public float Wait { get; set; }

    /// <summary>Gets or sets the light that a hit leaves, which fades slowly.</summary>
    public float Mark { get; set; }

    public bool IsAwake { get; set; }
}

/// <summary>
/// A part of a boss that can be broken.
/// </summary>
public sealed class Knot(float health, float reach)
{
    public required int Index { get; init; }

    public Vector3 Position { get; set; }

    public float Health { get; set; } = health;

    public float MaxHealth { get; } = health;

    public float Reach => reach;

    public float Wait { get; set; }

    public float Mark { get; set; }
}

/// <summary>
/// One of the great ones of the Hush. It ends when all its knots are broken.
/// </summary>
public sealed class Boss
{
    /// <summary>How much larger than the ship the giant is.</summary>
    public const float GiantSize = 7.5f;

    private const int SegmentCount = 20;
    private const float SegmentLength = 15;
    private const float SerpentSpeed = 82;
    private const float GiantSpeed = 58;

    // holds the places of the wings and of the head of the giant, on the model of the ship
    private static readonly Vector3[] s_giantParts = [new(-2.3f, -0.5f, 0.9f), new(2.3f, -0.5f, 0.9f), new(0, 1.1f, -0.6f)];

    private readonly Vector3 _flame;
    private readonly Vector3[] _body;
    private float _angle;
    private float _time;

    public Boss(BossKind kind, int lantern, Vector3 flame, Land land)
    {
        (Kind, Lantern, _flame) = (kind, lantern, flame);
        Position = flame + new Vector3(220, 20, 0);
        Position = Position with { Y = MathF.Max(Position.Y, land.GetFloor(new Vector2(Position.X, Position.Z)) + 60) };
        _body = kind == BossKind.Serpent ? [.. Enumerable.Range(0, SegmentCount).Select(i => Position + new Vector3(0, 0, i * SegmentLength))] : [];
        Knots = kind switch
        {
            BossKind.Nest => [.. Enumerable.Range(0, 5).Select(i => new Knot(20, 15) { Index = i, Wait = 2 + i })],
            BossKind.Serpent => [.. Enumerable.Range(0, 5).Select(i => new Knot(13, 13) { Index = i, Wait = 2 + i })],
            _ => [.. s_giantParts.Select((_, i) => new Knot(i == 2 ? 44 : 26, 14) { Index = i, Wait = 3 + i })]
        };
        PlaceKnots();
    }

    public BossKind Kind { get; }

    public int Lantern { get; }

    public string Name => Kind switch { BossKind.Nest => "The Nest of the Hush", BossKind.Serpent => "The Long Hush", _ => "The Great Copy" };

    public Vector3 Position { get; private set; }

    public Vector3 Velocity { get; private set; } = Vector3.Forward;

    /// <summary>Gets how far the giant leans.</summary>
    public float Roll { get; private set; }

    public List<Knot> Knots { get; }

    /// <summary>Gets the places along the serpent, from its head.</summary>
    public IReadOnlyList<Vector3> Body => _body;

    public float Mark => Knots.Count == 0 ? 0 : Knots.Max(knot => knot.Mark);

    public Matrix World => Matrix.CreateScale(GiantSize) * Matrix.CreateRotationZ(-Roll) * Matrix.CreateWorld(Position, Vector3.Normalize(Velocity), Vector3.Up);

    /// <summary>
    /// Gets the health that is left, from 0 to 1.
    /// </summary>
    public float GetHealth()
    {
        var total = Kind switch { BossKind.Nest => 100f, BossKind.Serpent => 65, _ => 96 };
        return Knots.Sum(knot => MathF.Max(0, knot.Health)) / total;
    }

    public void Step(Land land, float elapsed)
    {
        _time += elapsed;
        foreach (var knot in Knots)
        {
            knot.Mark = MathF.Max(0, knot.Mark - (elapsed * 1.6f));
        }

        if (Kind != BossKind.Nest)
        {
            Swim(land, elapsed);
        }

        PlaceKnots();
    }

    private void Swim(Land land, float elapsed)
    {
        var (speed, radius) = Kind == BossKind.Serpent ? (SerpentSpeed, 230 + (70 * MathF.Sin(_time * 0.21f))) : (GiantSpeed, 270 + (40 * MathF.Sin(_time * 0.17f)));
        _angle += speed / radius * elapsed;
        var place = _flame + new Vector3(MathF.Cos(_angle) * radius, 26 + (34 * MathF.Sin(_time * 0.43f)), MathF.Sin(_angle) * radius);
        // looks at the ground around, because a mountain rises faster than such a large body
        var floor = Enumerable.Range(-1, 6).Max(i => land.GetFloor(new Vector2(place.X, place.Z) + (new Vector2(Velocity.X, Velocity.Z) * i * 0.5f)));
        place.Y = MathF.Max(place.Y, floor + 34);
        place.Y = MathHelper.Lerp(Position.Y, place.Y, 1 - MathF.Exp(-1.6f * elapsed));
        place.Y = MathF.Max(place.Y, land.GetFloor(new Vector2(place.X, place.Z)) + 32);
        var way = place - Position;
        if (way.LengthSquared() > 0.0001f)
        {
            Velocity = Vector3.Lerp(Velocity, Vector3.Normalize(way) * speed, 1 - MathF.Exp(-3 * elapsed));
        }

        Position = place;
        Roll = 0.38f + (0.1f * MathF.Sin(_time * 0.5f));
        for (var i = 0; i < _body.Length; i++)
        {
            // pulls each part behind the one before it, as a rope does
            var before = i == 0 ? Position : _body[i - 1];
            var away = _body[i] - before;
            var length = i == 0 ? 0 : SegmentLength;
            _body[i] = away.Length() > length ? before + (Vector3.Normalize(away) * length) : _body[i];
        }
    }

    private void PlaceKnots()
    {
        foreach (var knot in Knots)
        {
            var angle = (MathHelper.TwoPi * knot.Index / 5) + (_time * 0.22f);
            knot.Position = Kind switch
            {
                BossKind.Nest => _flame + new Vector3(MathF.Cos(angle) * 105, 14 * MathF.Sin((_time * 0.6f) + (knot.Index * 2.5f)), MathF.Sin(angle) * 105),
                BossKind.Serpent => _body[2 + (knot.Index * 4)],
                _ => Vector3.Transform(s_giantParts[knot.Index], World)
            };
        }
    }
}
