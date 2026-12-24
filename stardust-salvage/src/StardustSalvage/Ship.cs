using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardustSalvage;

/// <summary>
/// Draws the ship of Tock and Dot, in the colors of Tock: a round white body with a glass cockpit, two large engines and old patches.
/// It is built once with its light, with the nose at +Z and the feet on the ground.
/// </summary>
public sealed class Ship : IDisposable
{
    private const float Heading = MathHelper.PiOver2 - 0.22f;
    private const float Middle = 2.15f;
    private const float Flat = 0.84f;
    private const float JetPlace = -2.8f;

    private static readonly Vector3 s_white = new(0.84f, 0.84f, 0.88f);
    private static readonly Vector3 s_orange = new(0.9f, 0.48f, 0.18f);
    private static readonly Vector3 s_steel = new(0.5f, 0.52f, 0.6f);
    private static readonly Vector3 s_dark = new(0.17f, 0.18f, 0.24f);
    private static readonly Vector3 s_teal = new(0.3f, 0.56f, 0.56f);
    private static readonly Vector3 s_glow = new(0.5f, 0.82f, 0.94f);
    private static readonly Vector3 s_lamp = new(0.95f, 0.78f, 0.5f);

    // goes from the tail to the nose: the place along the body and the radius
    private static readonly Vector2[] s_body =
        [new(-3.3f, 0.8f), new(-2.6f, 1.08f), new(-1.4f, 1.27f), new(0, 1.3f), new(1.2f, 1.17f), new(2.3f, 0.88f), new(3.2f, 0.52f), new(3.75f, 0.24f), new(3.95f, 0)];

    private static readonly (float Along, float Radius, Vector3 Color)[] s_engine =
    [
        (-1.72f, 0, s_glow), (-1.72f, 0.36f, s_dark), (-1.95f, 0.44f, s_steel), (-1.95f, 0.5f, s_steel), (-1.4f, 0.6f, s_dark), (-1.32f, 0.6f, s_white), (-1.2f, 0.68f, s_white),
        (-0.55f, 0.75f, s_orange), (-0.2f, 0.76f, s_white), (0.35f, 0.75f, s_dark), (0.38f, 0.75f, s_white), (0.95f, 0.7f, s_steel), (1.22f, 0.63f, s_steel),
        (1.25f, 0.55f, s_dark), (0.9f, 0.46f, s_dark),
        (0.88f, 0.17f, s_orange), (1.12f, 0.1f, s_orange), (1.2f, 0, s_orange)
    ];

    private readonly ColorMesh _mesh;
    private readonly ColorMesh _gear;
    private readonly ColorMesh _jets;
    private readonly Look _look;
    private readonly Matrix _turn = Matrix.CreateRotationY(Heading);

    // is the mesh that takes the next surfaces
    private ColorMesh _target;

    public Ship(GraphicsDevice device, Look look)
    {
        (_mesh, _gear, _jets, _look) = (new ColorMesh(device), new ColorMesh(device), new ColorMesh(device), look);
        _target = _mesh;
        BuildBody();
        BuildCockpit();
        foreach (var side in new[] { -1, 1 })
        {
            BuildWing(side);
        }

        BuildTail();
        _target = _gear;
        foreach (var side in new[] { -1, 1 })
        {
            BuildLeg(new(side * 0.75f, 1.35f, -1.5f), new(side * 1.45f, 0, -1.9f));
        }

        BuildLeg(new(0, 1.4f, 2.1f), new(0, 0, 2.45f));
        BuildLadder();
        _target = _jets;
        foreach (var side in new[] { -1, 1 })
        {
            AddTurned(Matrix.CreateTranslation(side * 2.35f, 2.1f, JetPlace),
                [(0, 0.42f, s_glow), (-0.5f, 0.46f, s_glow), (-1.2f, 0.36f, s_glow * 0.94f), (-2.2f, 0.18f, s_glow * 0.86f), (-3, 0, s_glow * 0.8f)]);
        }

        foreach (var mesh in new[] { _mesh, _gear, _jets })
        {
            mesh.Close();
            mesh.SetFog(look.Horizon, look.FogStart, look.FogEnd);
        }
    }

    public void Draw(Vector3 place, float lift, Matrix view, Matrix projection)
    {
        // raises the nose while it leaves
        var pitch = -MathHelper.Clamp(lift * 0.04f, 0, 0.7f);
        var world = Matrix.CreateFromAxisAngle(Vector3.TransformNormal(Vector3.Right, _turn), pitch) * Matrix.CreateTranslation(place + new Vector3(0, lift, 0));
        _mesh.Draw(world, view, projection, DepthStencilState.Default);

        // pulls the legs and the ladder into the body after the start
        var fold = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((lift - 0.6f) / 2.4f, 0, 1));
        if (fold < 1)
        {
            _gear.Draw(Matrix.CreateScale(1 - (0.6f * fold), 1 - (0.7f * fold), 1 - (0.3f * fold)) * Matrix.CreateTranslation(0, 1.5f * fold, 0) * world, view, projection,
                DepthStencilState.Default);
        }

        if (lift > 0)
        {
            // lets the jets grow slowly out of the engines
            var length = MathHelper.Clamp(lift * 0.5f, 0.05f, 1);
            _jets.Draw(Matrix.Invert(_turn) * Matrix.CreateTranslation(0, 0, -JetPlace) * Matrix.CreateScale(1, 1, length) * Matrix.CreateTranslation(0, 0, JetPlace) * _turn
                * world, view, projection, DepthStencilState.Default);
        }
    }

    public void Dispose()
    {
        _mesh.Dispose();
        _gear.Dispose();
        _jets.Dispose();
    }

    private static float[] Split(int count, params float[] seams)
    {
        // puts a very thin line at each seam
        return [.. Enumerable.Range(0, count + 1).Select(i => i / (float)count).Concat(seams.SelectMany(seam => new[] { seam - 0.0022f, seam + 0.0022f })).Order()];
    }

    private static Vector2 GetBody(float along)
    {
        var place = MathHelper.Clamp(along, 0, 1) * (s_body.Length - 1);
        var index = Math.Min((int)place, s_body.Length - 2);
        return Vector2.CatmullRom(s_body[Math.Max(0, index - 1)], s_body[index], s_body[index + 1], s_body[Math.Min(s_body.Length - 1, index + 2)], place - index);
    }

    private static Vector3 GetSkin(float along, float around)
    {
        var (point, angle) = (GetBody(along), around * MathHelper.TwoPi);
        return new Vector3(MathF.Cos(angle) * point.Y, Middle + (MathF.Sin(angle) * point.Y * Flat), point.X);
    }

    private void BuildBody()
    {
        float[] seams = [0.14f, 0.3f, 0.46f, 0.62f, 0.76f];
        float[] lines = [0.09f, 0.41f, 0.59f, 0.91f];
        AddSurface(GetSkin, Split(56, seams), Split(48, lines), (along, around) =>
        {
            var z = GetBody(along).X;
            var height = MathF.Sin(around * MathHelper.TwoPi);
            if (seams.Any(seam => MathF.Abs(seam - along) < 0.002f) || lines.Any(line => MathF.Abs(line - around) < 0.002f))
            {
                return (s_dark * 1.6f, true);
            }

            // tells the panels apart by a small change of the shade
            var shade = 0.96f + (0.05f * ((seams.Count(seam => seam < along) + lines.Count(line => line < around)) % 2));
            var color = z > 3.1f || (z is > -1.85f and < -1.35f) ? s_orange
                : height > 0.965f && z < 0.1f ? s_orange
                : height < -0.6f ? s_steel * 0.75f
                : z is > -0.75f and < -0.05f && around is > 0.52f and < 0.585f ? s_teal : s_white;
            return (color * shade, true);
        }, -1);
        AddTurned(Matrix.CreateTranslation(0, Middle, -1.55f), [.. s_engine.Take(6).Select(point => (point.Along, point.Radius * 1.5f, point.Color)), (-1.2f, 0.7f, s_dark)]);
        foreach (var (along, around) in new[] { (0.27f, 0.055f), (0.37f, 0.055f), (0.27f, 0.445f), (0.37f, 0.445f), (0.48f, 0.445f), (0.48f, 0.055f) })
        {
            AddWindow(along, around);
        }
    }

    /// <summary>
    /// Sets a round window with a warm light into the body.
    /// </summary>
    private void AddWindow(float along, float around)
    {
        var place = GetSkin(along, around);
        var normal = Vector3.Normalize(Vector3.Cross(GetSkin(along, around + 0.01f) - place, GetSkin(along + 0.01f, around) - place));
        AddTurned(Matrix.CreateWorld(place, -normal, Vector3.UnitZ),
            [(-0.05f, 0.25f, s_steel), (0.05f, 0.25f, s_steel), (0.07f, 0.2f, s_steel), (0.05f, 0.17f, s_lamp), (0.03f, 0, s_lamp)]);
    }

    private void BuildCockpit()
    {
        AddSurface((along, around) =>
        {
            var (slide, angle) = (along * MathF.PI, around * MathHelper.TwoPi);
            return new Vector3(MathF.Cos(angle) * MathF.Sin(slide) * 0.74f, 2.86f + (MathF.Sin(angle) * MathF.Sin(slide) * 0.66f), 1.05f - (MathF.Cos(slide) * 1.4f));
        }, Split(28), Split(32), (along, around) =>
        {
            var angle = around * MathHelper.TwoPi;
            var isFrame = MathF.Abs(along - 0.36f) < 0.02f || MathF.Abs(along - 0.68f) < 0.02f || along < 0.16f;
            // lets the glass become lighter to the top, as if the sky was in it
            return (isFrame ? s_white * 0.9f : Vector3.Lerp(new(0.09f, 0.17f, 0.26f), new(0.36f, 0.62f, 0.72f), MathF.Pow(MathF.Max(0, MathF.Sin(angle + 0.4f)), 3)), true);
        }, -1);
    }

    private void BuildWing(int side)
    {
        AddBlade(new(side * 0.9f, 2.1f, 0.55f), new(side * 0.9f, 2.1f, -2.5f), new(side * 4, 2.42f, -1.75f), new(side * 4, 2.42f, -2.85f), 0.17f, 0.05f, Vector3.Up,
            span => span is > 0.8f and < 0.93f ? s_orange : s_white);
        AddTurned(Matrix.CreateTranslation(side * 2.35f, 2.1f, -1.1f), s_engine);
        AddTurned(Matrix.CreateTranslation(side * 4.02f, 2.42f, -2.2f), [(-0.75f, 0, s_steel), (-0.7f, 0.08f, s_steel), (0.35f, 0.1f, s_glow), (0.6f, 0.07f, s_glow),
            (0.68f, 0, s_glow)]);
        AddBlade(new(side * 0.5f, 3.02f, -1.5f), new(side * 0.5f, 2.9f, -3.05f), new(side * 1.2f, 4.35f, -2.85f), new(side * 1.2f, 4.35f, -3.6f), 0.1f, 0.03f,
            new(side, 0.4f, 0), span => span > 0.68f ? s_orange : s_white);
    }

    private void BuildLeg(Vector3 hip, Vector3 foot)
    {
        var knee = Vector3.Lerp(hip, foot, 0.55f);
        AddTube(hip, knee, 0.13f, s_white * 0.85f);
        AddTube(knee, foot + new Vector3(0, 0.1f, 0), 0.075f, s_steel);
        AddTube(hip + new Vector3(0, 0, 0.55f), knee, 0.05f, s_dark * 1.6f);
        AddTurned(Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateTranslation(foot),
            [(0, 0.34f, s_dark), (0.07f, 0.34f, s_dark), (0.1f, 0.3f, s_steel), (0.2f, 0.12f, s_steel), (0.24f, 0, s_steel)]);
    }

    private void BuildTail()
    {
        // carries the tools of a salvager on the roof: a dish, a mast and two tanks
        AddTube(new(0, 3.1f, -0.85f), new(0, 3.62f, -0.85f), 0.05f, s_steel);
        AddTurned(Matrix.CreateRotationX(-0.9f) * Matrix.CreateTranslation(0, 3.6f, -0.85f),
            [(-0.05f, 0, s_steel), (0, 0.12f, s_steel), (0.16f, 0.42f, s_orange), (0.18f, 0.42f, s_white), (0.04f, 0.12f, s_white), (0.02f, 0.03f, s_steel),
                (0.34f, 0.03f, s_orange), (0.36f, 0, s_orange)]);
        AddTube(new(0.42f, 3, -1.15f), new(0.42f, 4.2f, -1.25f), 0.022f, s_steel);
        AddTurned(Matrix.CreateTranslation(0.42f, 4.24f, -1.25f), [(-0.06f, 0, s_lamp), (0, 0.06f, s_lamp), (0.06f, 0, s_lamp)]);
        foreach (var side in new[] { -1, 1 })
        {
            AddTurned(Matrix.CreateTranslation(side * 0.3f, 3.28f, -2.15f), [(-0.6f, 0, s_teal), (-0.52f, 0.15f, s_teal), (-0.42f, 0.2f, s_teal), (-0.06f, 0.2f, s_dark),
                (0.06f, 0.2f, s_teal), (0.42f, 0.2f, s_teal), (0.52f, 0.15f, s_teal), (0.6f, 0, s_teal)]);
        }
    }

    private void BuildLadder()
    {
        // stands on the side that the player sees first
        foreach (var z in new[] { 0.75f, 1.2f })
        {
            AddTube(new(-1.62f, 0, z), new(-0.92f, 2.85f, z), 0.035f, s_steel);
        }

        for (var i = 1; i < 7; i++)
        {
            var place = Vector3.Lerp(new(-1.62f, 0, 0), new(-0.92f, 2.85f, 0), i / 7f);
            AddTube(place + new Vector3(0, 0, 0.75f), place + new Vector3(0, 0, 1.2f), 0.03f, s_orange);
        }
    }

    private void AddTube(Vector3 from, Vector3 to, float radius, Vector3 color)
    {
        var way = to - from;
        var up = MathF.Abs(way.Y) > way.Length() * 0.9f ? Vector3.UnitZ : Vector3.Up;
        AddTurned(Matrix.CreateWorld(from, -Vector3.Normalize(way), up), [(0, 0, color), (0, radius, color), (way.Length(), radius, color), (way.Length(), 0, color)], 12);
    }

    /// <summary>
    /// Turns a line around the Z axis of a place, with a sharp edge at each of its points.
    /// </summary>
    private void AddTurned(Matrix place, (float Along, float Radius, Vector3 Color)[] line, int sides = 28)
    {
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var (from, to) = (line[i], line[i + 1]);
            AddSurface((along, around) =>
            {
                var (radius, angle) = (MathHelper.Lerp(from.Radius, to.Radius, along), around * MathHelper.TwoPi);
                return Vector3.Transform(new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, MathHelper.Lerp(from.Along, to.Along, along)), place);
            }, [0, 1], Split(sides), (_, _) => (from.Color, from.Color != s_glow && from.Color != s_lamp), -1);
        }
    }

    /// <summary>
    /// Adds a wing between its root and its tip, thick in front and thin behind.
    /// </summary>
    private void AddBlade(Vector3 front, Vector3 back, Vector3 tipFront, Vector3 tipBack, float thick, float tipThick, Vector3 up, Func<float, Vector3> getColor)
    {
        up.Normalize();
        foreach (var side in new[] { -1, 1 })
        {
            AddSurface((span, chord) =>
            {
                var height = MathHelper.Lerp(thick, tipThick, span) * MathF.Sin(MathF.Pow(chord, 0.55f) * MathF.PI);
                return Vector3.Lerp(Vector3.Lerp(front, tipFront, span), Vector3.Lerp(back, tipBack, span), chord) + (up * side * MathF.Max(0.004f, height));
            }, Split(20, 0.35f, 0.62f), Split(14, 0.72f), (span, chord) =>
            {
                var isLine = MathF.Abs(span - 0.35f) < 0.002f || MathF.Abs(span - 0.62f) < 0.002f || MathF.Abs(chord - 0.72f) < 0.002f;
                return (isLine ? s_dark * 1.6f : chord < 0.08f ? s_steel : getColor(span), true);
            }, 0, up * side);
        }
    }

    /// <summary>
    /// Adds a smooth surface. The sign or the hint tells which of its sides is outside.
    /// </summary>
    private void AddSurface(Func<float, float, Vector3> getPoint, float[] first, float[] second, Func<float, float, (Vector3 Color, bool IsLit)> getColor, int sign,
        Vector3 hint = default)
    {
        for (var i = 0; i + 1 < first.Length; i++)
        {
            for (var j = 0; j + 1 < second.Length; j++)
            {
                if (first[i + 1] - first[i] < 0.00001f || second[j + 1] - second[j] < 0.00001f)
                {
                    continue;
                }

                var (color, isLit) = getColor((first[i] + first[i + 1]) / 2, (second[j] + second[j + 1]) / 2);
                var (a, b, c, d) = (Get(first[i], second[j]), Get(first[i + 1], second[j]), Get(first[i + 1], second[j + 1]), Get(first[i], second[j + 1]));
                _target.Add(a.Place, a.Color, b.Place, b.Color, c.Place, c.Color);
                _target.Add(a.Place, a.Color, c.Place, c.Color, d.Place, d.Color);

                (Vector3 Place, Color Color) Get(float u, float v)
                {
                    const float step = 0.004f;
                    // stays inside at the ends, where the surface can close to a point
                    var (x, y) = (MathHelper.Clamp(u, 2 * step, 1 - (2 * step)), MathHelper.Clamp(v, 0, 1));
                    var normal = Vector3.Cross(getPoint(x + step, y) - getPoint(x - step, y), getPoint(x, y + step) - getPoint(x, y - step));
                    normal = normal.LengthSquared() < 1e-14f ? Vector3.Up : Vector3.Normalize(normal);
                    normal *= hint != default ? Vector3.Dot(normal, hint) < 0 ? -1 : 1 : sign;
                    var place = Vector3.Transform(getPoint(u, v), _turn);
                    return (place, isLit ? Shade(color, Vector3.TransformNormal(normal, _turn), place) : new Color(color));
                }
            }
        }
    }

    private Color Shade(Vector3 color, Vector3 normal, Vector3 place)
    {
        var sun = MathF.Max(0, -Vector3.Dot(normal, Vector3.Normalize(_look.SunWay)));
        // darkens what is near the ground, and gives the metal a wide soft shine
        var near = 0.72f + (0.28f * MathHelper.Clamp(place.Y / 2.2f, 0, 1));
        var light = (_look.Ambient * near * (0.86f + (0.24f * normal.Y))) + (_look.Sun * sun * 1.15f);
        return new Color(Vector3.Min((color * light) + (_look.Sun * (0.22f * MathF.Pow(sun, 9))), new Vector3(0.95f)));
    }
}
