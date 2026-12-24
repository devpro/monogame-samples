using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum ShotKind
{
    Bolt,
    Bomb,
    Crumb,
    Record,
    Bee,
    Comet,
    Dart,
    Orb,
    Rocket,
    Mud,
    Snowball
}

/// <summary>
/// Something that flies until it hits. A shot of the hero knows its weapon, which learns from the hit.
/// </summary>
public sealed class Shot(ShotKind kind, Vector3 place, Vector3 speed, float damage)
{
    public ShotKind Kind { get; } = kind;

    public Vector3 Place { get; set; } = place;

    public Vector3 Speed { get; set; } = speed;

    public float Damage { get; } = damage;

    public float Weight { get; init; }

    public float Blast { get; init; }

    public float Life { get; set; } = 4;

    public float Age { get; set; }

    public bool IsFoe { get; init; }

    public Weapon? Weapon { get; init; }

    public Target? Goal { get; set; }

    public bool IsOver { get; set; }
}

/// <summary>
/// A circle that runs over the ground from a heavy blow. A jump goes over it.
/// </summary>
public sealed class Wave(Vector3 center, float speed, float reach, float damage)
{
    public const float Height = 0.9f;

    public Vector3 Center { get; } = center;

    public float Radius { get; private set; } = 1.5f;

    public float Reach { get; } = reach;

    public float Damage { get; } = damage;

    public bool HasHit { get; set; }

    public bool IsOver => Radius > Reach;

    public void Update(float elapsed)
    {
        Radius += speed * elapsed;
    }
}

public sealed class Jukebox(Vector3 place, float life)
{
    public const float Reach = 9;

    public Vector3 Place { get; } = place;

    public float Life { get; set; } = life;
}

public enum LootKind
{
    Cog,
    Health,
    Ammo,
    Glass
}

/// <summary>
/// Something to collect. It jumps out, waits a moment, then flies to the hero.
/// </summary>
public sealed class Loot(LootKind kind, Vector3 place, Vector3 speed, int value)
{
    public LootKind Kind { get; } = kind;

    public Vector3 Place { get; set; } = place;

    public Vector3 Speed { get; set; } = speed;

    public int Value { get; } = value;

    public float Age { get; set; }
}
