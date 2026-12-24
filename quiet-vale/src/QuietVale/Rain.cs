using Microsoft.Xna.Framework;
using SampleKit;

namespace QuietVale;

/// <summary>
/// The rain around the camera, and the sea around the quays.
/// </summary>
public sealed class Rain
{
    private const int Count = 1000;
    private const float Cell = 9;
    private const int Cells = 14;

    private static readonly Vector3 s_room = new(30, 16, 30);

    // leans a little, as rain does in the wind of the sea
    private static readonly Vector3 s_fall = Vector3.Normalize(new Vector3(0.16f, -1, 0.07f));

    private readonly Vector4[] _drops;

    public Rain()
    {
        var random = new Random(8);
        _drops = [.. Enumerable.Range(0, Count).Select(_ => new Vector4(
            random.NextSingle() * s_room.X, random.NextSingle() * s_room.Y, random.NextSingle() * s_room.Z, random.NextSingle()))];
    }

    /// <summary>
    /// Draws the drops as long and pale lines. They move by less than their length in a frame, so that the eyes see them glide.
    /// </summary>
    public void DrawDrops(Shapes shapes, Vector3 camera, Matrix view, float time, float strength)
    {
        foreach (var drop in _drops)
        {
            // hides whole drops one after the other when the rain gets thin
            if (drop.W > strength)
            {
                continue;
            }

            var way = s_fall * (time * (8 + (2 * drop.W)));
            var place = new Vector3(
                Snow.Wrap(drop.X + way.X - camera.X, s_room.X), Snow.Wrap(drop.Y + way.Y - camera.Y, s_room.Y), Snow.Wrap(drop.Z + way.Z - camera.Z, s_room.Z));
            var distance = place.Length();
            var fade = MathHelper.Clamp((distance - 2.5f) / 3, 0, 1) * MathHelper.Clamp((14.5f - distance) / 5, 0, 1) * MathHelper.Clamp((7.8f - MathF.Abs(place.Y)) / 2, 0, 1);
            if (fade <= 0)
            {
                continue;
            }

            var side = view.Right * 0.011f;
            var center = camera + place;
            var tail = center - (s_fall * 0.6f);
            var color = new Color(196, 208, 224) * (0.34f * fade);
            shapes.Triangle(center - side, center + side, tail, color, color, Color.Transparent);
        }
    }

    /// <summary>
    /// Draws the sea in cells around the camera, because the fog of one large plane would be wrong.
    /// </summary>
    public static void DrawSea(Shapes shapes, Vector3 camera, Vector3 forward, float time, Look look)
    {
        var deep = Vector3.Lerp(new Vector3(0.2f, 0.31f, 0.38f), look.Zenith, 0.35f);
        var light = Vector3.Lerp(new Vector3(0.36f, 0.48f, 0.53f), look.Horizon, 0.45f);
        var first = new Point((int)MathF.Floor(camera.X / Cell), (int)MathF.Floor(camera.Z / Cell));
        for (var x = first.X - Cells; x < first.X + Cells; x++)
        {
            for (var z = first.Y - Cells; z < first.Y + Cells; z++)
            {
                var middle = new Vector3((x + 0.5f) * Cell, Land.WaterLevel, (z + 0.5f) * Cell) - camera;
                if (Vector3.Dot(middle, forward) < -Cell)
                {
                    continue;
                }

                var (a, b, c, d) = (GetPoint(x, z), GetPoint(x + 1, z), GetPoint(x + 1, z + 1), GetPoint(x, z + 1));
                shapes.Triangle(a.Place, b.Place, c.Place, a.Color, b.Color, c.Color);
                shapes.Triangle(a.Place, c.Place, d.Place, a.Color, c.Color, d.Color);
            }
        }

        (Vector3 Place, Color Color) GetPoint(int x, int z)
        {
            // swells slowly, and never moves the light quickly
            var swell = MathF.Sin((x * 1.3f) + (z * 0.8f) + (time * 0.5f)) + MathF.Sin((x * 0.5f) - (z * 1.1f) + (time * 0.37f));
            var tone = MathHelper.Clamp(0.35f + (0.18f * swell), 0, 1);
            return (new Vector3(x * Cell, Land.WaterLevel + (0.04f * swell), z * Cell), new Color(Vector3.Lerp(deep, light, tone)));
        }
    }
}
