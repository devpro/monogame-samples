using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace FallenKeep;

/// <summary>
/// Rings a soft bell of two tones, for a knight who grows stronger or finds a treasure. It is made from waves, so it needs no recording.
/// </summary>
public static class Bell
{
    private const int Rate = 44100;
    private const float Length = 2.8f;

    // are the height, the strength and the end of each part of the sound: a high one fades first, as in a real bell
    private static readonly (float Pitch, float Share, float Fall)[] s_parts =
    [
        (1, 1, 1.5f), (2, 0.42f, 2.2f), (3.01f, 0.16f, 3.4f), (4.17f, 0.07f, 5.5f)
    ];

    public static SoundEffect Create()
    {
        var bytes = new byte[(int)(Rate * Length) * 2];
        for (var i = 0; i < bytes.Length / 2; i++)
        {
            var time = i / (float)Rate;
            // answers the first tone with its fifth, which sounds open and calm
            var value = GetTone(220, time) + (0.8f * GetTone(330, time - 0.22f));
            var level = value * 0.28f * Land.Ease(Length, Length - 0.5f, time);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(MathHelper.Clamp(level, -1, 1) * short.MaxValue));
        }

        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    private static float GetTone(float pitch, float time)
    {
        // starts softly, because a hard start is a click
        return time <= 0 ? 0 : Land.Ease(0, 0.05f, time) * s_parts.Sum(part => part.Share * MathF.Exp(-part.Fall * time) * MathF.Sin(MathHelper.TwoPi * pitch * part.Pitch * time));
    }
}
