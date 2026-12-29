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

    /// <summary>
    /// Makes two bars of soft and deep drums, which can be repeated.
    /// </summary>
    public static float[] Drums()
    {
        const float beat = 0.3f;
        var song = new float[(int)(beat * 16 * Rate)];
        foreach (var (place, frequency, volume) in ((int, float, float)[])
            [(0, 58, 0.8f), (3, 58, 0.45f), (4, 82, 0.5f), (6, 58, 0.6f), (8, 58, 0.8f), (10, 82, 0.4f), (11, 58, 0.5f), (12, 98, 0.5f), (14, 82, 0.45f), (15, 98, 0.3f)])
        {
            // falls a little in its tone, as the skin of a large drum does
            Mix(song, place * beat, 0.8f, volume, (time, _) => MathF.Min(1, time * 130) * MathF.Exp(-time * 7) * MathF.Sin(MathF.Tau * ((frequency * time) + (1.6f * (1 - MathF.Exp(-time * 14))))));
        }

        return song;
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

    private static void Mix(float[] song, float start, float length, float volume, Func<float, float, float> getValue)
    {
        var first = (int)(start * Rate);
        for (var i = 0; i < (int)(length * Rate); i++)
        {
            var time = i / (float)Rate;
            song[(first + i) % song.Length] += getValue(time, time / length) * volume;
        }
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
