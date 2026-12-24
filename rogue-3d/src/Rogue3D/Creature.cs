using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum CreatureKind
{
    Hero,
    Minion,
    Rogue,
    Warrior,
    Archer,
    Warden,
    Reaver,
    Stalker,
    King
}

public enum CreatureState
{
    Ready,
    Preparing,
    Slashing,
    Spinning,
    Dashing,
    Blocking,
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

    // is the reach of its bow, not of its arms
    private static readonly FightStyle s_archer = new(2, 0.95f, 1.5f, 7, false);

    private static readonly FightStyle s_warden = new(1.7f, 0, 0, 0, true);
    private static readonly FightStyle s_reaver = new(2.2f, 0, 0, 0, true);
    private static readonly FightStyle s_stalker = new(2.9f, 0, 0, 0, true);
    private static readonly FightStyle s_king = new(1.5f, 0, 0, 0, true);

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

    public bool IsBoss => Kind is CreatureKind.Warden or CreatureKind.Reaver or CreatureKind.Stalker or CreatureKind.King;

    public string Name => Kind switch
    {
        CreatureKind.Warden => "The Warden",
        CreatureKind.Reaver => "The Reaver",
        CreatureKind.Stalker => "The Stalker",
        CreatureKind.King => "The Ashen King",
        _ => $"The {Kind}"
    };

    /// <summary>
    /// Gets half the room that the creature takes among the others. The walls do not use it.
    /// </summary>
    public float Size => IsBoss ? 0.55f : 0.31f;

    /// <summary>
    /// Gets if a boss fights. It waits until the hero enters its room.
    /// </summary>
    public bool IsAwake { get; internal set; }

    public BossMove? Move { get; internal set; }

    /// <summary>
    /// Gets how often a boss called for help.
    /// </summary>
    public int Calls { get; internal set; }

    public FightStyle Style => Kind switch
    {
        CreatureKind.Rogue => s_rogue,
        CreatureKind.Warrior => s_warrior,
        CreatureKind.Archer => s_archer,
        CreatureKind.Warden => s_warden,
        CreatureKind.Reaver => s_reaver,
        CreatureKind.Stalker => s_stalker,
        CreatureKind.King => s_king,
        _ => s_minion
    };

    internal Vector2 Push { get; set; }

    internal float AlertTime { get; set; }

    /// <summary>
    /// Gets or sets the time without another stun, so that quick blows cannot hold a monster forever.
    /// </summary>
    internal float SteadyTime { get; set; }

    internal bool HasStruck { get; set; }

    /// <summary>
    /// Gets or sets when a turning blade strikes again, in the time of the state.
    /// </summary>
    internal float NextBlow { get; set; }

    public static Creature CreateMonster(CreatureKind kind, Point tile)
    {
        return kind switch
        {
            CreatureKind.Minion => new Creature(kind, tile, 7, 2),
            CreatureKind.Rogue => new Creature(kind, tile, 11, 3),
            CreatureKind.Warrior => new Creature(kind, tile, 22, 5),
            CreatureKind.Archer => new Creature(kind, tile, 9, 3),
            CreatureKind.Warden => new Creature(kind, tile, 130, 6),
            CreatureKind.Reaver => new Creature(kind, tile, 180, 8),
            CreatureKind.Stalker => new Creature(kind, tile, 270, 11),
            CreatureKind.King => new Creature(kind, tile, 480, 13),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    internal void Enter(CreatureState state, float duration)
    {
        (State, StateTime, StateDuration, HasStruck, NextBlow) = (state, 0, duration, false, 0);
    }

    internal void PassTime(float elapsed)
    {
        StateTime += elapsed;
        AlertTime -= elapsed;
        SteadyTime -= elapsed;
    }
}
