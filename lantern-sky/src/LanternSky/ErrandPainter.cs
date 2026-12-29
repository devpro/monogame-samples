using Microsoft.Xna.Framework;
using SampleKit;

namespace LanternSky;

/// <summary>
/// Draws what the lanterns ask for: rings, fires, lights, buds and the bird.
/// </summary>
public static class ErrandPainter
{
    private const float Sight = 2000;

    private static readonly Color s_gold = new(255, 200, 126);
    private static readonly Color s_bud = new(120, 200, 226);
    private static readonly Color s_bird = new(255, 226, 170);

    /// <summary>
    /// Draws the solid parts, which throw a shadow too.
    /// </summary>
    public static void DrawBodies(Shapes shapes, Voyage voyage, Vector3 eye, float time)
    {
        foreach (var errand in voyage.Errands)
        {
            var flame = voyage.Lanterns[errand.Lantern].Flame;
            switch (errand.Kind)
            {
                case ErrandKind.Carry when IsInSight(errand.Spots[0], eye):
                    DrawHearth(shapes, voyage.Land, errand.Spots[0]);
                    break;
                case ErrandKind.Escort when IsInSight(errand.Guide, eye) || errand.IsDone:
                    DrawBird(shapes, errand, flame, time);
                    break;
                case ErrandKind.Wake:
                    for (var i = 0; i < errand.Total; i++)
                    {
                        if (IsInSight(errand.Spots[i], eye))
                        {
                            DrawBud(shapes, voyage.Land, errand.Spots[i], errand.IsFound(i), i);
                        }
                    }

                    break;
            }
        }
    }

    public static void DrawLights(Shapes shapes, Voyage voyage, Vector3 eye, float time, Action<Vector3, float, Color> light)
    {
        foreach (var errand in voyage.Errands)
        {
            var flame = voyage.Lanterns[errand.Lantern].Flame;
            switch (errand.Kind)
            {
                case ErrandKind.Race when errand is { IsSeen: true, IsDone: false }:
                    for (var i = errand.Count; i < Math.Min(errand.Total, errand.Count + 4); i++)
                    {
                        // shows a few rings ahead, each one weaker, so that the pilot can plan the turn
                        DrawRing(shapes, errand, i, eye, i == errand.Count ? 1 : 0.75f / (i - errand.Count));
                    }

                    break;
                case ErrandKind.Carry:
                    DrawFire(light, errand.Spots[0] - new Vector3(0, 9, 0), time, 1);
                    if (errand.IsCarrying)
                    {
                        // burns behind the ship, where it does not hide the way, and gets smaller with what is left, so that the pilot sees it without the bar
                        DrawFire(light, Vector3.Transform(new Vector3(0, 0.9f, 3.4f), voyage.Flight.World), time, 0.08f + (0.2f * errand.Share));
                    }

                    break;
                case ErrandKind.Gather:
                    DrawSmallLights(light, errand, voyage.Flight.Position, flame, time);
                    break;
                case ErrandKind.Escort:
                    light(errand.IsDone ? GetRound(flame, time) : errand.Guide, 13, new Color(84, 52, 22));
                    light(errand.IsDone ? GetRound(flame, time) : errand.Guide, 46, new Color(34, 21, 9));
                    break;
                case ErrandKind.Wake:
                    for (var i = 0; i < errand.Total; i++)
                    {
                        var breath = 0.8f + (0.2f * MathF.Sin((time * 1.1f) + i));
                        var strength = errand.IsFound(i) ? 1 : 0.16f;
                        light(errand.Spots[i] + new Vector3(0, 5, 0), errand.IsFound(i) ? 40 : 20, s_bud * (0.36f * strength * breath));
                        light(errand.Spots[i] + new Vector3(0, 5, 0), 9, s_bud * (strength * breath));
                    }

                    break;
                case ErrandKind.Hold when !errand.IsDone:
                    light(flame, 6 + (12 * errand.Share), s_gold * (0.15f + (0.6f * errand.Share)));
                    light(flame, 60 * errand.Share, new Color(90, 58, 28) * errand.Share);
                    break;
            }
        }
    }

    private static bool IsInSight(Vector3 place, Vector3 eye)
    {
        return Vector3.Distance(place, eye) < Sight;
    }

    private static Vector3 GetRound(Vector3 flame, float time)
    {
        return flame + new Vector3(MathF.Cos(time * 0.7f) * 34, 14 + (3 * MathF.Sin(time * 0.9f)), MathF.Sin(time * 0.7f) * 34);
    }

    private static void DrawRing(Shapes shapes, Errand errand, int index, Vector3 eye, float strength)
    {
        const int sides = 40;
        var spot = errand.Spots[index];
        // looks along the way from the ring before to the ring after
        var way = errand.Spots[Math.Min(index + 1, errand.Total - 1)] - errand.Spots[Math.Max(index - 1, 0)];
        way = Vector3.Normalize(new Vector3(way.X, 0, way.Z));
        var side = Vector3.Cross(way, Vector3.Up);
        // stays a thin line near the ship, and can still be seen from far
        var width = 0.6f + (Vector3.Distance(spot, eye) * 0.0016f);
        var color = s_gold * (strength * 0.56f);
        for (var i = 0; i < sides; i++)
        {
            var (from, to) = (Get(i), Get(i + 1));
            Band(from, to, width, color, color);
            Band(from, to, width * 5, color * 0.22f, Color.Transparent);
        }

        void Band((Vector3 Place, Vector3 Out) from, (Vector3 Place, Vector3 Out) to, float size, Color inner, Color border)
        {
            foreach (var sign in (ReadOnlySpan<float>)[-size, size])
            {
                var (a, b) = (from.Place + (from.Out * sign), to.Place + (to.Out * sign));
                shapes.Triangle(from.Place, to.Place, b, inner, inner, border);
                shapes.Triangle(from.Place, b, a, inner, border, border);
            }
        }

        (Vector3 Place, Vector3 Out) Get(int i)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * i / sides);
            var away = (side * cos) + (Vector3.Up * sin);
            return (spot + (away * Errand.RingRadius), away);
        }
    }

    private static void DrawFire(Action<Vector3, float, Color> light, Vector3 place, float time, float size)
    {
        // moves slowly, because a fast flicker is hard on the eyes
        for (var i = 0; i < 7; i++)
        {
            var part = ((time * 0.45f) + (i / 7f)) % 1;
            var sway = new Vector3(MathF.Sin((time * 1.3f) + (i * 2.1f)), 0, MathF.Cos((time * 1.1f) + (i * 1.7f))) * (1.6f * size * part);
            light(place + sway + new Vector3(0, 11 * size * part, 0), (4.6f - (3.4f * part)) * size, new Color(210, 116, 46) * (MathF.Min(1, part * 5) * (1 - part)));
        }

        light(place + new Vector3(0, 3 * size, 0), 30 * size, new Color(92, 52, 22));
    }

    private static void DrawSmallLights(Action<Vector3, float, Color> light, Errand errand, Vector3 ship, Vector3 flame, float time)
    {
        for (var i = 0; i < errand.Total; i++)
        {
            var place = errand.Spots[i];
            var size = 1f;
            if (errand.IsFound(i))
            {
                // follows the ship like a moth, then stays with the lantern
                var angle = (time * 1.4f) + (i * MathHelper.TwoPi / errand.Total);
                var radius = errand.IsDone ? 20 : 6.5f;
                place = (errand.IsDone ? flame : ship) + new Vector3(MathF.Cos(angle) * radius, 1.5f + MathF.Sin((time * 1.1f) + i), MathF.Sin(angle) * radius);
                size = errand.IsDone ? 0.7f : 0.2f;
            }

            var color = i % 2 == 0 ? new Color(255, 176, 196) : new Color(255, 220, 160);
            // stays soft, because many of them can shine at one place
            light(place, 3.2f * size, color * 0.6f);
            light(place, 14 * size, color * 0.16f);
        }
    }

    private static void DrawHearth(Shapes shapes, Land land, Vector3 spot)
    {
        var ground = land.GetFloor(new Vector2(spot.X, spot.Z));
        var top = spot.Y - 11;
        var stone = new Color(92, 94, 98);
        shapes.Box(new Vector3(spot.X, (ground + top) / 2, spot.Z), new Vector3(5, top - ground + 2, 5), stone, 0.4f);
        for (var i = 0; i < 8; i++)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * i / 8);
            shapes.Rock(Matrix.CreateTranslation(spot.X + (cos * 5.4f), top + 0.6f, spot.Z + (sin * 5.4f)), new Vector3(4.4f, 3.4f, 4.4f), stone, i + 3);
        }
    }

    private static void DrawBird(Shapes shapes, Errand errand, Vector3 flame, float time)
    {
        var place = errand.IsDone ? GetRound(flame, time) : errand.Guide;
        var way = errand.IsDone ? new Vector3(-MathF.Sin(time * 0.7f), 0, MathF.Cos(time * 0.7f)) : errand.GuideWay;
        // is much larger than a real bird, or it would be lost in front of the mountains
        const float size = 1.7f;
        way *= size;
        var side = Vector3.Cross(way, Vector3.Up);
        var beat = MathF.Sin(time * 3.4f);
        var dim = Color.Lerp(s_bird, new Color(150, 96, 70), 0.55f);
        var (head, tail) = (place + (way * 5.4f), place - (way * 5));
        var belly = place - new Vector3(0, 1.3f * size, 0);
        foreach (var sign in (ReadOnlySpan<float>)[-1, 1])
        {
            var shoulder = place + (side * (sign * 1.3f));
            // bends the wing in the middle, where the outer half follows a little later
            var elbow = place + (side * (sign * 6.4f)) + (way * 1.6f) + new Vector3(0, 2.6f * size * beat, 0);
            var tip = place + (side * (sign * 13)) - (way * 1.8f) + new Vector3(0, 4.6f * size * MathF.Sin((time * 3.4f) - 0.7f), 0);
            shapes.Triangle(shoulder + (way * 2), elbow, shoulder - (way * 2.6f), s_bird);
            shapes.Triangle(elbow, tip, elbow - (way * 3.6f), s_bird);
            shapes.Triangle(elbow, elbow - (way * 3.6f), shoulder - (way * 2.6f), dim);
            shapes.Triangle(head, shoulder, tail, s_bird);
            shapes.Triangle(head, belly, shoulder, dim);
            shapes.Triangle(tail, shoulder, belly, dim);
            shapes.Triangle(tail + (way * 1.4f), tail - (way * 3.6f) + (side * (sign * 2.2f)), tail - (way * 3), s_bird);
        }
    }

    private static void DrawBud(Shapes shapes, Land land, Vector3 spot, bool isOpen, int seed)
    {
        const int leaves = 7;
        var ground = land.GetFloor(new Vector2(spot.X, spot.Z)) - 2;
        shapes.Box(new Vector3(spot.X, (ground + spot.Y) / 2, spot.Z), new Vector3(1.6f, spot.Y - ground, 1.6f), new Color(58, 78, 84), seed);
        var (width, height) = isOpen ? (12f, 5f) : (4.4f, 13f);
        var (dark, bright) = isOpen ? (new Color(70, 130, 150), new Color(170, 226, 236)) : (new Color(38, 48, 70), new Color(66, 84, 112));
        for (var i = 0; i < leaves; i++)
        {
            var (left, middle, right) = (Get(i - 0.5f, 0.42f, 0.3f), Get(i, 1, 0.62f), Get(i + 0.5f, 0.42f, 0.3f));
            // closes over the light while the bud sleeps
            var tip = isOpen ? Get(i, 1.5f, 1) : spot + new Vector3(0, height, 0);
            shapes.Triangle(spot, left, middle, dark, dark, bright);
            shapes.Triangle(spot, middle, right, dark, bright, dark);
            shapes.Triangle(left, tip, middle, dark, bright, bright);
            shapes.Triangle(middle, tip, right, bright, bright, dark);
        }

        Vector3 Get(float leaf, float reach, float level)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * leaf / leaves);
            return spot + new Vector3(cos * width * reach, height * level, sin * width * reach);
        }
    }
}
