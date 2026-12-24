using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// A land in the sea: round places, and the ways between them.
/// </summary>
public abstract class SeaLand : Land
{
    public override bool HasSea => true;

    protected override bool HasWater => false;

    /// <summary>
    /// Gets the round places of dry ground.
    /// </summary>
    protected abstract (Vector2 Center, float Radius)[] Halls { get; }

    protected virtual float HalfWay => 4.6f;

    public override bool IsOpen(Vector2 point, bool isGateOpen)
    {
        return base.IsOpen(point, isGateOpen) && GetShore(point) < -0.7f;
    }

    /// <summary>
    /// Gets the distance to the sea: it is negative on the ground, and positive in the water.
    /// </summary>
    protected virtual float GetShore(Vector2 point)
    {
        // keeps the way of the gate narrow, as the gate is
        var way = GetPathDistance(point) - (MathF.Abs(point.Y - RidgeY) < 9 ? 3.6f : HalfWay);
        var hall = float.MaxValue;
        foreach (var (center, radius) in Halls)
        {
            hall = MathF.Min(hall, Vector2.Distance(point, center) - radius);
        }

        hall += Noise(point / 6) * 1.2f;
        // rounds the corners, because a thin blade of water would hold the hero
        const float round = 4;
        var share = MathHelper.Clamp(0.5f + ((way - hall) / (2 * round)), 0, 1);
        return MathHelper.Lerp(way, hall, share) - (round * share * (1 - share));
    }
}
