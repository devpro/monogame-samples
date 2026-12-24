using Microsoft.Xna.Framework;

namespace QuietVale;

public enum FighterKind
{
    Hero,
    Neve,
    Minion,
    Rogue,
    Warrior,
    Mage,
    Choirmaster,
    Drifter,
    Bearer,
    Whisperer,
    Lampwarden,
    Digger,
    Shade,
    Hummer,
    Listener,
    Reflection,
    Boarder,
    Harpooner,
    Hauler,
    Captain,
    Basker,
    Dazzler,
    Sentinel,
    Solenne
}

public enum FighterState
{
    Free,
    Asleep,
    Slash,
    Dash,
    Block,
    Cast,
    Prepare,
    Recover,
    Stunned,
    Dead
}

public enum FoeMove
{
    Strike,
    Bolt,
    Sweep,
    Fan,
    Step,
    Call,
    Ring,
    Dark,
    Split,
    Swing,
    Smash,
    Charge,
    Mend,
    Whirl,
    Harpoon,
    Wave,
    Waltz,
    Leap,
    Rays
}

/// <summary>
/// How a kind of enemy fights.
/// </summary>
public sealed record FoeStyle(int Health, int Damage, float Speed, float Reach, float PrepareTime, float RecoverTime, float Size, int Reward)
{
    public static FoeStyle Get(FighterKind kind)
    {
        return kind switch
        {
            FighterKind.Minion => new FoeStyle(42, 10, 3.6f, 1.9f, 0.6f, 0.9f, 0.9f, 9),
            FighterKind.Rogue => new FoeStyle(56, 13, 5.1f, 2, 0.48f, 0.9f, 0.95f, 13),
            FighterKind.Warrior => new FoeStyle(120, 22, 3.1f, 2.4f, 0.75f, 1.1f, 1.15f, 24),
            FighterKind.Mage => new FoeStyle(56, 14, 2.8f, 13, 0.75f, 1.5f, 1, 18),
            FighterKind.Choirmaster => new FoeStyle(2300, 25, 4, 3.4f, 0.68f, 0.7f, 1.75f, 0),
            FighterKind.Drifter => new FoeStyle(74, 14, 3.8f, 1.9f, 0.62f, 0.9f, 0.95f, 14),
            FighterKind.Bearer => new FoeStyle(150, 24, 2.9f, 2.4f, 0.8f, 1.3f, 1.2f, 30),
            FighterKind.Whisperer => new FoeStyle(84, 13, 2.8f, 13, 0.85f, 1.7f, 1, 24),
            FighterKind.Lampwarden => new FoeStyle(3500, 34, 3, 4.6f, 1.05f, 1.45f, 1.8f, 0),
            FighterKind.Digger => new FoeStyle(150, 21, 3.2f, 2.2f, 0.72f, 1.1f, 1.08f, 28),
            FighterKind.Shade => new FoeStyle(100, 16, 5.2f, 2, 0.52f, 0.95f, 0.95f, 24),
            FighterKind.Hummer => new FoeStyle(120, 14, 2.7f, 11, 0.95f, 1.9f, 1, 32),
            FighterKind.Listener => new FoeStyle(4600, 28, 4.3f, 3.3f, 0.68f, 0.7f, 1.5f, 0),
            FighterKind.Reflection => new FoeStyle(260, 16, 4.2f, 2.9f, 0.78f, 1.2f, 1.25f, 30),
            FighterKind.Boarder => new FoeStyle(135, 17, 4.7f, 2, 0.55f, 1, 0.95f, 30),
            FighterKind.Harpooner => new FoeStyle(115, 20, 2.9f, 13, 1, 2, 1, 32),
            FighterKind.Hauler => new FoeStyle(250, 27, 2.8f, 2.5f, 0.95f, 1.5f, 1.22f, 46),
            FighterKind.Captain => new FoeStyle(6600, 32, 3.7f, 3.8f, 0.85f, 1.1f, 1.6f, 0),
            FighterKind.Basker => new FoeStyle(160, 18, 4.2f, 1.9f, 0.58f, 0.95f, 0.95f, 32),
            FighterKind.Dazzler => new FoeStyle(140, 17, 2.8f, 13, 0.85f, 1.8f, 1, 36),
            FighterKind.Sentinel => new FoeStyle(290, 28, 2.9f, 2.5f, 0.85f, 1.4f, 1.24f, 50),
            FighterKind.Solenne => new FoeStyle(8200, 33, 4.4f, 3.6f, 0.66f, 1.5f, 1.45f, 0),
            _ => new FoeStyle(100, 0, 6.6f, 0, 0, 0, 1, 0)
        };
    }
}

/// <summary>
/// Somebody who walks in a land: the hero, the companion or an enemy.
/// </summary>
public sealed class Fighter(FighterKind kind, Vector2 position)
{
    public FighterKind Kind { get; } = kind;

    public FoeStyle Style { get; } = FoeStyle.Get(kind);

    /// <summary>
    /// Gets the place where an enemy waits, and where it goes back.
    /// </summary>
    public Vector2 Home { get; } = position;

    public Vector2 Position { get; set; } = position;

    public Vector2 Facing { get; set; } = new(0, 1);

    public int Health { get; set; } = FoeStyle.Get(kind).Health;

    public int MaxHealth { get; set; } = FoeStyle.Get(kind).Health;

    public FighterState State { get; private set; } = FighterState.Free;

    public float StateTime { get; set; }

    public float StateDuration { get; private set; }

    public FoeMove Attack { get; set; }

    public bool IsMoving { get; set; }

    /// <summary>
    /// Gets or sets if an enemy saw the hero.
    /// </summary>
    public bool IsAngry { get; set; }

    /// <summary>
    /// Gets or sets if this charge already struck the hero, so that it hurts only once.
    /// </summary>
    public bool HasStruck { get; set; }

    /// <summary>
    /// Gets if the axe of the Captain turns now.
    /// </summary>
    public bool IsWhirling => State == FighterState.Dash && Attack == FoeMove.Whirl;

    /// <summary>
    /// Gets or sets which blow of a dance comes now, from zero.
    /// </summary>
    public int Beat { get; set; }

    /// <summary>
    /// Gets or sets the angle of the first ray of light, and the side to which the rays turn.
    /// </summary>
    public float Ray { get; set; }

    public float RaySide { get; set; } = 1;

    public bool IsLeaping => State == FighterState.Dash && Attack == FoeMove.Leap;

    public bool IsShining => State == FighterState.Dash && Attack == FoeMove.Rays;

    public float SlowTime { get; set; }

    public float BurnTime { get; set; }

    /// <summary>
    /// Gets or sets the part of a burn that is not yet a whole point of health.
    /// </summary>
    public float BurnRest { get; set; }

    public bool IsAlive => Health > 0;

    public bool IsFoe => Kind is not (FighterKind.Hero or FighterKind.Neve);

    public bool IsBoss => Kind is FighterKind.Choirmaster or FighterKind.Lampwarden or FighterKind.Listener or FighterKind.Captain or FighterKind.Solenne;

    /// <summary>
    /// Gets if an enemy sleeps on the ground, and not on its feet.
    /// </summary>
    public bool LiesDown => Kind is FighterKind.Minion or FighterKind.Drifter or FighterKind.Basker;

    public bool IsMage => Kind is FighterKind.Mage or FighterKind.Whisperer or FighterKind.Hummer or FighterKind.Harpooner or FighterKind.Dazzler;

    /// <summary>
    /// Gets if a shield stops the blows from the front: it goes down for a blow, and when something shakes its bearer.
    /// </summary>
    public bool IsGuarded => Kind is FighterKind.Bearer or FighterKind.Sentinel && State == FighterState.Free;

    public float Radius => 0.45f * Style.Size;

    /// <summary>
    /// Gets the speed of what this fighter does, which the cold reduces.
    /// </summary>
    public float Pace => SlowTime > 0 ? IsBoss ? 0.75f : 0.45f : 1;

    public void Enter(FighterState state, float duration = 0)
    {
        State = state;
        StateTime = 0;
        StateDuration = duration;
    }

    public void Turn(Vector2 target)
    {
        var way = target - Position;
        if (way.LengthSquared() > 0.0001f)
        {
            Facing = Vector2.Normalize(way);
        }
    }
}
