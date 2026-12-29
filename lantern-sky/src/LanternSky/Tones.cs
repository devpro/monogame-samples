namespace LanternSky;

/// <summary>
/// Makes the sounds out of numbers. Each list is one channel, from -1 to 1.
/// </summary>
public static class Tones
{
    public const int Rate = 22050;

    /// <summary>
    /// Makes a bell that dies away.
    /// </summary>
    public static float[] Bell(float frequency, float length)
    {
        return Make(length, time => MathF.Exp(-time * 4.2f / length) * MathF.Min(1, time * 160)
            * ((Wave(frequency, time) * 0.62f) + (Wave(frequency * 2.01f, time) * 0.24f * MathF.Exp(-time * 5)) + (Wave(frequency * 3.02f, time) * 0.1f * MathF.Exp(-time * 9))));
    }

    /// <summary>
    /// Makes a tone that slides, such as the one of a dart of light.
    /// </summary>
    public static float[] Slide(float from, float to, float length)
    {
        var turn = 0f;
        return Make(length, time =>
        {
            var part = time / length;
            turn += (from + ((to - from) * part)) / Rate;
            return MathF.Sin(turn * MathF.Tau) * MathF.Min(1, time * 220) * (1 - part) * (1 - part) * 0.7f;
        });
    }

    /// <summary>
    /// Makes a short breath of air. It has no tone, because one that comes back with each shot of a row soon tires the ear.
    /// </summary>
    public static float[] Breath(float length, int seed)
    {
        var random = new Random(seed);
        var (low, lower) = (0f, 0f);
        return Make(length, time =>
        {
            var part = time / length;
            // loses its bright part first, as something that flies away
            var softness = 0.22f * (1 - (part * 0.8f));
            low += ((random.NextSingle() * 2) - 1 - low) * softness;
            lower += (low - lower) * softness;
            return lower * 2.2f * MathF.Min(1, time * 60) * (1 - part) * (1 - part);
        });
    }

    /// <summary>
    /// Makes a wind that can be repeated without a joint.
    /// </summary>
    public static float[] Wind(float length, float softness, int seed)
    {
        var random = new Random(seed);
        var count = (int)(length * Rate);
        var overlap = count / 4;
        var noise = new float[count + overlap];
        var (low, lower) = (0f, 0f);
        for (var i = 0; i < noise.Length; i++)
        {
            low += ((random.NextSingle() * 2) - 1 - low) * softness;
            lower += (low - lower) * softness;
            noise[i] = lower;
        }

        // mixes the end into the start, so that nobody hears where the wind begins again
        for (var i = 0; i < overlap; i++)
        {
            var part = i / (float)overlap;
            noise[i] = (noise[i] * MathF.Sqrt(part)) + (noise[count + i] * MathF.Sqrt(1 - part));
        }

        var peak = noise.Take(count).Max(MathF.Abs);
        return [.. noise.Take(count).Select(value => value / peak * 0.9f)];
    }

    public static byte[] ToBytes(float[] tone)
    {
        var bytes = new byte[tone.Length * 2];
        for (var i = 0; i < tone.Length; i++)
        {
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(Math.Clamp(tone[i], -1, 1) * short.MaxValue));
        }

        return bytes;
    }

    private static float Wave(float frequency, float time)
    {
        return MathF.Sin(frequency * time * MathF.Tau);
    }

    private static float[] Make(float length, Func<float, float> getValue)
    {
        return [.. Enumerable.Range(0, (int)(length * Rate)).Select(i => getValue(i / (float)Rate))];
    }
}
