using Microsoft.Xna.Framework;

namespace CometKarts;

/// <summary>
/// A closed road over hills, made of points on a smooth curve.
/// </summary>
public sealed class Track
{
    public const float HalfWidth = 8.5f;

    // keeps the land a little under the road, so that it never shows through
    public const float LandDepth = 0.5f;

    private const int SamplesPerCorner = 24;

    // is wider than the pace of the points, because the road would go down in small steps
    private const float SmoothArea = 30;

    private readonly Vector2[] _points;
    private readonly float[] _heights;

    public Track(World world)
    {
        World = world;
        var corners = world.Corners;
        _points = new Vector2[corners.Length * SamplesPerCorner];
        _heights = new float[_points.Length];
        for (var i = 0; i < _points.Length; i++)
        {
            var corner = i / SamplesPerCorner;
            var point = Vector3.CatmullRom(
                GetCorner(corner - 1), GetCorner(corner), GetCorner(corner + 1), GetCorner(corner + 2), i % SamplesPerCorner / (float)SamplesPerCorner);
            (_points[i], _heights[i]) = (new Vector2(point.X, point.Z), point.Y);
        }

        Vector3 GetCorner(int index)
        {
            return corners[(index + corners.Length) % corners.Length];
        }
    }

    public World World { get; }

    public int Count => _points.Length;

    /// <summary>
    /// Gets a point of the center line. The index wraps, so that the last point is followed by the first.
    /// </summary>
    public Vector2 this[int index] => _points[Wrap(index)];

    public Vector2 GetDirection(int index)
    {
        return Vector2.Normalize(this[index + 1] - this[index - 1]);
    }

    public Vector2 GetRight(int index)
    {
        var direction = GetDirection(index);
        return new Vector2(-direction.Y, direction.X);
    }

    public int FindNearest(Vector2 position)
    {
        var nearest = 0;
        for (var i = 1; i < Count; i++)
        {
            if (Vector2.DistanceSquared(position, _points[i]) < Vector2.DistanceSquared(position, _points[nearest]))
            {
                nearest = i;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Finds how far a position is on the right of the center line. A negative number is on the left.
    /// </summary>
    public float GetSide(Vector2 position)
    {
        var nearest = FindNearest(position);
        return Vector2.Dot(position - _points[nearest], GetRight(nearest));
    }

    public float GetDistance(Vector2 position)
    {
        return Vector2.Distance(position, _points[FindNearest(position)]);
    }

    /// <summary>
    /// Gets the height of the hills. Each point of the road counts more when it is near, so that the land joins the road smoothly.
    /// </summary>
    public float GetHeight(Vector2 position)
    {
        var (sum, total) = (0f, 0f);
        for (var i = 0; i < Count; i++)
        {
            var near = 1 / (Vector2.DistanceSquared(position, _points[i]) + SmoothArea);
            sum += _heights[i] * near * near;
            total += near * near;
        }

        return sum / total;
    }

    /// <summary>
    /// Gets the height where a kart stands: on the road, or a little lower on the land.
    /// </summary>
    public float GetGround(Vector2 position)
    {
        return GetHeight(position) - (LandDepth * MathHelper.SmoothStep(0, 1, MathHelper.Clamp((GetDistance(position) - HalfWidth) / 3, 0, 1)));
    }

    public int Wrap(int index)
    {
        return ((index % Count) + Count) % Count;
    }
}
