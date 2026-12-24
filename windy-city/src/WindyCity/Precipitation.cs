using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Lets rain or snow fall in a box that follows the eye. The drops stay in the world, so that the car drives through them.
/// </summary>
public sealed class Precipitation
{
    public static readonly Vector3 Size = new(26, 13, 26);

    private static readonly Vector3 s_rain = new(1.2f, -11, 0.8f);
    private static readonly Vector3 s_snow = new(0.7f, -1.5f, 0.5f);

    private readonly Vector3[] _starts;

    public Precipitation(int count, Random random)
    {
        _starts = [.. Enumerable.Range(0, count).Select(_ => new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * Size)];
    }

    /// <summary>
    /// Gets each drop, with the way that the eye sees it move: a car at speed makes long lines of the rain.
    /// </summary>
    /// <param name="speed">The speed of the eye, in meters per second.</param>
    public IEnumerable<(Vector3 Place, Vector3 Streak)> GetDrops(Sky sky, Vector3 eye, Vector3 speed, float time)
    {
        var fall = sky == Sky.Rain ? s_rain : s_snow;
        // shows a short moment, because longer lines fill the picture and tire the eyes
        var streak = (fall - speed) * (sky == Sky.Rain ? 0.022f : 0.004f);
        for (var i = 0; i < _starts.Length; i++)
        {
            var place = _starts[i] + (fall * time);
            if (sky == Sky.Snow)
            {
                place += new Vector3(MathF.Sin((time * 0.9f) + i), 0, MathF.Cos((time * 0.7f) + (i * 1.7f))) * 0.4f;
            }

            var low = eye - (Size / 2);
            yield return (low + new Vector3(Wrap(place.X - low.X, Size.X), Wrap(place.Y - low.Y, Size.Y), Wrap(place.Z - low.Z, Size.Z)), streak);
        }
    }

    private static float Wrap(float value, float size)
    {
        return value - (MathF.Floor(value / size) * size);
    }
}
