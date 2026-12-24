using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Anything that the weapons of the hero can hit.
/// </summary>
public abstract class Target(float health)
{
    public Vector3 Position { get; set; }

    public float Heading { get; set; }

    public float Health { get; protected set; } = health;

    public float MaxHealth { get; } = health;

    public abstract Vector3 Center { get; }

    public abstract float Radius { get; }

    /// <summary>
    /// Gets the time since the last hit, to show it on the body.
    /// </summary>
    public float SinceHit { get; set; } = 1;

    /// <summary>
    /// Gets or sets the time that is left to dance.
    /// </summary>
    public float DanceLeft { get; set; }

    public virtual bool IsAlive => Health > 0;

    /// <summary>
    /// Gets if the player can aim at it now.
    /// </summary>
    public virtual bool CanBeAimed => IsAlive;

    /// <summary>
    /// Gets the part of a hit that counts. A shield makes it small, and a weak moment makes it large.
    /// </summary>
    public virtual float Weakness => 1;

    /// <summary>
    /// Takes a hit, and returns the damage that counts.
    /// </summary>
    public virtual float Hurt(float damage)
    {
        var real = MathF.Min(Health, damage * Weakness);
        Health -= real;
        SinceHit = 0;
        return real;
    }

    public void TurnTo(Vector3 place, float speed, float elapsed)
    {
        var way = place - Position;
        var turn = MathHelper.WrapAngle(MathF.Atan2(-way.X, -way.Z) - Heading);
        Heading = MathHelper.WrapAngle(Heading + MathHelper.Clamp(turn, -speed * elapsed, speed * elapsed));
    }

    public Vector3 GetForward()
    {
        return new Vector3(-MathF.Sin(Heading), 0, -MathF.Cos(Heading));
    }
}

/// <summary>
/// A red barrel, which bursts and hurts everybody around it except the hero.
/// </summary>
public sealed class Barrel : Target
{
    public Barrel(Vector3 place)
        : base(1)
    {
        Position = place;
    }

    public override Vector3 Center => Position + new Vector3(0, 0.6f, 0);

    public override float Radius => 0.6f;
}

/// <summary>
/// A lamp that any hit lights.
/// </summary>
public sealed class Lamp : Target
{
    public Lamp(LampSpot spot)
        : base(1)
    {
        (Spot, Position) = (spot, spot.Place);
    }

    public LampSpot Spot { get; }

    public bool IsLit => !IsAlive;

    public override Vector3 Center => Position + new Vector3(0, 1.5f, 0);

    public override float Radius => 0.8f;

    public void Light()
    {
        Health = 0;
    }
}

/// <summary>
/// A wooden crate with cogs inside.
/// </summary>
public sealed class Crate : Target
{
    public Crate(Vector3 place)
        : base(1)
    {
        Position = place;
    }

    public override Vector3 Center => Position + new Vector3(0, 0.55f, 0);

    public override float Radius => 0.75f;

    // leaves the help of the aim to the enemies
    public override bool CanBeAimed => false;
}
