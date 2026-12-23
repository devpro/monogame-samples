using Microsoft.Xna.Framework;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Draws the creatures of this world with facets, because no pack holds them.
/// </summary>
public sealed class CreatureView(Shapes shapes)
{
    private const int Sides = 10;
    private const int Rings = 6;

    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(0.5f, 1, 0.35f));
    private static readonly Color s_eye = new(236, 214, 160);
    private static readonly Color s_pupil = new(34, 28, 44);

    /// <summary>
    /// Draws a creature. The time moves its body.
    /// </summary>
    public void Draw(Creature creature, float time)
    {
        var isBubbled = creature.State == CreatureState.Bubbled;
        var wobble = creature.State is CreatureState.Thrown or CreatureState.Bubbled ? MathF.Sin(time * 5) * 0.35f : 0;
        var world = Matrix.CreateScale(isBubbled ? 0.85f : 1) * Matrix.CreateRotationZ(wobble)
            * Matrix.CreateRotationY(creature.Heading) * Matrix.CreateTranslation(creature.Position);
        if (creature.Kind == CreatureKind.Grumble)
        {
            DrawGrumble(creature, world, time);
        }
        else
        {
            DrawPuffcap(creature, world, time);
        }
    }

    private void DrawGrumble(Creature creature, Matrix world, float time)
    {
        var pace = creature.State == CreatureState.Angry ? 11 : 5;
        var stride = MathF.Sin(time * pace);
        var stone = new Color(86, 124, 134);
        var moss = new Color(92, 142, 96);
        var foot = new Color(62, 84, 98);
        // rocks from one foot to the other
        var body = Matrix.CreateRotationZ(stride * 0.09f) * Matrix.CreateTranslation(0, MathF.Abs(stride) * 0.05f, 0) * world;
        Ball(world, new Vector3(-0.27f, 0.12f + (MathF.Max(0, stride) * 0.12f), -0.06f), new Vector3(0.2f, 0.13f, 0.28f), foot);
        Ball(world, new Vector3(0.27f, 0.12f + (MathF.Max(0, -stride) * 0.12f), -0.06f), new Vector3(0.2f, 0.13f, 0.28f), foot);
        Ball(body, new Vector3(0, 0.58f, 0), new Vector3(0.6f, 0.46f, 0.54f), stone);
        Ball(body, new Vector3(0, 0.83f, 0.06f), new Vector3(0.5f, 0.29f, 0.45f), moss);
        Leaf(body, new Vector3(0, 1.08f, 0.05f), 0.5f + (stride * 0.1f), moss);
        Leaf(body, new Vector3(0, 1.08f, 0.05f), -0.6f + (stride * 0.1f), new Color(118, 160, 98));
        Eyes(body, 0.2f, 0.62f, -0.47f, 0.13f, creature.State == CreatureState.Angry);
    }

    private void DrawPuffcap(Creature creature, Matrix world, float time)
    {
        // swells before it blows, which tells the player to move
        var swell = 1 + (creature.Breath * 0.4f) + (MathF.Sin(time * 2) * 0.03f);
        Ball(world, new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.36f, 0.3f), new Color(196, 178, 160));
        Ball(world, new Vector3(0, 0.78f, 0), new Vector3(0.62f * swell, 0.34f * swell, 0.62f * swell), new Color(138, 104, 158));
        for (var i = 0; i < 5; i++)
        {
            var angle = (i * MathHelper.TwoPi / 5) + 0.3f;
            var spot = new Vector3(MathF.Cos(angle) * 0.4f * swell, 0.78f + (0.24f * swell), MathF.Sin(angle) * 0.4f * swell);
            Ball(world, spot, new Vector3(0.1f, 0.07f, 0.1f), new Color(206, 184, 140));
        }

        Eyes(world, 0.13f, 0.4f, -0.26f, 0.09f, creature.State == CreatureState.Angry);
    }

    private void Eyes(Matrix world, float aside, float height, float depth, float size, bool isAngry)
    {
        for (var side = -1; side <= 1; side += 2)
        {
            var center = new Vector3(side * aside, height, depth);
            Ball(world, center, new Vector3(size, size * (isAngry ? 0.75f : 1), size * 0.6f), s_eye);
            Ball(world, center + new Vector3(0, 0, -size * 0.45f), new Vector3(size * 0.45f, size * 0.5f, size * 0.35f), s_pupil);
        }
    }

    private void Leaf(Matrix world, Vector3 foot, float lean, Color color)
    {
        var tip = foot + new Vector3(MathF.Sin(lean) * 0.45f, MathF.Cos(lean) * 0.35f, 0);
        var middle = Vector3.Lerp(foot, tip, 0.55f);
        var (a, b) = (Vector3.Transform(foot, world), Vector3.Transform(tip, world));
        shapes.Triangle(a, Vector3.Transform(middle + new Vector3(0, 0.03f, 0.13f), world), b, color);
        shapes.Triangle(a, Vector3.Transform(middle + new Vector3(0, 0.03f, -0.13f), world), b, new Color(color.ToVector3() * 0.8f));
    }

    private void Ball(Matrix world, Vector3 center, Vector3 radius, Color color)
    {
        for (var ring = 0; ring < Rings; ring++)
        {
            for (var side = 0; side < Sides; side++)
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

        static Vector3 GetPoint(int ring, int side)
        {
            var (tilt, turn) = (ring * MathHelper.Pi / Rings, side * MathHelper.TwoPi / Sides);
            return new Vector3(MathF.Sin(tilt) * MathF.Cos(turn), MathF.Cos(tilt), MathF.Sin(tilt) * MathF.Sin(turn));
        }
    }
}
