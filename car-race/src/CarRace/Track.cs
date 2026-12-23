using Microsoft.Xna.Framework;

namespace CarRace;

/// <summary>
/// A closed road, made of points at a regular pace on a smooth curve.
/// </summary>
public sealed class Track
{
    public const float HalfWidth = 7;

    private const int SamplesPerCorner = 24;

    private static readonly Vector2[] s_corners =
    [
        new(80, 40), new(80, -20), new(70, -75), new(20, -80), new(5, -35), new(-30, -25), new(-50, -75),
        new(-100, -60), new(-105, 0), new(-60, 25), new(-70, 75), new(-10, 85), new(15, 45), new(50, 85)
    ];

    private readonly Vector2[] _points;

    public Track()
    {
        _points = new Vector2[s_corners.Length * SamplesPerCorner];
        for (var i = 0; i < _points.Length; i++)
        {
            var corner = i / SamplesPerCorner;
            _points[i] = Vector2.CatmullRom(
                GetCorner(corner - 1), GetCorner(corner), GetCorner(corner + 1), GetCorner(corner + 2),
                i % SamplesPerCorner / (float)SamplesPerCorner);
        }
    }

    public int Count => _points.Length;

    /// <summary>
    /// Gets a point of the center line. The index wraps, so that the last point is followed by the first.
    /// </summary>
    public Vector2 this[int index] => _points[((index % Count) + Count) % Count];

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

    public float GetDistance(Vector2 position)
    {
        return Vector2.Distance(position, _points[FindNearest(position)]);
    }

    private static Vector2 GetCorner(int index)
    {
        return s_corners[(index + s_corners.Length) % s_corners.Length];
    }
}
