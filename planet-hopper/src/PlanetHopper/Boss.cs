using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// A ring that runs over the ground after a stomp.
/// </summary>
public sealed class Wave(Vector3 center)
{
    public const float Reach = 13;
    public const float HalfWidth = 0.4f;

    private const float Speed = 6;

    public Vector3 Center { get; } = center;

    public float Radius { get; private set; } = 1.5f;

    public void Update(float elapsed)
    {
        Radius += Speed * elapsed;
    }
}

/// <summary>
/// The giant at the end of a planet. It loses three hits, then it is calm and lets the ship leave.
/// </summary>
public abstract class Boss(Vector3 home, Action<AdventureEventKind, Vector3> report)
{
    public const int MaxHealth = 3;

    private readonly List<Wave> _waves = [];

    public abstract string Name { get; }

    /// <summary>
    /// Gets how to beat it, in one sentence.
    /// </summary>
    public abstract string Hint { get; }

    public abstract bool IsAwake { get; }

    public abstract bool IsCalm { get; }

    public Vector3 Home { get; } = home;

    public Vector3 Position { get; protected set; } = home;

    public float Heading { get; protected set; } = MathHelper.Pi;

    /// <summary>
    /// Gets the number of hits that are left.
    /// </summary>
    public int Health { get; protected set; } = MaxHealth;

    /// <summary>
    /// Gets the direction of the eyes.
    /// </summary>
    public Vector3 Ahead => new(-MathF.Sin(Heading), 0, -MathF.Cos(Heading));

    public IReadOnlyList<Wave> Waves => _waves;

    /// <summary>
    /// Gets the box that would hide the hero from the camera, if there is one.
    /// </summary>
    public virtual BoundingBox? Bounds => null;

    /// <summary>
    /// Gets the walls that belong to the boss.
    /// </summary>
    public virtual IReadOnlyList<BoundingBox> Solids => [];

    /// <summary>
    /// Gets how high the boss has called the sea.
    /// </summary>
    public virtual float Flood => 0;

    /// <summary>
    /// Gets the place that a bubble looks for, if there is one.
    /// </summary>
    public virtual Vector3? BubbleTarget => null;

    /// <summary>
    /// Moves the boss, and gives the place that has hurt the hero, if any.
    /// </summary>
    public abstract Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed);

    protected static Vector2 Flat(Vector3 value)
    {
        return new Vector2(value.X, value.Z);
    }

    protected void Report(AdventureEventKind kind, Vector3 position)
    {
        report(kind, position);
    }

    protected void AddWave(Vector3 center)
    {
        _waves.Add(new Wave(center));
    }

    /// <summary>
    /// Moves the waves, and tells if one has hurt the hero.
    /// </summary>
    protected bool MoveWaves(Hero hero, float elapsed)
    {
        var isHurt = false;
        foreach (var wave in _waves)
        {
            wave.Update(elapsed);
            var isLow = MathF.Abs(hero.Position.Y - wave.Center.Y) < 0.35f;
            isHurt |= isLow && MathF.Abs(Vector2.Distance(Flat(hero.Position), Flat(wave.Center)) - wave.Radius) < Wave.HalfWidth;
        }

        _waves.RemoveAll(wave => wave.Radius > Wave.Reach);
        return isHurt;
    }

    /// <summary>
    /// Turns the eyes to a place, at a speed where 3 is slow and 8 is fast.
    /// </summary>
    protected void Face(Vector3 place, float speed, float elapsed)
    {
        var offset = Flat(place - Position);
        if (offset.Length() > 0.3f)
        {
            var turn = MathHelper.WrapAngle(MathF.Atan2(-offset.X, -offset.Y) - Heading);
            Heading = MathHelper.WrapAngle(Heading + (turn * (1 - MathF.Exp(-speed * elapsed))));
        }
    }

    /// <summary>
    /// Pushes the hero out of a round body, which would hide it. Tells if they touch.
    /// </summary>
    protected bool KeepOut(Hero hero, IReadOnlyList<BoundingBox> solids, float radius, float height)
    {
        var offset = Flat(hero.Position - Position);
        var distance = offset.Length();
        var reach = radius + Hero.HalfWidth;
        if (distance > reach || hero.Position.Y > Position.Y + height || hero.Position.Y + Hero.Height < Position.Y)
        {
            return false;
        }

        var shift = (distance > 0.01f ? offset / distance : Vector2.UnitY) * (reach - distance);
        hero.Shift(new Vector3(shift.X, 0, shift.Y), solids);
        return true;
    }

    protected void ClearWaves()
    {
        _waves.Clear();
    }
}

/// <summary>
/// A boss that is always in one state, such as asleep or tired.
/// </summary>
public abstract class Boss<TState> : Boss
    where TState : struct, Enum
{
    private readonly TState _asleep;
    private readonly TState _calm;

    protected Boss(Vector3 home, Action<AdventureEventKind, Vector3> report, TState asleep, TState calm)
        : base(home, report)
    {
        (_asleep, _calm, State) = (asleep, calm, asleep);
    }

    public TState State { get; private set; }

    /// <summary>
    /// Gets the time since the state has changed.
    /// </summary>
    public float Time { get; protected set; }

    public override bool IsAwake => !State.Equals(_asleep) && !State.Equals(_calm);

    public override bool IsCalm => State.Equals(_calm);

    protected void Enter(TState state)
    {
        (State, Time) = (state, 0);
    }

    protected bool EnterAfter(float time, TState state)
    {
        if (Time < time)
        {
            return false;
        }

        Enter(state);
        return true;
    }

    protected void Wake(TState state)
    {
        Enter(state);
        Report(AdventureEventKind.BossAwake, Position);
    }

    /// <summary>
    /// Takes one hit away. The boss is calm after the last one.
    /// </summary>
    protected void LoseHealth(Vector3 place, TState hurt)
    {
        Health--;
        ClearWaves();
        Enter(Health > 0 ? hurt : _calm);
        Report(Health > 0 ? AdventureEventKind.BossHit : AdventureEventKind.BossCalmed, place);
    }
}
