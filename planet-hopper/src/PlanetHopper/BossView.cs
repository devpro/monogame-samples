using Microsoft.Xna.Framework;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Draws the bosses. Each one shows what it is about to do before it does it.
/// </summary>
public sealed class BossView(Shapes shapes)
{
    private readonly Facets _facets = new(shapes);

    public void Draw(Boss boss, float time)
    {
        switch (boss)
        {
            case Grandmoss grandmoss:
                DrawGrandmoss(grandmoss, time);
                break;
            case Duskwing duskwing:
                DrawDuskwing(duskwing, time);
                break;
            case Hornhush hornhush:
                DrawHornhush(hornhush, time);
                break;
            case OldRime oldRime:
                DrawOldRime(oldRime, time);
                break;
            case BaronPinch baronPinch:
                DrawBaronPinch(baronPinch, time);
                break;
            case Lanternmaw lanternmaw:
                DrawLanternmaw(lanternmaw, time);
                break;
        }
    }

    /// <summary>
    /// Gets the light at the end of the rod of the Lanternmaw.
    /// </summary>
    public static Vector3 GetLantern(Lanternmaw boss, float time)
    {
        return Vector3.Transform(GetLanternPlace(time), Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position));
    }

    private static Vector3 GetLanternPlace(float time)
    {
        return new Vector3(MathF.Sin(time * 0.9f) * 0.3f, 2.5f + (MathF.Sin(time * 1.4f) * 0.15f), -3);
    }

    /// <summary>
    /// Draws the Grandmoss. Its garden has one flower for each hit that is left, and blooms again when it is calm.
    /// </summary>
    private void DrawGrandmoss(Grandmoss boss, float time)
    {
        var isClosed = boss.State is GrandmossState.Asleep or GrandmossState.Calm;
        var stride = boss.State == GrandmossState.Walking ? MathF.Sin(time * 4) : 0;
        // rises slowly and falls at once, which tells when to jump
        var lift = boss.State == GrandmossState.Rearing ? MathF.Pow(boss.Time / Grandmoss.RearTime, 2) * 0.9f : 0;
        var tilt = boss.State switch
        {
            GrandmossState.Shaking => MathF.Sin(boss.Time * 14) * 0.08f,
            GrandmossState.Hurt => MathF.Sin(boss.Time * 6) * 0.12f * MathF.Exp(-boss.Time),
            _ => stride * 0.05f
        };
        var breath = 1 + (MathF.Sin(time * (isClosed ? 1.2f : 2.4f)) * 0.015f);
        var world = Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position);
        var body = Matrix.CreateScale(1, breath, 1) * Matrix.CreateRotationZ(tilt) * Matrix.CreateTranslation(0, lift, 0) * world;

        var foot = new Color(56, 72, 92);
        _facets.Ball(world, new Vector3(-1.1f, 0.4f + (lift * 0.7f) + (MathF.Max(0, stride) * 0.35f), -0.5f), new Vector3(0.75f, 0.45f, 0.95f), foot, 2);
        _facets.Ball(world, new Vector3(1.1f, 0.4f + (lift * 0.7f) + (MathF.Max(0, -stride) * 0.35f), -0.5f), new Vector3(0.75f, 0.45f, 0.95f), foot, 2);
        _facets.Ball(body, new Vector3(0, 2.1f, 0), new Vector3(2.2f, 1.75f, 2.05f), new Color(80, 104, 126), 2);
        _facets.Ball(body, new Vector3(0, 3, 0.2f), new Vector3(1.95f, 1.15f, 1.8f), new Color(84, 130, 98), 2);
        // hangs a beard of moss under the eyes
        _facets.Ball(body, new Vector3(0, 1.45f, -1.65f), new Vector3(0.95f, 0.6f, 0.5f), new Color(104, 146, 104));

        for (var i = 0; i < 9; i++)
        {
            var angle = i * 2.4f;
            var distance = 0.55f + (i * 0.11f);
            var place = new Vector3(MathF.Cos(angle) * distance, 4.1f - (distance * distance * 0.35f), 0.2f + (MathF.Sin(angle) * distance));
            _facets.Leaf(Matrix.CreateScale(2) * Matrix.CreateTranslation(place) * body, Vector3.Zero, (MathF.Sin(time + i) * 0.15f) + (i % 2 == 0 ? 0.4f : -0.4f),
                i % 3 == 0 ? new Color(128, 162, 96) : new Color(96, 146, 100));
        }

        var flowers = boss.State == GrandmossState.Calm ? Boss.MaxHealth : boss.Health;
        for (var i = 0; i < flowers; i++)
        {
            var angle = (i * MathHelper.TwoPi / Boss.MaxHealth) + 0.5f;
            DrawFlower(body, new Vector3(MathF.Cos(angle) * 0.7f, 4, 0.2f + (MathF.Sin(angle) * 0.7f)), time + i);
        }

        if (isClosed)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(body, new Vector3(side * 0.72f, 2.35f, -1.86f), new Vector3(0.36f, 0.06f, 0.12f), Facets.Pupil);
            }
        }
        else
        {
            _facets.Eyes(body, 0.72f, 2.4f, -1.8f, 0.4f, boss.State != GrandmossState.Hurt);
        }
    }

    private void DrawFlower(Matrix body, Vector3 foot, float time)
    {
        var world = Matrix.CreateRotationZ(MathF.Sin(time * 1.5f) * 0.12f) * Matrix.CreateTranslation(foot) * body;
        shapes.Box(Matrix.CreateTranslation(0, 0.25f, 0) * world, new Vector3(0.07f, 0.6f, 0.07f), new Color(104, 146, 96));
        for (var i = 0; i < 5; i++)
        {
            var angle = i * MathHelper.TwoPi / 5;
            _facets.Ball(world, new Vector3(MathF.Cos(angle) * 0.25f, 0.6f, MathF.Sin(angle) * 0.25f), new Vector3(0.2f, 0.08f, 0.2f), new Color(202, 122, 142));
        }

        _facets.Ball(world, new Vector3(0, 0.65f, 0), new Vector3(0.15f, 0.12f, 0.15f), new Color(222, 190, 110));
    }

    private void DrawDuskwing(Duskwing boss, float time)
    {
        var isResting = boss.State is DuskwingState.Asleep or DuskwingState.Calm;
        var beat = boss.State switch
        {
            DuskwingState.Asleep or DuskwingState.Calm => 1 + (MathF.Sin(time * 1.1f) * 0.08f),
            // folds the wings up before a dive, and keeps them wide in it
            DuskwingState.Aiming => MathHelper.Lerp(0.2f, 1.1f, MathF.Min(1, boss.Time / Duskwing.AimTime)),
            DuskwingState.Diving => 0.25f,
            DuskwingState.Gusting => MathF.Sin(time * 11) * 0.85f,
            DuskwingState.Hurt => MathF.Sin(time * 14) * 0.4f,
            _ => MathF.Sin(time * 4.5f) * 0.55f
        };
        var tilt = boss.State == DuskwingState.Diving ? 0.35f : boss.State == DuskwingState.Hurt ? MathF.Sin(boss.Time * 7) * 0.25f : 0;
        var world = Matrix.CreateRotationX(tilt) * Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position);
        var fur = new Color(122, 100, 130);
        _facets.Ball(world, new Vector3(0, 0, 0.7f), new Vector3(0.75f, 0.7f, 1.7f), new Color(96, 80, 112), 2);
        for (var i = 0; i < 4; i++)
        {
            _facets.Ball(world, new Vector3(0, 0.05f, 0.4f + (i * 0.5f)), new Vector3(0.8f - (i * 0.1f), 0.74f - (i * 0.1f), 0.16f), new Color(170, 138, 134));
        }

        // shows the soft back, where the hero lands
        _facets.Ball(world, new Vector3(0, 0.2f, -0.4f), new Vector3(1.15f, 0.75f, 0.85f), new Color(206, 184, 164), 2);
        _facets.Ball(world, new Vector3(0, 0.15f, -1.25f), new Vector3(0.8f, 0.7f, 0.65f), fur, 2);
        if (isResting)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(world, new Vector3(side * 0.42f, 0.25f, -1.75f), new Vector3(0.24f, 0.05f, 0.1f), Facets.Pupil);
            }
        }
        else
        {
            _facets.Eyes(world, 0.42f, 0.28f, -1.72f, 0.3f, boss.State != DuskwingState.Hurt);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            Vector3 root = new(side * 0.25f, 0.6f, -1.5f), middle = new(side * 0.7f, 1.4f, -2.1f), tip = new(side * 1.2f, 1.6f, -2.9f);
            _facets.Bar(world, root, middle, 0.09f, fur);
            _facets.Bar(world, middle, tip, 0.07f, fur);
            for (var i = 1; i < 5; i++)
            {
                var place = Vector3.Lerp(middle, tip, i / 5f);
                _facets.Bar(world, place, place + new Vector3(side * 0.28f, 0.12f, 0.12f), 0.045f, new Color(170, 138, 134));
            }

            // flaps the back wing a little later than the front one
            var front = Matrix.CreateScale(side, 1, 1) * Matrix.CreateRotationZ(side * beat) * Matrix.CreateTranslation(side * 0.6f, 0.3f, -0.4f) * world;
            var back = Matrix.CreateScale(side, 1, 1) * Matrix.CreateRotationZ(side * beat * 0.75f) * Matrix.CreateTranslation(side * 0.6f, 0.2f, 0.3f) * world;
            Fan(front, new Vector3(0, 0, 0), new Color(198, 128, 100), [new(1.2f, 0.15f, -1.3f), new(3.4f, 0.3f, -2.1f), new(5, 0.2f, -1.9f), new(4.8f, 0.1f, -0.6f), new(3.6f, 0, 0.6f), new(1.6f, 0, 0.8f)]);
            Fan(back, new Vector3(0, 0, 0), new Color(140, 98, 124), [new(1.8f, 0, 0.3f), new(3.4f, 0, 0.9f), new(3.5f, 0, 2.2f), new(2.2f, 0, 3), new(1, 0, 2.4f)]);
            Spot(front, new Vector3(3.5f, 0.32f, -0.9f), 0.62f);
            Spot(back, new Vector3(2.2f, 0.12f, 1.6f), 0.45f);
        }

        void Fan(Matrix wing, Vector3 root, Color color, Vector3[] border)
        {
            for (var i = 1; i < border.Length; i++)
            {
                _facets.Sheet(wing, root, border[i - 1], border[i], new Color(color.ToVector3() * (1 - (i * 0.05f))));
                // ends in a dark border, as the wings of a real moth
                _facets.Bar(wing, border[i - 1], border[i], 0.12f, new Color(84, 62, 88));
            }
        }

        void Spot(Matrix wing, Vector3 center, float size)
        {
            _facets.Ball(wing, center, new Vector3(size, 0.05f, size), new Color(70, 58, 92));
            _facets.Ball(wing, center + new Vector3(0, 0.03f, 0), new Vector3(size * 0.65f, 0.05f, size * 0.65f), new Color(226, 184, 116));
            _facets.Ball(wing, center + new Vector3(0, 0.06f, 0), new Vector3(size * 0.3f, 0.05f, size * 0.3f), new Color(70, 58, 92));
        }
    }

    private void DrawHornhush(Hornhush boss, float time)
    {
        foreach (var crystal in boss.Crystals)
        {
            DrawCrystal(crystal);
        }

        var isClosed = boss.State is HornhushState.Asleep or HornhushState.Calm;
        var isDazed = boss.State == HornhushState.Dazed;
        var pace = boss.State switch
        {
            HornhushState.Walking => MathF.Sin(time * 9),
            HornhushState.Charging => MathF.Sin(time * 26),
            HornhushState.Aiming => MathF.Sin(time * 16) * 0.6f,
            _ => 0
        };
        // lowers the horn before it runs
        var nod = boss.State is HornhushState.Aiming or HornhushState.Charging ? 0.22f : isDazed ? -0.3f : 0;
        var roll = isDazed ? MathF.Sin(time * 3) * 0.14f : boss.State == HornhushState.Hurt ? MathF.Sin(boss.Time * 9) * 0.2f : 0;
        var world = Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position);
        var body = Matrix.CreateRotationX(-nod) * Matrix.CreateRotationZ(roll) * world;
        var shell = new Color(84, 92, 142);
        var dark = new Color(52, 54, 84);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 3; i++)
            {
                var swing = pace * (i % 2 == 0 ? side : -side) * 0.25f;
                var hip = new Vector3(side * 1, 0.7f, -0.9f + (i * 0.9f));
                var knee = hip + new Vector3(side * 0.75f, 0.35f, swing);
                _facets.Bar(world, hip, knee, 0.22f, dark);
                _facets.Bar(world, knee, new Vector3(knee.X + (side * 0.25f), 0.05f, knee.Z + swing), 0.17f, dark);
            }

            // opens like two doors on its back, over a soft light when it is dizzy
            var wing = Matrix.CreateRotationZ(side * (isDazed ? 0.35f : 0.04f)) * body;
            _facets.Ball(wing, new Vector3(side * 0.62f, 1.05f, 0.45f), new Vector3(0.95f, 0.9f, 1.5f), shell, 2);
            _facets.Ball(wing, new Vector3(side * 0.75f, 1.75f, 0.3f), new Vector3(0.28f, 0.12f, 0.5f), new Color(128, 150, 190));
            _facets.Ball(wing, new Vector3(side * 0.8f, 1.6f, 1.2f), new Vector3(0.2f, 0.12f, 0.3f), new Color(128, 150, 190));
        }

        _facets.Ball(body, new Vector3(0, 0.95f, 0.4f), new Vector3(1.1f, 0.75f, 1.45f), isDazed ? new Color(222, 176, 128) : dark, 2);
        _facets.Ball(body, new Vector3(0, 1, -1.1f), new Vector3(1.05f, 0.8f, 0.7f), new Color(70, 76, 120), 2);
        _facets.Ball(body, new Vector3(0, 0.85f, -1.7f), new Vector3(0.62f, 0.5f, 0.5f), dark, 2);
        Vector3[] horn = [new(0, 1, -2), new(0, 1.35f, -2.7f), new(0, 2.05f, -3.1f), new(0, 2.8f, -3.05f)];
        _facets.Bar(body, horn[0], horn[1], 0.42f, new Color(178, 170, 180));
        _facets.Bar(body, horn[1], horn[2], 0.32f, new Color(192, 184, 190));
        _facets.Cone(body, horn[2], horn[3], 0.2f, new Color(208, 202, 204));
        _facets.Cone(body, horn[2], horn[2] + new Vector3(0.6f, 0.3f, -0.1f), 0.13f, new Color(208, 202, 204));
        _facets.Cone(body, horn[2], horn[2] + new Vector3(-0.6f, 0.3f, -0.1f), 0.13f, new Color(208, 202, 204));
        if (isClosed)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(body, new Vector3(side * 0.42f, 1, -2.08f), new Vector3(0.18f, 0.04f, 0.08f), new Color(20, 20, 34));
            }
        }
        else
        {
            _facets.Eyes(body, 0.42f, 1.02f, -2.05f, 0.2f, !isDazed);
        }
    }

    private void DrawCrystal(Crystal crystal)
    {
        var size = crystal.Growth;
        var world = Matrix.CreateScale(1, MathF.Max(0.12f, size), 1) * Matrix.CreateTranslation(crystal.Foot);
        var color = crystal.IsWhole ? new Color(126, 176, 204) : new Color(86, 104, 138);
        _facets.Ball(world, new Vector3(0, 0.1f, 0), new Vector3(1.1f, 0.3f, 1.1f), new Color(92, 88, 104));
        _facets.Cone(world, Vector3.Zero, new Vector3(0.1f, Crystal.Height, 0), 0.75f, color, 6);
        _facets.Cone(world, new Vector3(0.45f, 0, 0.2f), new Vector3(0.95f, Crystal.Height * 0.6f, 0.35f), 0.4f, color, 5);
        _facets.Cone(world, new Vector3(-0.4f, 0, 0.3f), new Vector3(-0.85f, Crystal.Height * 0.5f, 0.6f), 0.38f, color, 5);
        _facets.Cone(world, new Vector3(-0.1f, 0, -0.5f), new Vector3(-0.2f, Crystal.Height * 0.65f, -0.9f), 0.4f, color, 5);
    }

    private void DrawOldRime(OldRime boss, float time)
    {
        var isClosed = boss.State is OldRimeState.Asleep or OldRimeState.Calm;
        var amount = MathF.Min(1, boss.Time / OldRime.LiftTime);
        var lift = boss.State == OldRimeState.Lifting ? MathF.Sin(amount * MathHelper.PiOver2) : 0;
        var pound = boss.State == OldRimeState.Pounding ? MathF.Sin(MathF.Min(1, amount * 1.25f) * MathHelper.PiOver2) - (amount > 0.85f ? (amount - 0.85f) * 7 : 0) : 0;
        var shake = boss.State == OldRimeState.Hurt ? MathF.Sin(boss.Time * 9) * 0.1f * MathF.Exp(-boss.Time) : 0;
        var breath = 1 + (MathF.Sin(time * (isClosed ? 1 : 1.8f)) * 0.015f);
        // turns around, because it always looks at the hero in the south
        var world = Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(boss.Position);
        var body = Matrix.CreateScale(1, breath, 1) * Matrix.CreateRotationZ(shake) * world;
        var snow = new Color(176, 188, 208);
        var stone = new Color(92, 106, 138);
        var ice = new Color(112, 158, 192);
        _facets.Ball(body, new Vector3(0, 1.9f, 0.3f), new Vector3(3, 2.3f, 2.2f), snow, 2);
        _facets.Ball(body, new Vector3(0, 4, 0.2f), new Vector3(2.5f, 1.7f, 1.8f), new Color(188, 198, 214), 2);
        _facets.Ball(body, new Vector3(0, 5.9f, -0.5f), new Vector3(1.4f, 1.25f, 1.2f), stone, 2);
        _facets.Ball(body, new Vector3(0, 6.7f, -0.2f), new Vector3(1.45f, 0.65f, 1.25f), snow, 2);
        _facets.Ball(body, new Vector3(0, 6.3f, -1.35f), new Vector3(0.95f, 0.18f, 0.28f), snow);
        for (var i = -3; i <= 3; i++)
        {
            // hangs a beard of ice under the mouth
            _facets.Cone(body, new Vector3(i * 0.3f, 5.3f, -1.3f + (MathF.Abs(i) * 0.12f)), new Vector3(i * 0.33f, 4.1f + (MathF.Abs(i) * 0.25f), -1.6f + (MathF.Abs(i) * 0.12f)), 0.22f, ice, 5);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            _facets.Cone(body, new Vector3(side * 0.9f, 6.9f, 0), new Vector3(side * 1.9f, 8.2f, 0.1f), 0.32f, ice, 6);
            _facets.Ball(body, new Vector3(side * 1.6f, 0.6f, -1.7f), new Vector3(0.9f, 0.7f, 1.2f), stone, 2);
            var shoulder = new Vector3(side * 2.3f, 4.6f, 0);
            // throws with the arm that is on the right for the hero
            var isThrower = side < 0;
            var rest = new Vector3(side * 3.4f, 1.6f, -1.2f);
            var high = new Vector3(side * 2.6f, 6.6f, -1.2f);
            var hand = Vector3.Lerp(rest, high, MathF.Max(pound, isThrower ? lift : 0));
            var elbow = ((shoulder + hand) / 2) + new Vector3(side * 0.8f, 0, 0.2f);
            _facets.Ball(body, shoulder, new Vector3(1, 0.95f, 0.95f), snow, 2);
            _facets.Bar(body, shoulder, elbow, 0.95f, stone);
            _facets.Bar(body, elbow, hand, 0.85f, stone);
            _facets.Ball(body, hand, new Vector3(0.8f), snow, 2);
            if (isThrower && lift > 0)
            {
                DrawBall(Vector3.Transform(hand + new Vector3(0, 0.9f, -0.2f), body), boss.HoldsIce, 0.4f + (lift * 0.45f), time);
            }
        }

        if (isClosed)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(body, new Vector3(side * 0.5f, 5.95f, -1.62f), new Vector3(0.28f, 0.06f, 0.1f), Facets.Pupil);
            }
        }
        else
        {
            _facets.Eyes(body, 0.5f, 5.95f, -1.58f, 0.28f, boss.State != OldRimeState.Hurt);
        }

        foreach (var ball in boss.Balls)
        {
            DrawBall(ball.Position, ball.IsIce, 0.85f, time);
        }
    }

    private void DrawBall(Vector3 place, bool isIce, float size, float time)
    {
        var world = Matrix.CreateRotationX(time * 6) * Matrix.CreateTranslation(place);
        if (!isIce)
        {
            _facets.Ball(world, Vector3.Zero, new Vector3(size), new Color(206, 212, 224));
            return;
        }

        _facets.Ball(world, Vector3.Zero, new Vector3(size * 0.75f), new Color(66, 112, 176));
        for (var i = 0; i < 10; i++)
        {
            var height = 0.9f - (i * 0.2f);
            var ring = MathF.Sqrt(1 - (height * height));
            var way = new Vector3(MathF.Cos(i * 2.4f) * ring, height, MathF.Sin(i * 2.4f) * ring);
            _facets.Cone(world, way * size * 0.6f, way * size * 1.25f, size * 0.2f, new Color(96, 148, 206), 5);
        }
    }

    private void DrawBaronPinch(BaronPinch boss, float time)
    {
        var isClosed = boss.State is BaronPinchState.Asleep or BaronPinchState.Calm;
        var isCalling = boss.State is BaronPinchState.Calling or BaronPinchState.Flooding;
        var walk = boss.State is BaronPinchState.Waiting ? MathF.Sin(time * 10) : 0;
        var shake = boss.State == BaronPinchState.Hurt ? MathF.Sin(boss.Time * 14) * 0.12f : 0;
        var world = Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(boss.Position);
        var body = Matrix.CreateRotationZ(shake + (walk * 0.03f)) * Matrix.CreateTranslation(0, isClosed ? -0.35f : 0, 0) * world;
        var shell = new Color(188, 98, 82);
        var dark = new Color(136, 70, 74);
        var pale = new Color(222, 184, 150);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 3; i++)
            {
                var swing = walk * (i % 2 == 0 ? 0.2f : -0.2f);
                var hip = new Vector3(side * 1.7f, 1.1f, -0.4f + (i * 0.7f));
                var knee = hip + new Vector3(side * (1.1f + swing), 0.8f, 0);
                _facets.Bar(body, hip, knee, 0.3f, dark);
                _facets.Bar(body, knee, new Vector3(knee.X + (side * 0.6f), 0.35f, knee.Z), 0.22f, shell);
            }
        }

        _facets.Ball(body, new Vector3(0, 1.4f, 0), new Vector3(2.4f, 1.05f, 1.6f), shell, 2);
        _facets.Ball(body, new Vector3(0, 1.05f, -0.25f), new Vector3(2.1f, 0.7f, 1.5f), pale, 2);
        for (var i = 0; i < 7; i++)
        {
            // wears a crown of barnacles
            var angle = i * MathHelper.TwoPi / 7;
            var foot = new Vector3(MathF.Cos(angle) * 0.85f, 2.3f, 0.1f + (MathF.Sin(angle) * 0.6f));
            _facets.Cone(body, foot, foot + new Vector3(MathF.Cos(angle) * 0.15f, 0.6f, 0), 0.24f, i % 2 == 0 ? new Color(218, 178, 104) : new Color(206, 192, 172), 6);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            var eye = new Vector3(side * 0.55f, isClosed ? 2.2f : 2.95f + (MathF.Sin((time * 2) + side) * 0.06f), -1.25f);
            _facets.Bar(body, new Vector3(side * 0.5f, 1.8f, -1), eye, 0.16f, dark);
            _facets.Ball(body, eye, new Vector3(0.3f), new Color(236, 214, 160));
            _facets.Ball(body, eye + new Vector3(0, 0, -0.2f), new Vector3(0.14f, isClosed ? 0.03f : 0.16f, 0.12f), Facets.Pupil);
        }

        // keeps the other claw at its side, and lifts it to call the sea
        var other = boss.Position + new Vector3(-2.9f, isCalling ? 3.6f + (MathF.Sin(time * 5) * 0.3f) : 1, 1.5f);
        DrawClaw(boss.Position + new Vector3(-1.9f, 1.4f, 0.8f), other, isCalling ? 0.5f : 0.2f);
        var isStuck = boss.State == BaronPinchState.Stuck;
        var open = boss.State == BaronPinchState.Raising ? 0.55f : 0.2f;
        var tremble = isStuck ? new Vector3(MathF.Sin(time * 22) * 0.05f, 0, 0) : Vector3.Zero;
        DrawClaw(boss.Position + new Vector3(1.9f, 1.4f, 0.8f), boss.Claw + tremble + new Vector3(0, 0.75f, 0), open);

        void DrawClaw(Vector3 shoulder, Vector3 hand, float opening)
        {
            var elbow = ((shoulder + hand) / 2) + new Vector3(0, 0.9f, 0);
            _facets.Bar(Matrix.Identity, shoulder, elbow, 0.42f, dark);
            _facets.Bar(Matrix.Identity, elbow, hand, 0.42f, dark);
            _facets.Ball(Matrix.Identity, elbow, new Vector3(0.36f), shell);
            var turn = Matrix.CreateTranslation(hand);
            _facets.Ball(turn, new Vector3(0, 0, 0.1f), new Vector3(0.85f, 0.75f, 0.9f), shell, 2);
            for (var side = -1; side <= 1; side += 2)
            {
                var foot = new Vector3(side * 0.35f, 0, 0.75f);
                var middle = foot + new Vector3(side * (0.35f + opening), 0, 0.65f);
                _facets.Bar(turn, foot, middle, 0.5f, shell);
                _facets.Cone(turn, middle, middle + new Vector3(side * -0.3f, 0, 0.9f), 0.3f, pale);
            }
        }
    }

    private void DrawLanternmaw(Lanternmaw boss, float time)
    {
        var isClosed = boss.State is LanternmawState.Asleep or LanternmawState.Calm;
        var bloat = boss.State == LanternmawState.Bloated ? MathF.Min(1, boss.Time * 3) : 0;
        var swell = 1 + (bloat * 0.3f) + (MathF.Sin(time * 1.6f) * 0.015f);
        var opening = MathF.Max(boss.Opening, 0.12f);
        var wag = MathF.Sin(time * (boss.State == LanternmawState.Hurt ? 16 : 3)) * 0.5f;
        var roll = bloat * MathF.Sin(time * 2.4f) * 0.2f;
        var world = Matrix.CreateRotationZ(roll) * Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position);
        var skin = new Color(74, 92, 122);
        var fin = new Color(118, 96, 134);
        _facets.Ball(world, new Vector3(0, 0.25f, 0.5f), new Vector3(1.8f, 1.7f, 2.1f) * swell, skin, 2);
        _facets.Ball(world, new Vector3(0, -0.5f, 0.5f), new Vector3(1.6f, 1.3f, 1.9f) * swell, new Color(138, 136, 146), 2);
        _facets.Ball(world, new Vector3(0, 0.1f, 2.4f), new Vector3(0.7f, 0.75f, 1), skin, 2);
        _facets.Sheet(world, new Vector3(0, 0.1f, 2.9f), new Vector3(wag, 1.6f, 4.4f), new Vector3(wag, 0, 3.9f), fin);
        _facets.Sheet(world, new Vector3(0, 0.1f, 2.9f), new Vector3(wag, 0, 3.9f), new Vector3(wag, -1.5f, 4.4f), new Color(98, 80, 116));
        for (var i = 0; i < 5; i++)
        {
            _facets.Cone(world, new Vector3(0, 1.7f * swell, -0.1f + (i * 0.45f)), new Vector3(0, (2.5f * swell) - (i * 0.12f), 0.35f + (i * 0.45f)), 0.2f, fin, 5);
        }

        // opens the lower jaw, and shows the dark throat that a bubble must reach
        var jaw = Matrix.CreateTranslation(0, 0, 1.2f) * Matrix.CreateRotationX(-opening * 0.75f) * Matrix.CreateTranslation(0, -0.45f, -1.2f) * world;
        _facets.Ball(world, new Vector3(0, -0.25f, -1.15f), new Vector3(1.35f, 0.35f + (opening * 0.75f), 0.75f), new Color(56, 30, 48), 2);
        _facets.Ball(world, new Vector3(0, 0.55f, -0.95f), new Vector3(1.6f, 0.65f, 1.05f), skin, 2);
        _facets.Ball(jaw, new Vector3(0, -0.35f, 0.1f), new Vector3(1.5f, 0.4f, 1.15f), new Color(96, 108, 132), 2);
        for (var i = -3; i <= 3; i++)
        {
            var depth = -1.85f + (i * i * 0.07f);
            _facets.Cone(world, new Vector3(i * 0.36f, 0.25f, depth), new Vector3(i * 0.36f, -0.25f, depth - 0.05f), 0.12f, new Color(214, 204, 184), 5);
            _facets.Cone(jaw, new Vector3((i * 0.36f) + 0.12f, -0.15f, depth + 1.05f), new Vector3((i * 0.36f) + 0.12f, 0.35f, depth + 1), 0.12f, new Color(214, 204, 184), 5);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            var flap = MathF.Sin((time * 3) + 1) * 0.4f;
            _facets.Sheet(world, new Vector3(side * 1.6f, -0.1f, 0), new Vector3(side * 3, flap, 0.8f), new Vector3(side * 1.6f, -0.3f, 1.1f), fin);
        }

        if (isClosed)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                _facets.Ball(world, new Vector3(side * 0.95f, 0.95f, -1.55f), new Vector3(0.3f, 0.06f, 0.14f), Facets.Pupil);
            }
        }
        else
        {
            _facets.Eyes(world, 0.95f, 0.95f, -1.5f, 0.34f, bloat < 0.5f && boss.State != LanternmawState.Hurt);
        }

        var lantern = GetLanternPlace(time);
        Vector3 root = new(0, 1.5f, -0.9f), bow = new(0, 3, -1.8f);
        _facets.Bar(world, root, bow, 0.14f, skin);
        _facets.Bar(world, bow, lantern, 0.1f, skin);
        _facets.Ball(world, lantern, new Vector3(0.38f), new Color(255, 236, 186));
    }
}
