using Microsoft.Xna.Framework;

namespace Rogue3D;

public static class Directions
{
    public static readonly Point Up = new(0, -1);
    public static readonly Point Down = new(0, 1);
    public static readonly Point Left = new(-1, 0);
    public static readonly Point Right = new(1, 0);
    public static readonly Point[] All = [Up, Down, Left, Right];
}
