using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace WindyCity;

/// <summary>
/// Makes the simple sounds that need no recording.
/// </summary>
public static class SoundMaker
{
    private const int Rate = 44100;

    /// <summary>
    /// Makes one steady tone.
    /// </summary>
    public static SoundEffect CreateTone(float pitch, float length)
    {
        return Create((int)(Rate * length), i =>
        {
            var time = i / (float)Rate;
            return MathF.Sin(time * pitch * MathHelper.TwoPi) * GetFade(time, length) * 0.6f;
        });
    }

    /// <summary>
    /// Makes the horn of a car: two tones a third apart, each with its overtones.
    /// </summary>
    public static SoundEffect CreateHorn(float pitch, float length)
    {
        return Create((int)(Rate * length), i =>
        {
            var time = i / (float)Rate;
            var value = 0f;
            foreach (var tone in new[] { pitch, pitch * 1.26f })
            {
                for (var overtone = 1; overtone <= 9; overtone++)
                {
                    // keeps the middle overtones strong, as the plate of a horn does, and the high ones soft for the ears
                    value += MathF.Sin(time * tone * overtone * MathHelper.TwoPi) * (overtone is 2 or 3 ? 0.9f : 1f / overtone) * MathF.Exp(-overtone * 0.12f);
                }
            }

            return value * GetFade(time, length) * 0.13f;
        });
    }

    /// <summary>
    /// Makes a noise whose end fades into its start, so that the loop is not heard.
    /// </summary>
    /// <param name="smooth">How much of the high tones stays, from 0 to 1.</param>
    /// <param name="low">How much of the low tones is taken away, from 0 to 1.</param>
    public static SoundEffect CreateNoise(int seed, float smooth, float low, float strength)
    {
        const int fade = Rate / 2;
        var random = new Random(seed);
        var noise = new float[(Rate * 5) + fade];
        var (first, second, deep) = (0f, 0f, 0f);
        for (var i = 0; i < noise.Length; i++)
        {
            first += smooth * ((random.NextSingle() * 2) - 1 - first);
            second += smooth * (first - second);
            deep += 0.06f * (second - deep);
            noise[i] = (second - (deep * low)) * strength;
        }

        return Create(noise.Length - fade, i =>
        {
            var share = MathF.Min(1, i / (float)fade);
            return (noise[i] * MathF.Sqrt(share)) + (i < fade ? noise[noise.Length - fade + i] * MathF.Sqrt(1 - share) : 0);
        });
    }

    private static float GetFade(float time, float length)
    {
        // fades in and out, because a hard edge clicks
        return MathF.Min(1, MathF.Min(time, length - time) / 0.03f);
    }

    private static SoundEffect Create(int count, Func<int, float> getValue)
    {
        var bytes = new byte[count * 2];
        for (var i = 0; i < count; i++)
        {
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(MathHelper.Clamp(getValue(i), -1, 1) * short.MaxValue));
        }

        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }
}
