using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Knows the height of the land: a meadow that climbs to a gorge, and the crag of the keep behind it. North is toward a lower Z.
/// </summary>
public static class Land
{
    /// <summary>
    /// Is the height of the court and of the bridge.
    /// </summary>
    public const float KeepHeight = 30;

    public const float BridgeHalfWidth = 3.8f;
    public const float BridgeStart = 2;
    public const float BridgeEnd = -45;

    // stops the knight before the land becomes a cliff, up or down
    private const float SteepestStep = 1.05f;

    private static readonly float[] s_siteHeights = [.. Ruins.Sites.Select(site => GetWildHeight(site.Middle.X, site.Middle.Y))];

    private const float West = -120;
    private const float East = 110;
    private const float South = 232;
    private const float North = -240;

    /// <summary>
    /// Is the place where the knight begins.
    /// </summary>
    public static Vector2 Start { get; } = new(GetPath(206), 206);

    /// <summary>
    /// Gets where the middle of the path is, at a distance from the keep.
    /// </summary>
    public static float GetPath(float z)
    {
        var free = Ease(12, 70, z);
        return ((24 * MathF.Sin(z * 0.026f)) + (9 * MathF.Sin((z * 0.061f) + 1.2f))) * free;
    }

    /// <summary>
    /// Tells from 0 to 1 how much a place belongs to the path.
    /// </summary>
    public static float GetPathShare(float x, float z)
    {
        return z < BridgeStart - 4 ? 0 : 1 - Ease(1.6f, 3.6f, MathF.Abs(x - GetPath(z)));
    }

    /// <summary>
    /// Gets the height of the ground itself, without the bridge.
    /// </summary>
    public static float GetHeight(float x, float z)
    {
        var height = GetWildHeight(x, z);
        for (var i = 0; i < Ruins.Sites.Count; i++)
        {
            var (middle, radius) = Ruins.Sites[i];
            var share = Ease(radius + 10, radius, Vector2.Distance(middle, new Vector2(x, z)));
            if (share > 0)
            {
                height = MathHelper.Lerp(height, s_siteHeights[i], share);
            }
        }

        return height;
    }

    /// <summary>
    /// Tells if the ground was made flat here for a ruin.
    /// </summary>
    public static bool IsOnSite(float x, float z)
    {
        return Ruins.Sites.Any(site => Vector2.Distance(site.Middle, new Vector2(x, z)) < site.Radius);
    }

    /// <summary>
    /// Gets the height that the ground had before the ruins.
    /// </summary>
    public static float GetWildHeight(float x, float z)
    {
        var climb = 3 + (27 * Ease(225, 8, z));
        var side = MathF.Abs(x - GetPath(z));
        var hills = ((Noise.Get(x * 0.021f, z * 0.021f) - 0.5f) * 13) + ((Noise.Get((x * 0.062f) + 40, z * 0.062f) - 0.5f) * 3.4f);
        var height = climb + (hills * Ease(3, 34, side) * Ease(4, 40, z));

        // raises a wall of rock in the west, and lets the land fall into the mist in the east
        var rough = (Noise.Get(z * 0.03f, x * 0.02f) - 0.5f) * 34;
        var rise = Ease(-70 + rough, -118 + rough, x) * Ease(-30, 30, z);
        var ridges = 1 - MathF.Abs((2 * Noise.Get(x * 0.045f, (z * 0.045f) + 9)) - 1);
        var cracks = 1 - MathF.Abs((2 * Noise.Get((x * 0.13f) + 5, z * 0.13f)) - 1);
        height += rise * (34 + (ridges * 30) + (cracks * 8));
        height -= 62 * Ease(74 + rough, 104 + rough, x);
        // rounds off the start of the way with a high bank
        height += 24 * Ease(214, 240, z);

        // cuts the gorge, then raises the crag of the keep
        var shake = (Noise.Get(x * 0.05f, 7) - 0.5f) * 9;
        var isOver = z < -20;
        var cliff = isOver ? Ease(-37 + (shake * 0.4f), -26 + shake, z) : Ease(1 + (shake * 0.4f), -9 + shake, z);
        var plateau = z > -20 ? height : GetCrag(x, z);
        var bottom = -26 + (Noise.Get(x * 0.03f, z * 0.05f) * 10);
        return MathHelper.Lerp(plateau, MathF.Min(plateau, bottom), cliff);
    }

    /// <summary>
    /// Gets the height where a foot stands, on the bridge too.
    /// </summary>
    public static float GetFloor(float x, float z)
    {
        if (Depths.Contains(x))
        {
            return Depths.GetFloor(x, z);
        }

        var isOnBridge = MathF.Abs(x) <= BridgeHalfWidth && z is <= BridgeStart and >= BridgeEnd;
        return isOnBridge ? MathF.Max(KeepHeight, GetHeight(x, z)) : GetHeight(x, z);
    }

    public static Vector3 GetNormal(float x, float z)
    {
        return GetNormal(x, z, GetHeight);
    }

    /// <summary>
    /// Gets the slope that the ground had before the ruins.
    /// </summary>
    public static Vector3 GetWildNormal(float x, float z)
    {
        return GetNormal(x, z, GetWildHeight);
    }

    /// <summary>
    /// Tells if a foot can go from one place to another close to it, without a climb or a fall.
    /// </summary>
    public static bool CanStep(Vector2 from, Vector2 to)
    {
        // leaves the borders of the depths to their walls
        if (!Depths.Contains(to) && (to.X is < West or > East || to.Y is < North or > South))
        {
            return false;
        }

        // looks a little farther than the step, because a very short one hides a cliff
        var way = to - from;
        if (way.LengthSquared() < 1e-8f)
        {
            return true;
        }

        var ahead = from + (Vector2.Normalize(way) * MathF.Max(way.Length(), 0.35f));
        var climb = GetFloor(ahead.X, ahead.Y) - GetFloor(from.X, from.Y);
        return MathF.Abs(climb) <= SteepestStep * Vector2.Distance(from, ahead);
    }

    /// <summary>
    /// Goes smoothly from 0 to 1 between two values, in either direction.
    /// </summary>
    public static float Ease(float from, float to, float value)
    {
        var amount = MathHelper.Clamp((value - from) / (to - from), 0, 1);
        return amount * amount * (3 - (2 * amount));
    }

    private static Vector3 GetNormal(float x, float z, Func<float, float, float> getHeight)
    {
        const float step = 0.8f;
        return Vector3.Normalize(new Vector3(
            getHeight(x - step, z) - getHeight(x + step, z), 2 * step, getHeight(x, z - step) - getHeight(x, z + step)));
    }

    private static float GetCrag(float x, float z)
    {
        var shake = (Noise.Get(x * 0.04f, z * 0.04f) - 0.5f) * 16;
        var side = Ease(70 + shake, 92 + shake, MathF.Abs(x));
        var back = Ease(-196 + shake, -222 + shake, z);
        return MathHelper.Lerp(KeepHeight, -30, MathF.Max(side, back));
    }
}
