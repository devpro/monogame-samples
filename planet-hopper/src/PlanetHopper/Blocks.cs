using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// A solid thing that moves, opens or disappears. Its position is the middle of its upper side.
/// </summary>
public abstract class Block
{
    /// <summary>
    /// Gets how far the block has moved in the last step, which carries the hero on it.
    /// </summary>
    public Vector3 Move { get; private set; }

    public Vector3 Top { get; protected set; }

    public abstract BoundingBox Bounds { get; }

    public virtual bool IsSolid => true;

    protected static BoundingBox GetBoard(Vector3 top, float halfWidth, float thickness)
    {
        return new BoundingBox(top - new Vector3(halfWidth, thickness, halfWidth), top + new Vector3(halfWidth, 0, halfWidth));
    }

    protected void MoveTo(Vector3 top)
    {
        (Move, Top) = (top - Top, top);
    }
}

/// <summary>
/// A board that goes from a place to another and back, and is slow at both ends, where the hero gets on.
/// </summary>
public sealed class Ferry : Block
{
    public const float HalfWidth = 1.9f;
    public const float Thickness = 0.8f;

    private readonly Vector3 _from;
    private readonly Vector3 _to;
    private readonly float _period;
    private readonly float _phase;

    /// <summary>
    /// Makes a ferry. The phase goes from 0, which starts at the first place, to 1.
    /// </summary>
    public Ferry(Vector3 from, Vector3 to, float period, float phase = 0)
    {
        (_from, _to, _period, _phase) = (from, to, period, phase);
        Top = FindTop(0);
    }

    public override BoundingBox Bounds => GetBoard(Top, HalfWidth, Thickness);

    public void Update(float time)
    {
        MoveTo(FindTop(time));
    }

    private Vector3 FindTop(float time)
    {
        return Vector3.Lerp(_from, _to, 0.5f - (0.5f * MathF.Cos(((time / _period) + _phase) * MathHelper.TwoPi)));
    }
}

/// <summary>
/// A board that floats on the sea, and goes up and down with the tide.
/// </summary>
public sealed class Raft : Block
{
    public const float HalfWidth = 1.9f;
    public const float Thickness = 0.8f;

    private const float Float = 0.5f;

    public Raft(Vector3 place, float sea)
    {
        Top = place with { Y = sea + Float };
    }

    public override BoundingBox Bounds => GetBoard(Top, HalfWidth, Thickness);

    public void Update(float sea)
    {
        MoveTo(Top with { Y = sea + Float });
    }
}

/// <summary>
/// A stone of one of the two moons. Only the stones of the moon that shines are solid.
/// </summary>
public sealed class MoonStone : Block
{
    public const float HalfWidth = 1.8f;
    public const float Thickness = 0.6f;

    private readonly Course _course;

    public MoonStone(Course course, Vector3 top, bool isAmber)
    {
        (_course, Top, IsAmber) = (course, top, isAmber);
    }

    public bool IsAmber { get; }

    public override bool IsSolid => IsAmber == _course.IsAmberMoon;

    public override BoundingBox Bounds => GetBoard(Top, HalfWidth, Thickness);
}

/// <summary>
/// A bell in a shell, which a spin rings.
/// </summary>
public sealed class Bell(Vector3 position)
{
    public const float Reach = 2.6f;

    public Vector3 Position { get; } = position;

    /// <summary>
    /// Gets the time since the bell was rung, or nothing.
    /// </summary>
    public float? RungTime { get; private set; }

    public bool IsRung => RungTime is not null;

    public void Ring()
    {
        RungTime ??= 0;
    }

    public void Update(float elapsed)
    {
        RungTime += elapsed;
    }
}

/// <summary>
/// A gate that sinks into the ground when all its bells are rung.
/// </summary>
public sealed class Gate : Block
{
    public const float Width = 4;
    public const float Height = 4;

    private const float Depth = 0.5f;
    private const float OpenSpeed = 2;

    private float _opening;

    public Gate(Vector3 foot, IReadOnlyList<Bell> bells)
    {
        Bells = bells;
        Top = foot + new Vector3(0, Height, 0);
    }

    public IReadOnlyList<Bell> Bells { get; }

    public bool IsOpen => Bells.All(bell => bell.IsRung);

    public override bool IsSolid => _opening < Height;

    public override BoundingBox Bounds =>
        new(Top - new Vector3(Width / 2, Height, Depth), Top + new Vector3(Width / 2, 0, Depth));

    public void Update(float elapsed)
    {
        foreach (var bell in Bells)
        {
            bell.Update(elapsed);
        }

        var step = IsOpen && IsSolid ? OpenSpeed * elapsed : 0;
        _opening += step;
        MoveTo(Top - new Vector3(0, step, 0));
    }
}

/// <summary>
/// A hole that blows hot water at a regular pace, and throws a hero that stands in it. It bubbles before it blows.
/// </summary>
public sealed class Geyser(Vector3 position, float phase = 0)
{
    public const float Radius = 1.3f;
    public const float Height = 6;
    public const float Speed = 21;

    private const float Period = 4;
    private const float BlowShare = 0.3f;
    private const float WarnShare = 0.3f;

    private readonly float _phase = phase;
    private float _share;

    public Vector3 Position { get; } = position;

    /// <summary>
    /// Gets how high the water is, from 0 to 1.
    /// </summary>
    public float Strength { get; private set; }

    /// <summary>
    /// Gets how near the next blow is, from 0 to 1.
    /// </summary>
    public float Warning => _share < BlowShare ? 0 : MathHelper.Clamp((_share - 1 + WarnShare) / WarnShare, 0, 1);

    public bool IsBlowing => _share < BlowShare;

    public void Update(float time, float elapsed)
    {
        _share = ((time / Period) + _phase) % 1;
        Strength = MathHelper.Lerp(Strength, IsBlowing ? 1 : 0, 1 - MathF.Exp(-9 * elapsed));
    }
}

/// <summary>
/// A snowball that rolls down a slope.
/// </summary>
public sealed class Snowball(IReadOnlyList<Vector3> way)
{
    public const float Radius = 0.85f;

    private const float Speed = 5.5f;

    private float _distance;

    /// <summary>
    /// Gets the middle of the ball.
    /// </summary>
    public Vector3 Position { get; private set; } = way[0] + new Vector3(0, Radius, 0);

    /// <summary>
    /// Gets how far the ball has turned, in radians.
    /// </summary>
    public float Turn => _distance / Radius;

    /// <summary>
    /// Gets the size, because a ball grows from the snow instead of appearing at once.
    /// </summary>
    public float Size => MathHelper.Clamp(_distance / 2, 0.1f, 1);

    public bool IsOver { get; private set; }

    public void Update(float elapsed)
    {
        _distance += Speed * elapsed;
        var left = _distance;
        for (var i = 1; i < way.Count; i++)
        {
            var (from, to) = (way[i - 1], way[i]);
            var length = Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
            if (left <= length)
            {
                var amount = left / length;
                // falls faster at the end of a drop, as a real ball
                var height = MathHelper.Lerp(from.Y, to.Y, from.Y == to.Y ? 0 : amount * amount);
                var place = Vector3.Lerp(from, to, amount);
                Position = place with { Y = height + (Radius * Size) };
                return;
            }

            left -= length;
        }

        IsOver = true;
    }
}

/// <summary>
/// The top of a slope, which drops a snowball at a regular pace.
/// </summary>
public sealed class SnowDoor(IReadOnlyList<Vector3> way, float period, float phase)
{
    private float _time = period * phase;

    /// <summary>
    /// Gives a new ball when it is time.
    /// </summary>
    public Snowball? Update(float elapsed)
    {
        _time += elapsed;
        if (_time < period)
        {
            return null;
        }

        _time -= period;
        return new Snowball(way);
    }
}
