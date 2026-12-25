using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Gives soft random values that are always the same at the same place.
/// </summary>
public static class Noise
{
    /// <summary>
    /// Gets a value from 0 to 1, which changes smoothly over a distance of one.
    /// </summary>
    public static float Get(float x, float y)
    {
        var (left, top) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (across, down) = (Smooth(x - left), Smooth(y - top));
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(left, top), Hash(left + 1, top), across), MathHelper.Lerp(Hash(left, top + 1), Hash(left + 1, top + 1), across), down);
    }

    /// <summary>
    /// Gets a value from 0 to 1 that repeats itself after a number of steps, for an image without a seam.
    /// </summary>
    public static float GetTiled(float x, float y, int period)
    {
        var (left, top) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (across, down) = (Smooth(x - left), Smooth(y - top));
        var (right, bottom) = ((left + 1) % period, (top + 1) % period);
        (left, top) = (left % period, top % period);
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(left, top), Hash(right, top), across), MathHelper.Lerp(Hash(left, bottom), Hash(right, bottom), across), down);
    }

    private static float Smooth(float value)
    {
        return value * value * (3 - (2 * value));
    }

    private static float Hash(int x, int y)
    {
        var value = unchecked((uint)((x * 374761393) + (y * 668265263)));
        value = unchecked((value ^ (value >> 13)) * 1274126177);
        value ^= value >> 16;
        return (value & 0xFFFFFF) / (float)0xFFFFFF;
    }
}
