using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum CreatureKind
{
    Hero,
    Minion,
    Rogue,
    Warrior
}

public enum CreatureState
{
    Ready,
    Preparing,
    Slashing,
    Spinning,
    Dashing,
    Recovering,
    Stunned
}

/// <summary>
/// How a kind of monster fights. The times are in seconds, and the distances in tiles.
/// </summary>
public sealed record FightStyle(float Speed, float PrepareTime, float RecoverTime, float Reach, bool IsSteady);

public sealed class Creature(CreatureKind kind, Point tile, int health, int attack)
{
    /// <summary>
    /// Gets half the width of a creature, which must fit in a corridor of one tile.
    /// </summary>
    public const float Radius = 0.3f;

    private static readonly FightStyle s_minion = new(2.3f, 0.6f, 0.8f, 1, false);
    private static readonly FightStyle s_rogue = new(3, 0.5f, 0.7f, 1.1f, false);
    private static readonly FightStyle s_warrior = new(1.8f, 0.85f, 1.1f, 1.45f, true);

    public CreatureKind Kind { get; } = kind;

    /// <summary>
    /// Gets or sets the position in tiles, where a whole number is the center of a tile.
    /// </summary>
    public Vector2 Position { get; set; } = tile.ToVector2();

    public Point Tile => new((int)MathF.Round(Position.X), (int)MathF.Round(Position.Y));

    public Vector2 Facing { get; set; } = Vector2.UnitY;

    public CreatureState State { get; private set; }

    public float StateTime { get; private set; }

    public float StateDuration { get; private set; }

    /// <summary>
    /// Gets how far the state is, from 0 to 1.
    /// </summary>
    public float Progress => StateDuration > 0 ? MathHelper.Clamp(StateTime / StateDuration, 0, 1) : 1;

    public bool IsMoving { get; set; }

    public int Health { get; set; } = health;

    public int MaxHealth { get; set; } = health;

    public int Attack { get; set; } = attack;

    public bool IsAlive => Health > 0;

    public FightStyle Style => Kind switch
    {
        CreatureKind.Rogue => s_rogue,
        CreatureKind.Warrior => s_warrior,
        _ => s_minion
    };

    internal Vector2 Push { get; set; }

    internal float AlertTime { get; set; }

    /// <summary>
    /// Gets or sets the time without another stun, so that quick blows cannot hold a monster forever.
    /// </summary>
    internal float SteadyTime { get; set; }

    internal bool HasStruck { get; set; }

    public static Creature CreateMonster(CreatureKind kind, Point tile)
    {
        return kind switch
        {
            CreatureKind.Minion => new Creature(kind, tile, 7, 2),
            CreatureKind.Rogue => new Creature(kind, tile, 11, 3),
            CreatureKind.Warrior => new Creature(kind, tile, 22, 5),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    internal void Enter(CreatureState state, float duration)
    {
        (State, StateTime, StateDuration, HasStruck) = (state, 0, duration, false);
    }

    internal void PassTime(float elapsed)
    {
        StateTime += elapsed;
        AlertTime -= elapsed;
        SteadyTime -= elapsed;
    }
}
