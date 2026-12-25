using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace FallenKeep;

/// <summary>
/// Lets the wind blow over the land, stronger around the keep. It is made from noise, so it needs no recording.
/// </summary>
public sealed class WindSound : IDisposable
{
    private const int Rate = 44100;

    private readonly SoundEffect _effect;
    private readonly SoundEffectInstance _instance;

    private WindSound(SoundEffect effect)
    {
        _effect = effect;
        _instance = effect.CreateInstance();
        _instance.IsLooped = true;
        _instance.Volume = 0;
        _instance.Play();
    }

    /// <summary>
    /// Starts the wind, or gives nothing on a computer without sound.
    /// </summary>
    public static WindSound? TryStart()
    {
        try
        {
            return new WindSound(CreateWind());
        }
        catch (NoAudioHardwareException)
        {
            return null;
        }
    }

    /// <param name="share">How much of the wind is heard, from 0 to 1.</param>
    public void Step(float time, float z, float share)
    {
        var gust = 0.5f + (0.3f * MathF.Sin(time * 0.37f)) + (0.2f * MathF.Sin((time * 0.83f) + 1));
        var height = Land.Ease(120, 0, z);
        _instance.Volume = MathHelper.Clamp(0.12f + (gust * 0.16f) + (height * 0.10f), 0, 1) * Land.Ease(0, 3, time) * share;
        _instance.Pitch = MathHelper.Clamp((gust * 0.3f) - 0.25f, -1, 1);
    }

    public void Dispose()
    {
        _instance.Dispose();
        _effect.Dispose();
    }

    private static SoundEffect CreateWind()
    {
        const int length = Rate * 6;
        const int fade = Rate;
        var random = new Random(5);
        var noise = new float[length + fade];
        var (first, second) = (0f, 0f);
        for (var i = 0; i < noise.Length; i++)
        {
            first += 0.045f * ((random.NextSingle() * 2) - 1 - first);
            second += 0.06f * (first - second);
            noise[i] = second * 7;
        }

        var bytes = new byte[length * 2];
        for (var i = 0; i < length; i++)
        {
            // mixes the end into the start, so that the loop is not heard
            var share = MathF.Min(1, i / (float)fade);
            var value = (noise[i] * MathF.Sqrt(share)) + (i < fade ? noise[length + i] * MathF.Sqrt(1 - share) : 0);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(MathHelper.Clamp(value, -1, 1) * short.MaxValue));
        }

        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }
}
