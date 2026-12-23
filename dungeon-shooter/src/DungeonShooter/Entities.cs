using Microsoft.Xna.Framework;

namespace DungeonShooter;

public enum MonsterKind
{
    Minion,
    Rogue,
    Mage,
    Warrior,
    King
}

public enum MonsterState
{
    Asleep,
    Rising,
    Chasing,
    Attacking,
    Hurt,
    Dead
}

/// <summary>
/// The strength of a kind of monster. Its speed is in meters per second.
/// </summary>
public sealed record MonsterStats(float Health, float Speed, float Damage, float Reach, float Radius, float Height)
{
    public static MonsterStats Get(MonsterKind kind)
    {
        return kind switch
        {
            MonsterKind.Minion => new MonsterStats(40, 4.6f, 7, 1.9f, 0.5f, 2),
            MonsterKind.Rogue => new MonsterStats(45, 6.4f, 9, 2, 0.5f, 2.2f),
            MonsterKind.Mage => new MonsterStats(55, 3.4f, 11, 0, 0.5f, 2.3f),
            MonsterKind.Warrior => new MonsterStats(150, 3.8f, 20, 2.3f, 0.65f, 2.5f),
            _ => new MonsterStats(1100, 4.4f, 26, 3.4f, 1.05f, 4)
        };
    }
}

public sealed class Monster(MonsterKind kind, Vector2 position)
{
    public MonsterKind Kind { get; } = kind;

    public MonsterStats Stats { get; } = MonsterStats.Get(kind);

    public Vector2 Position { get; set; } = position;

    /// <summary>
    /// Gets or sets the yaw. Zero looks at -Z, and a positive angle turns left.
    /// </summary>
    public float Heading { get; set; }

    public float Health { get; set; } = MonsterStats.Get(kind).Health;

    public MonsterState State { get; set; }

    /// <summary>
    /// Gets or sets the time spent in the state.
    /// </summary>
    public float StateTime { get; set; }

    public float Reload { get; set; }

    public bool HasStruck { get; set; }

    public bool HasCalled { get; set; }

    public bool IsAlive => State != MonsterState.Dead;
}

public enum WeaponKind
{
    Blaster,
    Repeater,
    Staff
}

/// <summary>
/// A weapon. The interval is in seconds, and the spread in radians.
/// </summary>
public sealed record Weapon(string Name, float Damage, float Interval, float Spread, int MaxAmmo)
{
    public static Weapon Get(WeaponKind kind)
    {
        return kind switch
        {
            WeaponKind.Blaster => new Weapon("Blaster", 22, 0.34f, 0, 0),
            WeaponKind.Repeater => new Weapon("Repeater", 12, 0.09f, 0.03f, 200),
            _ => new Weapon("Staff", 110, 0.85f, 0, 20)
        };
    }
}

public sealed class Projectile(Vector3 position, Vector3 velocity, float damage, bool isFromPlayer)
{
    public Vector3 Position { get; set; } = position;

    public Vector3 Velocity { get; } = velocity;

    public float Damage { get; } = damage;

    public bool IsFromPlayer { get; } = isFromPlayer;
}

public enum PickupKind
{
    Health,
    Ammo,
    Repeater,
    Staff,
    Key
}

public sealed record Pickup(PickupKind Kind, Vector2 Position);

public sealed class Barrel(Vector2 position)
{
    public const float Radius = 0.6f;
    public const float Height = 1.3f;

    public Vector2 Position { get; } = position;

    /// <summary>
    /// Gets or sets the time before the barrel explodes, once it is hit.
    /// </summary>
    public float? Fuse { get; set; }
}
