using Microsoft.Xna.Framework;

namespace SpaceShooter;

public enum EnemyKind
{
    Asteroid,
    Drone,
    Fighter
}

public enum BonusKind
{
    Repair,
    Weapon
}

public sealed class Enemy(EnemyKind kind, Vector3 position, float phase)
{
    public EnemyKind Kind { get; } = kind;

    /// <summary>
    /// Gets the center of the path. A drone and a fighter swing around it.
    /// </summary>
    public Vector3 Anchor { get; set; } = position;

    public Vector3 Position { get; set; } = position;

    public float Phase { get; } = phase;

    public float Age { get; set; }

    public float Reload { get; set; } = 1;

    public int Health { get; set; } = GetHealth(kind);

    public float Radius => Kind == EnemyKind.Asteroid ? 1.6f : 1.2f;

    public int Score => GetHealth(Kind) * 50;

    private static int GetHealth(EnemyKind kind)
    {
        return kind switch
        {
            EnemyKind.Asteroid => 3,
            EnemyKind.Fighter => 2,
            _ => 1
        };
    }
}

public sealed class Shot(Vector3 position, Vector3 velocity)
{
    public Vector3 Position { get; set; } = position;

    public Vector3 Velocity { get; } = velocity;

    public bool IsSpent { get; set; }
}

public sealed class Bonus(BonusKind kind, Vector3 position)
{
    public BonusKind Kind { get; } = kind;

    public Vector3 Position { get; set; } = position;
}

public readonly record struct Explosion(Vector3 Position, bool IsLarge);
