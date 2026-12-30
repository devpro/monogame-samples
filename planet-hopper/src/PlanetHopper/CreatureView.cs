using Microsoft.Xna.Framework;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Draws the small creatures, the stall and the drone.
/// </summary>
public sealed class CreatureView(Shapes shapes)
{
    private readonly Facets _facets = new(shapes);

    /// <summary>
    /// Draws a creature. The time moves its body.
    /// </summary>
    public void Draw(Creature creature, float time)
    {
        var isBubbled = creature.State == CreatureState.Bubbled;
        var wobble = creature.State is CreatureState.Thrown or CreatureState.Bubbled ? MathF.Sin(time * 5) * 0.35f : 0;
        var world = Matrix.CreateScale(isBubbled ? 0.85f : 1) * Matrix.CreateRotationZ(wobble)
            * Matrix.CreateRotationY(creature.Heading) * Matrix.CreateTranslation(creature.Position);
        switch (creature.Kind)
        {
            case CreatureKind.Grumble:
                DrawGrumble(creature, world, time);
                break;
            case CreatureKind.Tumbler:
                DrawTumbler(creature, world, time);
                break;
            case CreatureKind.Flutter:
                DrawFlutter(creature, world, time);
                break;
            case CreatureKind.Shade:
                DrawShade(creature, world, time);
                break;
            case CreatureKind.Curler:
                DrawCurler(creature, world, time);
                break;
            case CreatureKind.Clam:
                DrawClam(creature, world);
                break;
            case CreatureKind.Puffling:
                DrawPuffling(creature, world, time);
                break;
            default:
                DrawPuffcap(creature, world, time, new Color(138, 104, 158));
                break;
        }
    }

    /// <summary>
    /// Draws a jellyfish, whose bell breathes on the water.
    /// </summary>
    public void DrawJellyfish(Vector3 top, float time)
    {
        var breath = MathF.Sin(time * 1.6f) * 0.06f;
        var world = Matrix.CreateTranslation(top);
        _facets.Ball(world, new Vector3(0, -0.7f, 0), new Vector3(1.45f + breath, 0.7f - (breath * 0.5f), 1.45f + breath), new Color(172, 112, 140), 2);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * MathHelper.TwoPi / 6;
            _facets.Ball(world, new Vector3(MathF.Cos(angle) * 0.8f, -0.16f, MathF.Sin(angle) * 0.8f), new Vector3(0.2f, 0.09f, 0.2f), new Color(214, 176, 168));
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
        _facets.Ball(Matrix.CreateTranslation(foot), new Vector3(-0.85f, 1.12f, 0.45f), new Vector3(0.14f), new Color(190, 92, 98));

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
        _facets.Ball(world, Vector3.Zero, new Vector3(0.3f, 0.26f, 0.34f), new Color(196, 152, 84));
        _facets.Ball(world, new Vector3(0, -0.1f, 0), new Vector3(0.22f, 0.24f, 0.24f), new Color(224, 206, 164));
        _facets.Eyes(world, 0.12f, 0.05f, -0.28f, 0.08f, false);
        var blades = Matrix.CreateRotationY(time * 6) * Matrix.CreateTranslation(0, 0.36f, 0) * world;
        shapes.Box(blades, new Vector3(1, 0.03f, 0.12f), new Color(104, 132, 146));
        shapes.Box(blades, new Vector3(0.12f, 0.03f, 1), new Color(104, 132, 146));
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
        _facets.Ball(world, new Vector3(-0.27f, 0.12f + (MathF.Max(0, stride) * 0.12f), -0.06f), new Vector3(0.2f, 0.13f, 0.28f), foot);
        _facets.Ball(world, new Vector3(0.27f, 0.12f + (MathF.Max(0, -stride) * 0.12f), -0.06f), new Vector3(0.2f, 0.13f, 0.28f), foot);
        _facets.Ball(body, new Vector3(0, 0.58f, 0), new Vector3(0.6f, 0.46f, 0.54f), stone);
        _facets.Ball(body, new Vector3(0, 0.83f, 0.06f), new Vector3(0.5f, 0.29f, 0.45f), moss);
        _facets.Leaf(body, new Vector3(0, 1.08f, 0.05f), 0.5f + (stride * 0.1f), moss);
        _facets.Leaf(body, new Vector3(0, 1.08f, 0.05f), -0.6f + (stride * 0.1f), new Color(118, 160, 98));
        _facets.Eyes(body, 0.2f, 0.62f, -0.47f, 0.13f, creature.State == CreatureState.Angry);
    }

    private void DrawPuffcap(Creature creature, Matrix world, float time, Color cap)
    {
        // swells before it blows, which tells the player to move
        var swell = 1 + (creature.Breath * 0.4f) + (MathF.Sin(time * 2) * 0.03f);
        _facets.Ball(world, new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.36f, 0.3f), new Color(196, 178, 160));
        _facets.Ball(world, new Vector3(0, 0.78f, 0), new Vector3(0.62f * swell, 0.34f * swell, 0.62f * swell), cap);
        for (var i = 0; i < 5; i++)
        {
            var angle = (i * MathHelper.TwoPi / 5) + 0.3f;
            var spot = new Vector3(MathF.Cos(angle) * 0.4f * swell, 0.78f + (0.24f * swell), MathF.Sin(angle) * 0.4f * swell);
            _facets.Ball(world, spot, new Vector3(0.1f, 0.07f, 0.1f), new Color(206, 184, 140));
        }

        _facets.Eyes(world, 0.13f, 0.4f, -0.26f, 0.09f, creature.State == CreatureState.Angry);
    }

    private void DrawTumbler(Creature creature, Matrix world, float time)
    {
        var plate = new Color(172, 108, 74);
        var dark = new Color(104, 70, 62);
        var isBall = creature.Rush > 0 || creature.Breath > 0.25f;
        if (isBall)
        {
            // turns on the spot before it leaves
            var turn = -time * (creature.Rush > 0 ? 16 : 5 + (creature.Breath * 9));
            var ball = Matrix.CreateRotationX(turn) * Matrix.CreateTranslation(0, 0.6f, 0) * world;
            _facets.Ball(ball, Vector3.Zero, new Vector3(0.56f, 0.6f, 0.6f), plate);
            for (var i = 0; i < 6; i++)
            {
                var angle = i * MathHelper.TwoPi / 6;
                _facets.Box(Matrix.CreateRotationX(angle) * ball, new Vector3(0, 0.56f, 0), new Vector3(0.9f, 0.12f, 0.22f), dark);
            }

            return;
        }

        // sways while it is dizzy
        var dizzy = creature.Time < 1.7f ? MathF.Sin(time * 6) * 0.14f : 0;
        var body = Matrix.CreateRotationZ(dizzy) * world;
        for (var i = 0; i < 4; i++)
        {
            var depth = (i * 0.26f) - 0.3f;
            var height = 0.5f - (MathF.Abs(i - 1.3f) * 0.07f);
            _facets.Ball(body, new Vector3(0, height, depth), new Vector3(0.52f - (i * 0.05f), 0.42f - (i * 0.05f), 0.24f), i % 2 == 0 ? plate : dark);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            _facets.Ball(world, new Vector3(side * 0.3f, 0.1f, -0.2f), new Vector3(0.14f, 0.1f, 0.18f), dark);
            _facets.Ball(world, new Vector3(side * 0.28f, 0.1f, 0.3f), new Vector3(0.14f, 0.1f, 0.18f), dark);
            _facets.Leaf(body, new Vector3(side * 0.2f, 0.68f, -0.42f), side * 0.7f, plate);
        }

        _facets.Ball(body, new Vector3(0, 0.42f, -0.56f), new Vector3(0.26f, 0.22f, 0.26f), new Color(198, 160, 124));
        _facets.Eyes(body, 0.14f, 0.5f, -0.76f, 0.09f, creature.State == CreatureState.Angry && dizzy == 0);
    }

    private void DrawFlutter(Creature creature, Matrix world, float time)
    {
        var beat = creature.Rush > 0 ? 0.9f : MathF.Sin(time * 9) * 0.8f;
        var center = new Vector3(0, 0.5f, 0);
        _facets.Ball(world, center, new Vector3(0.24f, 0.24f, 0.42f), new Color(116, 92, 122));
        _facets.Ball(world, center + new Vector3(0, 0.08f, -0.34f), new Vector3(0.24f, 0.22f, 0.22f), new Color(188, 164, 150));
        _facets.Eyes(world, 0.12f, 0.62f, -0.5f, 0.09f, creature.State == CreatureState.Angry);
        for (var side = -1; side <= 1; side += 2)
        {
            var wing = Matrix.CreateScale(side, 1, 1) * Matrix.CreateRotationZ(side * beat) * Matrix.CreateTranslation(center) * world;
            _facets.Sheet(wing, new Vector3(0.1f, 0.05f, -0.2f), new Vector3(1.15f, 0.1f, -0.45f), new Vector3(0.9f, 0.05f, 0.3f), new Color(206, 140, 104));
            _facets.Sheet(wing, new Vector3(0.1f, 0.05f, -0.2f), new Vector3(0.9f, 0.05f, 0.3f), new Vector3(0.1f, 0.05f, 0.35f), new Color(176, 112, 104));
            _facets.Sheet(wing, new Vector3(0.1f, 0.04f, 0.1f), new Vector3(0.75f, 0, 0.35f), new Vector3(0.35f, 0, 0.8f), new Color(146, 98, 116));
            _facets.Bar(world, center + new Vector3(side * 0.06f, 0.2f, -0.44f), center + new Vector3(side * 0.22f, 0.5f, -0.7f), 0.035f, new Color(84, 66, 88));
        }
    }

    private void DrawShade(Creature creature, Matrix world, float time)
    {
        // is a pale shell while it hides, and blue when it comes
        var body = Color.Lerp(new Color(98, 98, 130), new Color(116, 146, 190), creature.Breath);
        var lift = Matrix.CreateTranslation(0, 0.25f + (MathF.Sin(time * 1.8f) * 0.1f), 0) * world;
        _facets.Ball(lift, new Vector3(0, 0.7f, 0), new Vector3(0.5f, 0.52f, 0.46f), body);
        for (var i = 0; i < 7; i++)
        {
            var angle = i * MathHelper.TwoPi / 7;
            var foot = new Vector3(MathF.Cos(angle) * 0.34f, 0.5f, MathF.Sin(angle) * 0.32f);
            var tip = new Vector3(foot.X * 1.1f, 0.02f + (MathF.Sin((time * 3) + i) * 0.08f), foot.Z * 1.1f);
            _facets.Cone(lift, foot, tip, 0.17f, body, 5);
        }

        if (creature.State == CreatureState.Angry)
        {
            _facets.Eyes(lift, 0.18f, 0.8f, -0.4f, 0.13f, false);
        }

        // holds its hands in front of its eyes when it is seen
        for (var side = -1; side <= 1; side += 2)
        {
            var open = new Vector3(side * 0.56f, 0.6f, -0.1f);
            var closed = new Vector3(side * 0.17f, 0.8f, -0.46f);
            _facets.Ball(lift, Vector3.Lerp(closed, open, creature.Breath), new Vector3(0.16f, 0.15f, 0.12f), new Color(body.ToVector3() * 1.15f));
        }
    }

    private void DrawCurler(Creature creature, Matrix world, float time)
    {
        var shell = new Color(150, 116, 150);
        if (creature.Rush > 0)
        {
            var spin = Matrix.CreateRotationY(time * 18) * world;
            DrawShell(spin);
            return;
        }

        var stretch = MathF.Sin(time * 2.4f) * 0.05f;
        var skin = new Color(188, 176, 158);
        _facets.Ball(world, new Vector3(0, 0.14f, -0.08f), new Vector3(0.32f, 0.16f, 0.74f + stretch), skin);
        _facets.Ball(world, new Vector3(0, 0.36f, -0.66f - stretch), new Vector3(0.2f, 0.26f, 0.2f), skin);
        for (var side = -1; side <= 1; side += 2)
        {
            var tip = new Vector3(side * 0.17f, 0.82f, -0.74f - stretch);
            _facets.Bar(world, new Vector3(side * 0.1f, 0.5f, -0.68f - stretch), tip, 0.05f, skin);
        }

        _facets.Eyes(world, 0.17f, 0.84f, -0.76f - stretch, 0.1f, false);
        DrawShell(world);

        void DrawShell(Matrix place)
        {
            _facets.Ball(place, new Vector3(0, 0.55f, 0.12f), new Vector3(0.46f, 0.5f, 0.5f), shell);
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(place, new Vector3(side * 0.34f, 0.55f, 0.12f), new Vector3(0.18f, 0.32f, 0.32f), new Color(196, 162, 158));
                _facets.Ball(place, new Vector3(side * 0.46f, 0.55f, 0.12f), new Vector3(0.1f, 0.15f, 0.15f), shell);
            }

            _facets.Ball(place, new Vector3(0, 0.96f, 0.16f), new Vector3(0.3f, 0.12f, 0.32f), new Color(198, 206, 216));
        }
    }

    private void DrawClam(Creature creature, Matrix world)
    {
        var shell = new Color(176, 122, 132);
        var lift = creature.Breath * 1;
        _facets.Ball(world, new Vector3(0, 0.2f, 0), new Vector3(0.78f, 0.22f, 0.66f), new Color(140, 98, 116));
        // turns the lid around its back
        var lid = Matrix.CreateTranslation(0, 0, -0.6f) * Matrix.CreateRotationX(lift) * Matrix.CreateTranslation(0, 0.3f, 0.6f) * world;
        _facets.Ball(lid, new Vector3(0, 0.12f, 0), new Vector3(0.78f, 0.34f, 0.66f), shell);
        for (var i = -2; i <= 2; i++)
        {
            _facets.Ball(lid, new Vector3(i * 0.27f, 0.3f - (MathF.Abs(i) * 0.06f), -0.12f), new Vector3(0.07f, 0.12f, 0.46f), new Color(206, 158, 152));
        }

        if (creature.Breath > 0.1f)
        {
            _facets.Ball(world, new Vector3(0, 0.38f, 0.05f), new Vector3(0.6f, 0.08f, 0.5f), new Color(206, 142, 138));
            _facets.Ball(world, new Vector3(0, 0.52f, 0.02f), new Vector3(0.18f), new Color(226, 216, 204));
        }
        else
        {
            _facets.Eyes(world, 0.24f, 0.36f, -0.66f, 0.08f, creature.State == CreatureState.Angry);
        }
    }

    private void DrawPuffling(Creature creature, Matrix world, float time)
    {
        var size = 0.42f + (creature.Breath * 0.3f);
        var body = Matrix.CreateTranslation(0, 0.55f + (MathF.Sin(time * 2) * 0.05f), 0) * world;
        _facets.Ball(body, Vector3.Zero, new Vector3(size, size * 0.95f, size * 1.05f), new Color(206, 156, 96));
        _facets.Ball(body, new Vector3(0, -size * 0.3f, -0.03f), new Vector3(size * 0.86f, size * 0.7f, size * 0.96f), new Color(222, 206, 176));
        var wag = MathF.Sin(time * 7) * 0.25f;
        _facets.Sheet(body, new Vector3(0, 0, size * 0.9f), new Vector3(wag, 0.32f, size + 0.45f), new Vector3(wag, -0.28f, size + 0.45f), new Color(186, 112, 88));
        for (var side = -1; side <= 1; side += 2)
        {
            var tip = new Vector3(side * (size + 0.3f), 0.05f + (wag * 0.5f), 0.22f);
            _facets.Sheet(body, new Vector3(side * size * 0.9f, 0.1f, 0), tip, new Vector3(side * size * 0.9f, -0.14f, 0.1f), new Color(186, 112, 88));
        }

        for (var i = 0; i < 18 && creature.Breath > 0.15f; i++)
        {
            // spreads the spikes evenly over the ball
            var height = 0.95f - (i * 1.8f / 17);
            var ring = MathF.Sqrt(1 - (height * height));
            var way = new Vector3(MathF.Cos(i * 2.4f) * ring, height, MathF.Sin(i * 2.4f) * ring);
            _facets.Cone(body, way * size * 0.9f, way * (size + (0.3f * creature.Breath)), 0.07f, new Color(120, 78, 80), 4);
        }

        _facets.Eyes(body, size * 0.45f, size * 0.25f, -size * 0.92f, 0.12f, creature.Breath > 0.5f);
        _facets.Ball(body, new Vector3(0, -size * 0.2f, -size * 1.02f), new Vector3(0.1f, 0.07f, 0.06f), new Color(150, 86, 84));
    }
}
