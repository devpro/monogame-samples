using Microsoft.Xna.Framework;

namespace LanternSky;

/// <summary>
/// Gives soft random numbers for each place, which are always the same.
/// </summary>
public static class Noise
{
    public static float Get(float x, float y)
    {
        var (left, top) = (MathF.Floor(x), MathF.Floor(y));
        var (across, down) = (Smooth(x - left), Smooth(y - top));
        var (column, row) = ((int)left, (int)top);
        return MathHelper.Lerp(
            MathHelper.Lerp(Pick(column, row), Pick(column + 1, row), across),
            MathHelper.Lerp(Pick(column, row + 1), Pick(column + 1, row + 1), across), down);
    }

    /// <summary>
    /// Adds smaller and smaller waves. The result stays from 0 to 1.
    /// </summary>
    public static float Sum(Vector2 place, int octaves)
    {
        var (sum, total, size) = (0f, 0f, 1f);
        for (var i = 0; i < octaves; i++)
        {
            sum += Get(place.X, place.Y) * size;
            total += size;
            size *= 0.5f;
            // turns each wave, because all of them on one grid would show it
            place = new Vector2((place.X * 1.62f) + (place.Y * 1.18f) + 17.3f, (place.Y * 1.62f) - (place.X * 1.18f) + 9.1f);
        }

        return sum / total;
    }

    /// <summary>
    /// Adds waves with sharp crests, such as those of mountains.
    /// </summary>
    public static float Crests(Vector2 place, int octaves)
    {
        var (sum, total, size, last) = (0f, 0f, 1f, 1f);
        for (var i = 0; i < octaves; i++)
        {
            var crest = 1 - MathF.Abs((Get(place.X, place.Y) * 2) - 1);
            crest *= crest * last;
            sum += crest * size;
            total += size;
            // keeps the valleys smooth, because small crests stand on large ones only
            last = MathHelper.Clamp(crest * 1.6f, 0, 1);
            size *= 0.5f;
            place = new Vector2((place.X * 1.62f) + (place.Y * 1.18f) + 5.7f, (place.Y * 1.62f) - (place.X * 1.18f) + 31.9f);
        }

        return sum / total;
    }

    public static float Smooth(float amount)
    {
        amount = MathHelper.Clamp(amount, 0, 1);
        return amount * amount * (3 - (2 * amount));
    }

    /// <summary>
    /// Gives one random number from 0 to 1 for each cell of a grid.
    /// </summary>
    public static float Pick(int x, int y)
    {
        var number = unchecked((uint)((x * 374761393) + (y * 668265263)));
        number = (number ^ (number >> 13)) * 1274126177;
        return ((number ^ (number >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
    }
}
