using Microsoft.Xna.Framework;
using SampleKit.Drawing;

namespace LanternSky;

/// <summary>
/// Collects the triangles of what stands on the ground.
/// </summary>
public sealed class MeshBuilder
{
    private readonly List<GroundVertex> _vertices = [];

    public GroundVertex[] ToArray()
    {
        return [.. _vertices];
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outside)
    {
        Triangle(a, b, c, color, outside);
        Triangle(a, c, d, color, outside);
    }

    /// <summary>
    /// Adds a flat triangle that looks to the given way.
    /// </summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outside)
    {
        var normal = Vector3.Cross(b - a, c - a);
        if (normal.LengthSquared() < 1e-9f)
        {
            return;
        }

        normal.Normalize();
        normal = Vector3.Dot(normal, outside) < 0 ? -normal : normal;
        _vertices.AddRange([new(a, normal, color), new(b, normal, color), new(c, normal, color)]);
    }

    /// <summary>
    /// Adds a round thing from a list of heights and radii, such as a tower or a tree.
    /// </summary>
    public void Turn(Vector3 foot, IReadOnlyList<(float Height, float Radius, Color Color)> rings, int sides, float angle = 0, bool isRound = false)
    {
        for (var i = 1; i < rings.Count; i++)
        {
            var (low, high) = (rings[i - 1], rings[i]);
            var slope = (low.Radius - high.Radius) / MathF.Max(0.001f, MathF.Abs(high.Height - low.Height));
            for (var side = 0; side < sides; side++)
            {
                var (first, next) = (GetWay(side), GetWay(side + 1));
                var (a, b) = (GetPlace(low, first), GetPlace(low, next));
                var (c, d) = (GetPlace(high, next), GetPlace(high, first));
                if (!isRound)
                {
                    Quad(a, b, c, d, high.Color, first + next + new Vector3(0, slope * 2, 0));
                    continue;
                }

                var (one, two) = (Vector3.Normalize(first + new Vector3(0, slope, 0)), Vector3.Normalize(next + new Vector3(0, slope, 0)));
                _vertices.AddRange([new(a, one, high.Color), new(b, two, high.Color), new(c, two, high.Color), new(a, one, high.Color), new(c, two, high.Color), new(d, one, high.Color)]);
            }
        }

        Vector3 GetWay(int side)
        {
            var (sin, cos) = MathF.SinCos(angle + (MathHelper.TwoPi * (side % sides) / sides));
            return new Vector3(cos, 0, sin);
        }

        Vector3 GetPlace((float Height, float Radius, Color Color) ring, Vector3 way)
        {
            return foot + (way * ring.Radius) + new Vector3(0, ring.Height, 0);
        }
    }

    public void Box(Vector3 foot, Vector3 size, float yaw, Color color)
    {
        var turn = Matrix.CreateRotationY(yaw);
        var (right, back) = (turn.Right * size.X / 2, turn.Backward * size.Z / 2);
        var up = new Vector3(0, size.Y, 0);
        foreach (var (way, side) in ((Vector3, Vector3)[])[(right, back), (-right, back), (back, right), (-back, right)])
        {
            Quad(foot + way - side, foot + way + side, foot + way + side + up, foot + way - side + up, color, way);
        }

        Quad(foot - right - back + up, foot + right - back + up, foot + right + back + up, foot - right + back + up, color, Vector3.Up);
    }

    /// <summary>
    /// Adds a roof with two sides over a box.
    /// </summary>
    public void Roof(Vector3 foot, Vector3 size, float yaw, Color color)
    {
        var turn = Matrix.CreateRotationY(yaw);
        var (right, back) = (turn.Right * size.X / 2, turn.Backward * size.Z / 2);
        var up = new Vector3(0, size.Y, 0);
        foreach (var way in (Vector3[])[right, -right])
        {
            Quad(foot + way - back, foot + way + back, foot + back + up, foot - back + up, color, way + Vector3.Up);
        }

        foreach (var way in (Vector3[])[back, -back])
        {
            Triangle(foot + way - right, foot + way + right, foot + way + up, color, way);
        }
    }
}
