using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// Takes the triangles of a solid, to draw them now or to keep them in a mesh.
/// </summary>
public delegate void TriangleSink(Vector3 a, Vector3 b, Vector3 c, Color color);

/// <summary>
/// Makes simple solids with flat colors, lit by a low sun.
/// </summary>
public static class Solids
{
    private static readonly Vector3 s_light = Vector3.Normalize(new Vector3(0.45f, 0.8f, 0.35f));

    public static Color Shade(Color color, Vector3 normal)
    {
        // keeps the dark sides visible, because black shapes are hard to read in the evening
        var light = 0.62f + (0.38f * MathF.Max(0, Vector3.Dot(normal, s_light)));
        return new Color(color.ToVector3() * light);
    }

    /// <summary>
    /// Makes a cone, a column or a wheel that stands on the origin of its world matrix.
    /// </summary>
    public static void Column(TriangleSink sink, Matrix world, float bottom, float top, float height, int sides, Color color, bool isClosed = true)
    {
        for (var i = 0; i < sides; i++)
        {
            var (from, to) = (i * MathHelper.TwoPi / sides, (i + 1) * MathHelper.TwoPi / sides);
            var (start, end) = (new Vector3(MathF.Cos(from), 0, MathF.Sin(from)), new Vector3(MathF.Cos(to), 0, MathF.Sin(to)));
            var slope = new Vector3(0, (bottom - top) / height, 0);
            var shade = Shade(color, Vector3.Normalize(Vector3.TransformNormal(Vector3.Normalize(start + end) + slope, world)));
            var up = new Vector3(0, height, 0);
            var (a, b) = (Vector3.Transform(start * bottom, world), Vector3.Transform(end * bottom, world));
            var (c, d) = (Vector3.Transform((end * top) + up, world), Vector3.Transform((start * top) + up, world));
            sink(a, b, c, shade);
            if (top > 0)
            {
                sink(a, c, d, shade);
            }

            if (isClosed)
            {
                sink(Vector3.Transform(up, world), c, d, Shade(color, Vector3.Normalize(world.Up)));
                sink(Vector3.Transform(Vector3.Zero, world), a, b, Shade(color, -Vector3.Normalize(world.Up)));
            }
        }
    }

    /// <summary>
    /// Makes a cube of size 1 around the origin of its world matrix, which can stretch it.
    /// </summary>
    public static void Box(TriangleSink sink, Matrix world, Color color)
    {
        foreach (var normal in new[] { Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward })
        {
            var side = new Vector3(normal.Y, normal.Z, normal.X);
            var other = Vector3.Cross(normal, side);
            var (a, b) = (Get(side + other), Get(side - other));
            var (c, d) = (Get(-side - other), Get(other - side));
            var shade = Shade(color, Vector3.Normalize(Vector3.TransformNormal(normal, world)));
            sink(a, b, c, shade);
            sink(a, c, d, shade);

            Vector3 Get(Vector3 corner) => Vector3.Transform((normal + corner) / 2, world);
        }
    }

    /// <summary>
    /// Makes a ball around the origin of its world matrix, which can also flatten it.
    /// </summary>
    public static void Ball(TriangleSink sink, Matrix world, Color color, int sides = 8)
    {
        var rings = sides / 2;
        for (var ring = 0; ring < rings; ring++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (GetPoint(ring, i), GetPoint(ring, i + 1));
                var (c, d) = (GetPoint(ring + 1, i + 1), GetPoint(ring + 1, i));
                var shade = Shade(color, Vector3.Normalize(Vector3.TransformNormal(a + b + c + d, world)));
                (a, b, c, d) = (Vector3.Transform(a, world), Vector3.Transform(b, world), Vector3.Transform(c, world), Vector3.Transform(d, world));
                sink(a, b, c, shade);
                sink(a, c, d, shade);
            }
        }

        Vector3 GetPoint(int ring, int side)
        {
            var (tilt, turn) = (ring * MathHelper.Pi / rings, side * MathHelper.TwoPi / sides);
            return new Vector3(MathF.Sin(tilt) * MathF.Cos(turn), MathF.Cos(tilt), MathF.Sin(tilt) * MathF.Sin(turn));
        }
    }
}
