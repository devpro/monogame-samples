namespace QuietVale;

/// <summary>
/// Holds the music of Saltwick: a slow waltz over the rain, and a stamping dance for the Captain.
/// </summary>
public static partial class Song
{
    private const int HarbourBars = 16;
    private const float HarbourBeatTime = 60 / 92f;
    private const int StormBars = 16;

    // counts in eighths, six in a bar
    private const float StormBeatTime = 60 / 312f;

    private static readonly (float Length, int Note)[] s_harbourMelody =
    [
        (2, 69), (1, 72), (2, 76), (1, 74), (2, 77), (1, 74), (3, 73), (1.5f, 74), (0.5f, 77), (1, 79), (2, 81), (1, 77), (1, 70), (1, 74), (1, 77), (3, 76),
        (2, 81), (1, 79), (2, 76), (1, 72), (2, 74), (1, 77), (3, 74), (1, 79), (1, 77), (1, 74), (1.5f, 76), (0.5f, 74), (1, 72), (2, 77), (1, 72), (3, 77)
    ];

    private static readonly int[][] s_harbourChords =
    [
        [41, 57, 60, 65], [36, 55, 60, 64], [38, 57, 62, 65], [45, 57, 61, 64], [46, 58, 62, 65], [41, 57, 60, 65], [43, 58, 62, 67], [36, 55, 60, 64],
        [41, 57, 60, 65], [36, 55, 60, 64], [38, 57, 62, 65], [46, 58, 62, 65], [43, 58, 62, 67], [36, 55, 60, 64], [41, 57, 60, 65], [41, 57, 60, 65]
    ];

    private static readonly (float Length, int Note)[] s_stormMelody =
    [
        (3, 74), (2, 74), (1, 77), (3, 81), (3, 77), (3, 79), (2, 76), (1, 72), (6, 76), (3, 77), (2, 74), (1, 70), (3, 74), (3, 77), (3, 76), (2, 73), (1, 69), (6, 73),
        (2, 74), (1, 77), (3, 81), (2, 84), (1, 81), (3, 77), (2, 79), (1, 76), (3, 72), (2, 74), (1, 79), (3, 82), (3, 81), (2, 77), (1, 74), (3, 76), (3, 73),
        (6, 74), (6, 74)
    ];

    // holds the lowest note, the third and the fifth of each bar
    private static readonly int[][] s_stormChords =
    [
        [38, 53, 57], [38, 53, 57], [36, 52, 55], [36, 52, 55], [34, 50, 53], [34, 50, 53], [33, 49, 52], [33, 49, 52],
        [38, 53, 57], [41, 57, 60], [36, 52, 55], [31, 46, 50], [34, 50, 53], [33, 49, 52], [38, 53, 57], [38, 53, 57]
    ];

    /// <summary>
    /// Makes the sound of soft rain, which has no single drop that surprises.
    /// </summary>
    private static void PlayRain(float[] sound)
    {
        var random = new Random(9);
        var (low, lower, slow) = (0f, 0f, 0f);
        // starts before the loop, and mixes the two ends, so that the loop is not heard
        const int mix = Rate;
        var rain = new float[sound.Length + mix];
        for (var i = 0; i < rain.Length; i++)
        {
            var noise = (random.NextSingle() * 2) - 1;
            low += (noise - low) * 0.32f;
            lower += (low - lower) * 0.32f;
            slow += (lower - slow) * 0.012f;
            rain[i] = lower - slow;
        }

        for (var i = 0; i < sound.Length; i++)
        {
            var share = MathF.Min(1, i / (float)mix);
            sound[i] = (rain[i] * share) + (i < mix ? rain[sound.Length + i] * (1 - share) : 0);
        }
    }

    private static void PlaySqueeze(float[] sound)
    {
        var reed = CreateTable(1, 0.5f, 0.42f, 0.2f, 0.14f, 0.06f);
        var bass = CreateTable(1, 0.5f, 0.2f, 0.08f);
        for (var i = 0; i < HarbourBars * 3; i++)
        {
            var chord = s_harbourChords[i / 3];
            if (i % 3 == 0)
            {
                Add(sound, bass, chord[0], i * HarbourBeatTime, 1.1f, 0.34f, time => MathF.Min(1, time * 40) * MathF.Exp(-2 * time) * MathF.Min(1, (1.1f - time) * 8));
                continue;
            }

            foreach (var note in chord[1..])
            {
                foreach (var detune in new[] { -0.06f, 0.06f })
                {
                    Add(sound, reed, note + detune, i * HarbourBeatTime, 0.5f, 0.07f, time => Hold(time, 0.07f, 0.5f, 0.2f));
                }
            }
        }
    }

    private static void PlayQuayDrums(float[] sound)
    {
        for (var i = 0; i < HarbourBars * 12; i++)
        {
            Beat(sound, i * HarbourBeatTime / 4, (i % 12) switch { 0 => 0.9f, 3 => 0.35f, 6 => 0.65f, 8 => 0.4f, 9 => 0.5f, _ => 0f });
        }

        var table = CreateTable(1, 0.6f, 0.4f, 0.25f, 0.15f);
        for (var i = 0; i < HarbourBars * 12; i++)
        {
            Add(sound, table, s_harbourChords[i / 12][0], i * HarbourBeatTime / 4, 0.22f, i % 3 == 0 ? 0.24f : 0.11f, time => MathF.Min(1, time * 80) * MathF.Exp(-14 * time));
        }
    }

    private static void PlayStormBass(float[] sound)
    {
        var table = CreateTable(1, 0.7f, 0.5f, 0.32f, 0.2f, 0.1f);
        for (var i = 0; i < StormBars * 6; i++)
        {
            var chord = s_stormChords[i / 6];
            if (i % 3 == 0)
            {
                Add(sound, table, chord[0] + (i % 6 == 3 ? 7 : 0), i * StormBeatTime, 0.5f, 0.34f, time => MathF.Min(1, time * 80) * MathF.Exp(-6 * time));
            }
            else if (i % 3 == 2)
            {
                foreach (var note in chord[1..])
                {
                    Add(sound, table, note, i * StormBeatTime, 0.22f, 0.11f, time => MathF.Min(1, time * 80) * MathF.Exp(-12 * time));
                }
            }
        }
    }

    private static void PlayStormDrums(float[] sound)
    {
        for (var i = 0; i < StormBars * 6; i++)
        {
            // stamps twice at the end of each fourth bar, as a crew does on a deck
            var isStamp = i % 24 is 21 or 22;
            Beat(sound, i * StormBeatTime, (i % 6) switch { 0 => 0.95f, 3 => 0.7f, 5 => 0.35f, _ => isStamp ? 0.6f : 0 });
        }
    }
}
