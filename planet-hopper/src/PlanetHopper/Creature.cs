using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum CreatureKind
{
    /// <summary>
    /// Is a mossy boulder on two feet, which walks after the hero.
    /// </summary>
    Grumble,

    /// <summary>
    /// Is a mushroom that stays in its place and blows spores.
    /// </summary>
    Puffcap
}

public enum CreatureState
{
    Calm,
    Angry,
    Thrown,
    Bubbled
}

public sealed class Creature(CreatureKind kind, Vector3 home)
{
    public const float Radius = 0.6f;
    public const float Height = 1.1f;

    public CreatureKind Kind { get; } = kind;

    public Vector3 Home { get; } = home;

    /// <summary>
    /// Gets whether the boss has dropped it. Such a creature holds no coin, because the boss drops them without end.
    /// </summary>
    public bool IsMinion { get; init; }

    /// <summary>
    /// Gets or sets the middle of the feet.
    /// </summary>
    public Vector3 Position { get; set; } = home;

    public Vector3 Velocity { get; set; }

    public CreatureState State { get; private set; }

    /// <summary>
    /// Gets or sets the time since the state has changed.
    /// </summary>
    public float Time { get; set; }

    /// <summary>
    /// Gets or sets the direction, as the one of the hero.
    /// </summary>
    public float Heading { get; set; } = MathHelper.Pi;

    public int Health { get; set; } = kind == CreatureKind.Grumble ? 2 : 1;

    /// <summary>
    /// Gets or sets the time during which a new hit is ignored, so that one spin hits once.
    /// </summary>
    public float HitPause { get; set; }

    /// <summary>
    /// Gets or sets how much a puffcap has swollen. It blows at 1.
    /// </summary>
    public float Breath { get; set; }

    public Vector3 Center => Position + new Vector3(0, Height / 2, 0);

    public void Enter(CreatureState state)
    {
        if (State != state)
        {
            (State, Time) = (state, 0);
        }
    }
}

/// <summary>
/// A bubble of the hero or a spore of a puffcap, which flies straight.
/// </summary>
public sealed class Shot(Vector3 position, Vector3 velocity, float life)
{
    public Vector3 Position { get; private set; } = position;

    public float Life { get; set; } = life;

    public void Update(float elapsed)
    {
        Position += velocity * elapsed;
        Life -= elapsed;
    }
}

/// <summary>
/// The helper of the hero. It hovers, and the creatures look at it instead of the hero.
/// </summary>
public sealed class Drone(Vector3 position, float life)
{
    public Vector3 Position { get; } = position;

    public float Life { get; set; } = life;

    /// <summary>
    /// Gets or sets whether a creature has looked at it, which counts as one use.
    /// </summary>
    public bool IsNoticed { get; set; }
}
