using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace LanternSky;

public enum WeatherKind
{
    Clear,
    Rain,
    Snow,
    Petals,
    Embers,
    Fireflies
}

/// <summary>
/// Draws what falls or floats in the air around the camera. Each piece comes back on the other side, so that a few of them fill the whole world.
/// </summary>
public static class Weather
{
    private const float Room = 130;

    private static readonly Vector4[] s_pieces = CreatePieces();

    public static void Draw(Shapes shapes, WeatherKind kind, Matrix view, Matrix projection, float time, Vector3 flight)
    {
        var (count, wind, size, color) = kind switch
        {
            WeatherKind.Rain => (1500, new Vector3(9, -88, 5), 0.05f, new Color(196, 216, 226) * 0.5f),
            WeatherKind.Snow => (1300, new Vector3(6, -8, 4), 0.2f, new Color(226, 232, 244) * 0.75f),
            WeatherKind.Petals => (620, new Vector3(9, -5, 6), 0.3f, new Color(244, 188, 206)),
            WeatherKind.Embers => (420, new Vector3(5, 9, 3), 0.17f, new Color(255, 146, 66)),
            WeatherKind.Fireflies => (420, new Vector3(1.4f, 0.5f, 1.1f), 0.2f, new Color(150, 236, 190)),
            _ => (0, Vector3.Zero, 0, Color.White)
        };
        if (count == 0)
        {
            return;
        }

        var camera = Matrix.Invert(view);
        var eye = camera.Translation;
        shapes.BlendState = kind is WeatherKind.Embers or WeatherKind.Fireflies ? BlendState.Additive : BlendState.AlphaBlend;
        shapes.Begin(view, projection);
        for (var i = 0; i < count; i++)
        {
            var piece = s_pieces[i];
            var sway = kind == WeatherKind.Rain ? Vector3.Zero
                : new Vector3(MathF.Sin((time * 0.9f) + (piece.W * 40)), 0.4f * MathF.Sin((time * 0.7f) + (piece.W * 70)), MathF.Cos((time * 0.8f) + (piece.W * 50))) * 2.4f;
            var place = (new Vector3(piece.X, piece.Y, piece.Z) * Room) + (wind * (time * (0.8f + (piece.W * 0.4f)))) + sway - eye;
            place = new Vector3(Wrap(place.X), Wrap(place.Y), Wrap(place.Z));
            var distance = place.Length();
            // fades at the border of the room, and near the eye, where a piece would be as large as the ship
            var strength = MathHelper.Clamp((Room / 2 - distance) / 16, 0, 1) * MathHelper.Clamp((distance - 7) / 10, 0, 1);
            if (strength <= 0 || Vector3.Dot(place, camera.Forward) < 0)
            {
                continue;
            }

            place += eye;
            switch (kind)
            {
                case WeatherKind.Rain:
                    {
                        // leans with the flight, as the rain on the window of a train does
                        var way = Vector3.Normalize(wind - (flight * 0.35f));
                        var side = Vector3.Normalize(Vector3.Cross(way, place - eye)) * size;
                        shapes.Triangle(place - side, place + side, place - (way * 4.6f), color * strength, color * strength, Color.Transparent);
                        break;
                    }

                case WeatherKind.Petals:
                    {
                        var turn = Matrix.CreateFromYawPitchRoll(piece.W * 30, (time * 1.7f) + (piece.W * 60), (time * 1.1f) + (piece.W * 90));
                        var tone = Color.Lerp(color, new Color(255, 226, 232), piece.W) * strength;
                        shapes.Triangle(place - (turn.Right * size), place + (turn.Up * size * 0.6f), place + (turn.Right * size), tone);
                        shapes.Triangle(place - (turn.Right * size), place - (turn.Up * size * 0.6f), place + (turn.Right * size), tone);
                        break;
                    }

                default:
                    {
                        // breathes slowly, because a light that blinks is hard on the eyes
                        var breath = kind == WeatherKind.Snow ? 1 : 0.55f + (0.45f * MathF.Sin((time * 0.8f) + (piece.W * 90)));
                        Dot(place, size * (0.6f + piece.W), color * (strength * breath));
                        break;
                    }
            }
        }

        shapes.End();
        shapes.BlendState = BlendState.Opaque;

        void Dot(Vector3 place, float radius, Color tone)
        {
            for (var side = 0; side < 6; side++)
            {
                var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * side / 6);
                var (nextSin, nextCos) = MathF.SinCos(MathHelper.TwoPi * (side + 1) / 6);
                shapes.Triangle(place, place + (((camera.Right * cos) + (camera.Up * sin)) * radius * 1.6f),
                    place + (((camera.Right * nextCos) + (camera.Up * nextSin)) * radius * 1.6f), tone, Color.Transparent, Color.Transparent);
            }
        }
    }

    private static float Wrap(float value)
    {
        return value - (MathF.Floor((value / Room) + 0.5f) * Room);
    }

    private static Vector4[] CreatePieces()
    {
        var random = new Random(12);
        return [.. Enumerable.Range(0, 1500).Select(_ => new Vector4(random.NextSingle(), random.NextSingle(), random.NextSingle(), random.NextSingle()))];
    }
}
