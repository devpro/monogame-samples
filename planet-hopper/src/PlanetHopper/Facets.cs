using Microsoft.Xna.Framework;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Draws the round parts of the creatures with facets, because no pack holds these creatures.
/// </summary>
public sealed class Facets(Shapes shapes)
{
    private const int Sides = 10;
    private const int Rings = 6;

    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(0.5f, 1, 0.35f));
    private static readonly Color s_eye = new(236, 214, 160);

    public static Color Pupil { get; } = new(34, 28, 44);

    public void Box(Matrix world, Vector3 center, Vector3 size, Color color)
    {
        shapes.Box(Matrix.CreateTranslation(center) * world, size, color);
    }

    /// <summary>
    /// Draws a bar between two points of a body, such as a leg.
    /// </summary>
    public void Bar(Matrix world, Vector3 from, Vector3 to, float width, Color color)
    {
        var way = to - from;
        var length = way.Length();
        if (length < 0.001f)
        {
            return;
        }

        way /= length;
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > 0.9f ? Vector3.UnitX : Vector3.Up));
        var turn = Matrix.Identity;
        (turn.Right, turn.Up, turn.Backward) = (side, Vector3.Cross(side, way), -way);
        shapes.Box(turn * Matrix.CreateTranslation((from + to) / 2) * world, new Vector3(width, width, length), color);
    }

    /// <summary>
    /// Draws a thin surface that is lit from above, such as a wing or a fin.
    /// </summary>
    public void Sheet(Matrix world, Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        shapes.Triangle(Vector3.Transform(a, world), Vector3.Transform(b, world), Vector3.Transform(c, world), color);
    }

    /// <summary>
    /// Draws a cone with its foot at a place, such as a horn or a tooth.
    /// </summary>
    public void Cone(Matrix world, Vector3 foot, Vector3 tip, float radius, Color color, int sides = 7)
    {
        var way = Vector3.Normalize(tip - foot);
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > 0.9f ? Vector3.UnitX : Vector3.Up));
        var other = Vector3.Cross(side, way);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (GetPoint(i), GetPoint(i + 1));
            var normal = Vector3.TransformNormal(Vector3.Normalize(a + b - (foot * 2)), world);
            var light = 0.6f + (0.45f * MathF.Max(0, Vector3.Dot(Vector3.Normalize(normal), s_sun)));
            Sheet(world, a, b, tip, new Color(color.ToVector3() * light));
        }

        Vector3 GetPoint(int i)
        {
            var angle = i * MathHelper.TwoPi / sides;
            return foot + (((side * MathF.Cos(angle)) + (other * MathF.Sin(angle))) * radius);
        }
    }

    public void Eyes(Matrix world, float aside, float height, float depth, float size, bool isAngry)
    {
        for (var side = -1; side <= 1; side += 2)
        {
            var center = new Vector3(side * aside, height, depth);
            Ball(world, center, new Vector3(size, size * (isAngry ? 0.75f : 1), size * 0.6f), s_eye);
            Ball(world, center + new Vector3(0, 0, -size * 0.45f), new Vector3(size * 0.45f, size * 0.5f, size * 0.35f), Pupil);
        }
    }

    public void Leaf(Matrix world, Vector3 foot, float lean, Color color)
    {
        var tip = foot + new Vector3(MathF.Sin(lean) * 0.45f, MathF.Cos(lean) * 0.35f, 0);
        var middle = Vector3.Lerp(foot, tip, 0.55f);
        var (a, b) = (Vector3.Transform(foot, world), Vector3.Transform(tip, world));
        shapes.Triangle(a, Vector3.Transform(middle + new Vector3(0, 0.03f, 0.13f), world), b, color);
        shapes.Triangle(a, Vector3.Transform(middle + new Vector3(0, 0.03f, -0.13f), world), b, new Color(color.ToVector3() * 0.8f));
    }

    /// <summary>
    /// Draws a ball. The detail multiplies the facets, because a big ball would look like a box.
    /// </summary>
    public void Ball(Matrix world, Vector3 center, Vector3 radius, Color color, int detail = 1)
    {
        for (var ring = 0; ring < Rings * detail; ring++)
        {
            for (var side = 0; side < Sides * detail; side++)
            {
                var (a, b) = (GetPoint(ring, side), GetPoint(ring, side + 1));
                var (c, d) = (GetPoint(ring + 1, side + 1), GetPoint(ring + 1, side));
                // divides by the radius, because a flat ball shows more of its top to the sun
                var normal = Vector3.TransformNormal((a + b + c + d) / radius, world);
                var light = 0.55f + (0.5f * MathF.Max(0, Vector3.Dot(Vector3.Normalize(normal), s_sun)));
                shapes.Quad(Place(a), Place(b), Place(c), Place(d), new Color(color.ToVector3() * light));
            }
        }

        Vector3 Place(Vector3 point)
        {
            return Vector3.Transform(center + (point * radius), world);
        }

        Vector3 GetPoint(int ring, int side)
        {
            var (tilt, turn) = (ring * MathHelper.Pi / (Rings * detail), side * MathHelper.TwoPi / (Sides * detail));
            return new Vector3(MathF.Sin(tilt) * MathF.Cos(turn), MathF.Cos(tilt), MathF.Sin(tilt) * MathF.Sin(turn));
        }
    }
}
