using Microsoft.Xna.Framework;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Draws the hammer of Tock, in the colors of his body: a heavy round head with two steel faces, and a long handle.
/// </summary>
public sealed class Hammer
{
    // is the place of the head, from the middle of the handle
    private const float Head = 0.5f;
    private const int Sides = 18;

    private static readonly Vector3 s_steel = new(0.58f, 0.61f, 0.7f);
    private static readonly Vector3 s_dark = new(0.2f, 0.21f, 0.27f);
    private static readonly Vector3 s_white = new(0.86f, 0.86f, 0.9f);
    private static readonly Vector3 s_orange = new(0.9f, 0.5f, 0.2f);
    private static readonly Vector3 s_light = new(0.42f, 0.78f, 0.9f);

    // goes from one face to the other: the place along the axis, the radius, and the color until the next point
    private static readonly (float Along, float Radius, Vector3 Color)[] s_head =
    [
        (-0.37f, 0, s_steel), (-0.37f, 0.15f, s_steel), (-0.345f, 0.185f, s_steel), (-0.25f, 0.185f, s_dark), (-0.24f, 0.15f, s_light), (-0.205f, 0.15f, s_dark),
        (-0.195f, 0.195f, s_white), (-0.175f, 0.215f, s_white), (-0.075f, 0.215f, s_orange), (-0.07f, 0.225f, s_orange), (0.07f, 0.225f, s_orange), (0.075f, 0.215f, s_white),
        (0.175f, 0.215f, s_white), (0.195f, 0.195f, s_dark), (0.205f, 0.15f, s_light), (0.24f, 0.15f, s_dark), (0.25f, 0.185f, s_steel), (0.345f, 0.185f, s_steel),
        (0.37f, 0.15f, s_steel), (0.37f, 0, s_steel)
    ];

    private static readonly (float Along, float Radius, Vector3 Color)[] s_handle = CreateHandle();

    private static readonly Vector3 s_gold = new(0.86f, 0.66f, 0.28f);

    private Vector3 _ambient = new(0.6f);
    private Vector3 _sun = Vector3.One;
    private Vector3 _way = Vector3.Down;
    private Vector3 _eye;

    /// <summary>
    /// Gets or sets if the steel is gold, for a hero who helped all the friends.
    /// </summary>
    public bool IsGolden { get; set; }

    public void SetLight(Vector3 ambient, Vector3 sun, Vector3 way, Vector3 eye)
    {
        (_ambient, _sun, _way, _eye) = (ambient, sun, Vector3.Normalize(way), eye);
    }

    public void Draw(Shapes shapes, Vector3 middle, Vector3 handle, Vector3 face)
    {
        var side = Vector3.Normalize(Vector3.Cross(handle, face));
        face = Vector3.Cross(side, handle);
        Turn(shapes, middle, handle, face, side, s_handle);
        Turn(shapes, middle + (handle * Head), face, handle, side, s_head);
    }

    /// <summary>
    /// Gets the place of the head, for the trail of a blow.
    /// </summary>
    public static Vector3 GetHead(Vector3 hand, Vector3 handle, float along = 1)
    {
        return hand + (handle * (BlowPose.Grip + Head) * along);
    }

    private static (float, float, Vector3)[] CreateHandle()
    {
        var points = new List<(float, float, Vector3)> { (-0.86f, 0, s_steel), (-0.86f, 0.045f, s_steel), (-0.84f, 0.062f, s_steel), (-0.79f, 0.062f, s_steel), (-0.77f, 0.04f, s_dark) };
        // gives the grip soft rings, which the hands hold
        for (var i = 0; i < 9; i++)
        {
            var along = -0.75f + (i * 0.058f);
            points.AddRange([(along, 0.04f, s_orange), (along + 0.012f, 0.05f, s_orange), (along + 0.044f, 0.05f, s_dark)]);
        }

        points.AddRange([(-0.22f, 0.036f, s_dark), (0.2f, 0.036f, s_dark), (0.21f, 0.07f, s_steel), (0.3f, 0.1f, s_steel), (0.7f, 0.1f, s_steel), (0.75f, 0.075f, s_steel), (0.76f, 0, s_steel)]);
        return [.. points];
    }

    /// <summary>
    /// Turns a line around an axis, with soft light over the round sides.
    /// </summary>
    private void Turn(Shapes shapes, Vector3 center, Vector3 axis, Vector3 up, Vector3 side, (float Along, float Radius, Vector3 Color)[] line)
    {
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var (from, to) = (line[i], line[i + 1]);
            var slope = new Vector2(to.Radius - from.Radius, to.Along - from.Along);
            if (slope.LengthSquared() < 0.0000001f)
            {
                continue;
            }

            slope.Normalize();
            for (var j = 0; j < Sides; j++)
            {
                var (first, second) = (GetWay(j), GetWay(j + 1));
                var (a, b) = (Place(from, first), Place(from, second));
                var (c, d) = (Place(to, second), Place(to, first));
                var (shadeA, shadeB) = (Shade(a, first), Shade(b, second));
                shapes.Triangle(a, b, c, shadeA, shadeB, shadeB);
                shapes.Triangle(a, c, d, shadeA, shadeB, shadeA);
            }

            Color Shade(Vector3 place, Vector3 way)
            {
                var normal = Vector3.Normalize((way * slope.Y) - (axis * slope.X));
                if (from.Color == s_light)
                {
                    return new Color(from.Color);
                }

                var light = _ambient + (_sun * MathF.Max(0, -Vector3.Dot(normal, _way)));
                // adds a wide shine, which makes the steel look like steel and never sparkles
                var half = Vector3.Normalize(Vector3.Normalize(_eye - place) - _way);
                var shine = MathF.Pow(MathF.Max(0, Vector3.Dot(normal, half)), 14) * (from.Color == s_steel ? 0.3f : 0.12f);
                return new Color(Vector3.Min((IsGolden && from.Color == s_steel ? s_gold : from.Color) * light, new Vector3(0.94f)) + (_sun * shine));
            }
        }

        Vector3 GetWay(int step)
        {
            var angle = step * MathHelper.TwoPi / Sides;
            return (up * MathF.Cos(angle)) + (side * MathF.Sin(angle));
        }

        Vector3 Place((float Along, float Radius, Vector3 Color) point, Vector3 way)
        {
            return center + (axis * point.Along) + (way * point.Radius);
        }
    }
}
