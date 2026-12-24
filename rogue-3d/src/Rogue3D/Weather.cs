using Microsoft.Xna.Framework;
using SampleKit;

namespace Rogue3D;

/// <summary>
/// Draws what floats in the air outside: leaves in the wood, mist among the graves, snow in the pass. It stays slow and soft.
/// </summary>
public static class Weather
{
    private const float HalfWidth = 13;
    private const float HalfDepth = 10;
    private const float Height = 7;

    private static readonly Color[] s_leaves = [new(196, 112, 44), new(206, 152, 60), new(158, 78, 42)];

    public static void Draw(Shapes shapes, Matrix camera, Vector3 center, Ground ground, float time)
    {
        switch (ground)
        {
            case Ground.Wood:
                DrawLeaves(shapes, center, time);
                break;
            case Ground.Graveyard:
                DrawMist(shapes, center, time);
                break;
            case Ground.Snow:
                DrawSnow(shapes, camera, center, time);
                break;
        }
    }

    private static void DrawLeaves(Shapes shapes, Vector3 center, float time)
    {
        for (var i = 0; i < 46; i++)
        {
            var swing = MathF.Sin((time * 1.3f) + i);
            var place = GetPlace(i, center, time, new Vector3(0.5f, -0.55f, 0.25f)) + new Vector3(swing * 0.4f, 0, 0);
            var turn = Matrix.CreateFromYawPitchRoll((time * 0.8f) + i, swing * 0.9f, i);
            var color = s_leaves[i % s_leaves.Length] * GetStrength(place, center);
            shapes.Quad(
                place - (turn.Right * 0.09f), place + (turn.Up * 0.055f), place + (turn.Right * 0.09f), place - (turn.Up * 0.055f), color);
        }
    }

    private static void DrawSnow(Shapes shapes, Matrix camera, Vector3 center, float time)
    {
        for (var i = 0; i < 170; i++)
        {
            var place = GetPlace(i, center, time, new Vector3(0.55f, -0.85f, 0.2f)) + new Vector3(MathF.Sin((time * 0.9f) + i) * 0.25f, 0, 0);
            var size = 0.045f + (0.03f * (i % 3));
            var color = new Color(214, 222, 236) * (0.75f * GetStrength(place, center));
            shapes.Disc(place, camera.Right * size, camera.Up * size, color, Color.Transparent);
        }
    }

    private static void DrawMist(Shapes shapes, Vector3 center, float time)
    {
        for (var i = 0; i < 16; i++)
        {
            var place = GetPlace(i, center, time, new Vector3(0.22f, 0, 0.05f));
            var height = 0.16f + (0.02f * i);
            var color = new Color(120, 140, 175) * (0.17f * GetStrength(place with { Y = 1 }, center));
            shapes.Disc(place with { Y = height }, new Vector3(3.6f, 0, 0), new Vector3(0, 0, -1.9f), color, Color.Transparent);
        }
    }

    /// <summary>
    /// Finds where a flake is. It leaves on one side and comes back on the other, around the center of the view.
    /// </summary>
    private static Vector3 GetPlace(int index, Vector3 center, float time, Vector3 wind)
    {
        var (x, y, z) = (index * 0.618034f % 1, index * 0.754878f % 1, index * 0.569840f % 1);
        return new Vector3(
            center.X + Wrap((x * 2 * HalfWidth) + (wind.X * time) - center.X, HalfWidth),
            Wrap((y * Height) + (wind.Y * time) - (Height / 2), Height / 2) + (Height / 2),
            center.Z + Wrap((z * 2 * HalfDepth) + (wind.Z * time) - center.Z, HalfDepth));

        static float Wrap(float value, float half)
        {
            return value - (2 * half * MathF.Floor((value + half) / (2 * half)));
        }
    }

    /// <summary>
    /// Fades near the limits, so that nothing appears or leaves suddenly.
    /// </summary>
    private static float GetStrength(Vector3 place, Vector3 center)
    {
        var sides = MathF.Min(HalfWidth - MathF.Abs(place.X - center.X), HalfDepth - MathF.Abs(place.Z - center.Z)) / 2;
        return MathHelper.Clamp(MathF.Min(sides, MathF.Min(place.Y, Height - place.Y) * 1.5f), 0, 1);
    }
}
