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
            DrawPuffcap(creature, world, time, new Color(138, 104, 158));
        }
    }

    /// <summary>
    /// Draws a jellyfish, whose bell breathes on the water.
    /// </summary>
    public void DrawJellyfish(Vector3 top, float time)
    {
        var breath = MathF.Sin(time * 1.6f) * 0.06f;
        var world = Matrix.CreateTranslation(top);
        Ball(world, new Vector3(0, -0.7f, 0), new Vector3(1.45f + breath, 0.7f - (breath * 0.5f), 1.45f + breath), new Color(172, 112, 140), 2);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * MathHelper.TwoPi / 6;
            Ball(world, new Vector3(MathF.Cos(angle) * 0.8f, -0.16f, MathF.Sin(angle) * 0.8f), new Vector3(0.2f, 0.09f, 0.2f), new Color(214, 176, 168));
        }
    }

    /// <summary>
    /// Draws the stall and its keeper, a big friendly puffcap.
    /// </summary>
    public void DrawStall(Vector3 foot, float time)
    {
        var wood = new Color(112, 82, 74);
        Box(new Vector3(0, 0.45f, 0.45f), new Vector3(2.5f, 0.9f, 0.45f), wood);
        Box(new Vector3(0, 0.94f, 0.45f), new Vector3(2.7f, 0.1f, 0.6f), new Color(150, 116, 92));
        for (var side = -1; side <= 1; side += 2)
        {
            Box(new Vector3(side * 1.2f, 1.15f, 0.6f), new Vector3(0.1f, 2.3f, 0.1f), wood);
            Box(new Vector3(side * 1.2f, 1.3f, -0.6f), new Vector3(0.1f, 2.6f, 0.1f), wood);
        }

        const int stripes = 7;
        for (var i = 0; i < stripes; i++)
        {
            var x = (i - (stripes / 2)) * 0.42f;
            var color = i % 2 == 0 ? new Color(84, 142, 140) : new Color(196, 182, 160);
            var tilt = Matrix.CreateRotationX(0.22f) * Matrix.CreateTranslation(foot + new Vector3(x, 2.45f, 0.1f));
            shapes.Box(tilt, new Vector3(0.42f, 0.08f, 1.8f), color);
        }

        // shows the goods on the counter
        DrawDrone(foot + new Vector3(0.85f, 1.25f, 0.45f), time * 0.3f, 0.6f);
        Ball(Matrix.CreateTranslation(foot), new Vector3(-0.85f, 1.12f, 0.45f), new Vector3(0.14f), new Color(190, 92, 98));

        var keeper = new Creature(CreatureKind.Puffcap, foot);
        var world = Matrix.CreateScale(1.5f) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(foot + new Vector3(0, 0.45f, -0.25f));
        DrawPuffcap(keeper, world, time, new Color(92, 146, 142));

        void Box(Vector3 center, Vector3 size, Color color)
        {
            shapes.Box(foot + center, size, color);
        }
    }

    /// <summary>
    /// Draws the drone, a round lantern beetle under two wings that turn.
    /// </summary>
    public void DrawDrone(Vector3 center, float time, float scale = 1)
    {
        var world = Matrix.CreateScale(scale) * Matrix.CreateRotationY(time) * Matrix.CreateTranslation(center + new Vector3(0, MathF.Sin(time * 3) * 0.06f * scale, 0));
        Ball(world, Vector3.Zero, new Vector3(0.3f, 0.26f, 0.34f), new Color(196, 152, 84));
        Ball(world, new Vector3(0, -0.1f, 0), new Vector3(0.22f, 0.24f, 0.24f), new Color(224, 206, 164));
        Eyes(world, 0.12f, 0.05f, -0.28f, 0.08f, false);
        var blades = Matrix.CreateRotationY(time * 6) * Matrix.CreateTranslation(0, 0.36f, 0) * world;
        shapes.Box(blades, new Vector3(1, 0.03f, 0.12f), new Color(104, 132, 146));
        shapes.Box(blades, new Vector3(0.12f, 0.03f, 1), new Color(104, 132, 146));
    }

    /// <summary>
    /// Draws the Grandmoss. Its garden has one flower for each hit that is left, and blooms again when it is calm.
    /// </summary>
    public void DrawBoss(Boss boss, float time)
    {
        var isClosed = boss.State is BossState.Asleep or BossState.Calm;
        var stride = boss.State == BossState.Walking ? MathF.Sin(time * 4) : 0;
        // rises slowly and falls at once, which tells when to jump
        var lift = boss.State == BossState.Rearing ? MathF.Pow(boss.Time / Boss.RearTime, 2) * 0.9f : 0;
        var tilt = boss.State switch
        {
            BossState.Shaking => MathF.Sin(boss.Time * 14) * 0.08f,
            BossState.Hurt => MathF.Sin(boss.Time * 6) * 0.12f * MathF.Exp(-boss.Time),
            _ => stride * 0.05f
        };
        var breath = 1 + (MathF.Sin(time * (isClosed ? 1.2f : 2.4f)) * 0.015f);
        var world = Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position);
        var body = Matrix.CreateScale(1, breath, 1) * Matrix.CreateRotationZ(tilt) * Matrix.CreateTranslation(0, lift, 0) * world;

        var foot = new Color(56, 72, 92);
        Ball(world, new Vector3(-1.1f, 0.4f + (lift * 0.7f) + (MathF.Max(0, stride) * 0.35f), -0.5f), new Vector3(0.75f, 0.45f, 0.95f), foot, 2);
        Ball(world, new Vector3(1.1f, 0.4f + (lift * 0.7f) + (MathF.Max(0, -stride) * 0.35f), -0.5f), new Vector3(0.75f, 0.45f, 0.95f), foot, 2);
        Ball(body, new Vector3(0, 2.1f, 0), new Vector3(2.2f, 1.75f, 2.05f), new Color(80, 104, 126), 2);
        Ball(body, new Vector3(0, 3, 0.2f), new Vector3(1.95f, 1.15f, 1.8f), new Color(84, 130, 98), 2);
        // hangs a beard of moss under the eyes
        Ball(body, new Vector3(0, 1.45f, -1.65f), new Vector3(0.95f, 0.6f, 0.5f), new Color(104, 146, 104));

        for (var i = 0; i < 9; i++)
        {
            var angle = i * 2.4f;
            var distance = 0.55f + (i * 0.11f);
            var place = new Vector3(MathF.Cos(angle) * distance, 4.1f - (distance * distance * 0.35f), 0.2f + (MathF.Sin(angle) * distance));
            Leaf(Matrix.CreateScale(2) * Matrix.CreateTranslation(place) * body, Vector3.Zero, (MathF.Sin(time + i) * 0.15f) + (i % 2 == 0 ? 0.4f : -0.4f),
                i % 3 == 0 ? new Color(128, 162, 96) : new Color(96, 146, 100));
        }

        var flowers = boss.State == BossState.Calm ? Boss.MaxHealth : boss.Health;
        for (var i = 0; i < flowers; i++)
        {
            var angle = (i * MathHelper.TwoPi / Boss.MaxHealth) + 0.5f;
            DrawFlower(body, new Vector3(MathF.Cos(angle) * 0.7f, 4, 0.2f + (MathF.Sin(angle) * 0.7f)), time + i);
        }

        if (isClosed)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                Ball(body, new Vector3(side * 0.72f, 2.35f, -1.86f), new Vector3(0.36f, 0.06f, 0.12f), s_pupil);
            }
        }
        else
        {
            Eyes(body, 0.72f, 2.4f, -1.8f, 0.4f, boss.State != BossState.Hurt);
        }
    }

    private void DrawFlower(Matrix body, Vector3 foot, float time)
    {
        var world = Matrix.CreateRotationZ(MathF.Sin(time * 1.5f) * 0.12f) * Matrix.CreateTranslation(foot) * body;
        shapes.Box(Matrix.CreateTranslation(0, 0.25f, 0) * world, new Vector3(0.07f, 0.6f, 0.07f), new Color(104, 146, 96));
        for (var i = 0; i < 5; i++)
        {
            var angle = i * MathHelper.TwoPi / 5;
            Ball(world, new Vector3(MathF.Cos(angle) * 0.25f, 0.6f, MathF.Sin(angle) * 0.25f), new Vector3(0.2f, 0.08f, 0.2f), new Color(202, 122, 142));
        }

        Ball(world, new Vector3(0, 0.65f, 0), new Vector3(0.15f, 0.12f, 0.15f), new Color(222, 190, 110));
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

    private void DrawPuffcap(Creature creature, Matrix world, float time, Color cap)
    {
        // swells before it blows, which tells the player to move
        var swell = 1 + (creature.Breath * 0.4f) + (MathF.Sin(time * 2) * 0.03f);
        Ball(world, new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.36f, 0.3f), new Color(196, 178, 160));
        Ball(world, new Vector3(0, 0.78f, 0), new Vector3(0.62f * swell, 0.34f * swell, 0.62f * swell), cap);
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

    /// <summary>
    /// Draws a ball. The detail multiplies the facets, because a big ball would look like a box.
    /// </summary>
    private void Ball(Matrix world, Vector3 center, Vector3 radius, Color color, int detail = 1)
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
