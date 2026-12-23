using Microsoft.Xna.Framework;

namespace CometKarts;

public enum Item
{
    Turbo,
    Comet,
    Jelly,
    Bubble,
    Hourglass
}

/// <summary>
/// A box that gives an item, and comes back after a while.
/// </summary>
public sealed class ItemBox(Vector2 position)
{
    public Vector2 Position { get; } = position;

    /// <summary>
    /// Gets the time before the box is back.
    /// </summary>
    public float Delay { get; internal set; }

    public bool IsReady => Delay <= 0;
}

/// <summary>
/// A comet that follows the road, then turns to the kart that it hunts.
/// </summary>
public sealed class Comet(Racer owner, Racer? target, Vector2 position, Vector2 direction)
{
    public const float Speed = 50;
    public const float HuntSpeed = 34;

    public Racer Owner { get; } = owner;

    public Racer? Target { get; } = target;

    public Vector2 Position { get; internal set; } = position;

    public Vector2 Direction { get; internal set; } = direction;

    public float Age { get; internal set; }

    public bool IsGone { get; internal set; }
}

/// <summary>
/// A jelly that stays on the road until a kart slips on it.
/// </summary>
public sealed class Jelly(Racer owner, Vector2 position)
{
    public Racer Owner { get; } = owner;

    public Vector2 Position { get; } = position;

    public float Age { get; internal set; }

    public bool IsGone { get; internal set; }
}
