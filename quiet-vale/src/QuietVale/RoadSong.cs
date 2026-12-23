namespace QuietVale;

/// <summary>
/// Holds the music of the White Road: a slow piece for the snow, and a fast one for the Warden.
/// </summary>
public static partial class Song
{
    private const int RoadBars = 12;
    private const float RoadBeatTime = 60 / 72f;
    private const int WardenBars = 24;

    // counts in eighths, six in a bar
    private const float WardenBeatTime = 60 / 330f;

    private static readonly (float Length, int Note)[] s_roadMelody =
    [
        (2, 69), (1, 72), (1, 76), (3, 77), (1, 76), (2, 76), (1, 74), (1, 72), (4, 74),
        (2, 69), (1, 72), (1, 76), (2, 81), (2, 77), (1.5f, 77), (0.5f, 76), (2, 74), (4, 76),
        (2, 77), (1, 81), (1, 79), (3, 79), (1, 76), (2, 74), (1, 71), (1, 74), (4, 69)
    ];

    private static readonly int[][] s_roadChords =
    [
        [45, 57, 60, 64], [41, 57, 60, 65], [48, 55, 60, 64], [43, 55, 59, 62], [45, 57, 60, 64], [41, 57, 60, 65], [38, 57, 62, 65], [40, 56, 59, 64],
        [41, 57, 60, 65], [48, 55, 60, 64], [43, 55, 59, 62], [45, 57, 60, 64]
    ];

    private static readonly (float Length, int Note)[] s_wardenMelody =
    [
        (3, 76), (2, 79), (1, 78), (6, 76), (3, 74), (3, 78), (6, 71), (3, 76), (2, 79), (1, 81), (3, 83), (3, 79), (3, 81), (2, 79), (1, 76), (6, 75),
        (3, 79), (3, 83), (3, 81), (3, 78), (3, 76), (2, 72), (1, 76), (6, 71), (3, 72), (3, 76), (3, 74), (3, 78), (3, 75), (2, 78), (1, 81), (6, 78),
        (3, 76), (2, 79), (1, 78), (3, 76), (3, 72), (3, 74), (2, 78), (1, 81), (6, 78), (3, 81), (3, 76), (3, 75), (3, 78), (6, 76), (6, 76)
    ];

    // holds the lowest note, the third and the fifth of each bar
    private static readonly int[][] s_wardenChords =
    [
        [40, 55, 59], [36, 52, 55], [38, 54, 57], [35, 50, 54], [40, 55, 59], [36, 52, 55], [33, 48, 52], [35, 51, 54],
        [43, 59, 62], [38, 54, 57], [33, 48, 52], [40, 55, 59], [36, 52, 55], [38, 54, 57], [35, 51, 54], [35, 51, 54],
        [40, 55, 59], [36, 52, 55], [38, 54, 57], [35, 50, 54], [33, 48, 52], [35, 51, 54], [40, 55, 59], [40, 55, 59]
    ];

    private static void PlayBells(float[] sound)
    {
        var table = CreateTable(1, 0.08f, 0.02f, 0.16f);
        int[] order = [0, 2, 3, 1, 3, 2, 1, 2];
        for (var i = 0; i < RoadBars * order.Length; i++)
        {
            var note = s_roadChords[i / order.Length][order[i % order.Length]] + (i % order.Length == 0 ? 24 : 12);
            Add(sound, table, note, i * RoadBeatTime / 2, 2.6f, i % order.Length == 0 ? 0.3f : 0.2f, time => MathF.Min(1, time * 160) * MathF.Exp(-2.1f * time));
        }
    }

    private static void PlayPads(float[] sound)
    {
        var table = CreateTable(1, 0.4f, 0.2f, 0.1f, 0.05f);
        const float bar = 4 * RoadBeatTime;
        for (var i = 0; i < RoadBars; i++)
        {
            foreach (var note in s_roadChords[i])
            {
                foreach (var detune in new[] { -0.05f, 0.05f })
                {
                    Add(sound, table, note + detune, i * bar, bar + 1.2f, 0.09f, time => Hold(time, 1, bar + 1.2f, 1.2f));
                }
            }
        }
    }

    private static void PlaySnowDrums(float[] sound)
    {
        for (var i = 0; i < RoadBars * 16; i++)
        {
            // walks at twice the pace of the melody, so that a fight does not sleep
            Beat(sound, i * RoadBeatTime / 4, (i % 8) switch { 0 => 0.9f, 3 => 0.45f, 4 => 0.65f, 6 => 0.4f, _ => 0f });
        }

        var table = CreateTable(1, 0.6f, 0.4f, 0.25f, 0.15f);
        for (var i = 0; i < RoadBars * 16; i++)
        {
            Add(sound, table, s_roadChords[i / 16][0], i * RoadBeatTime / 4, 0.24f, i % 4 == 0 ? 0.22f : 0.12f, time => MathF.Min(1, time * 80) * MathF.Exp(-13 * time));
        }
    }

    private static void PlayToll(float[] sound)
    {
        // rings with harmonics that do not agree, as a heavy bell does
        var low = CreateTable(1, 0.5f, 0.35f, 0.1f, 0.2f);
        for (var bar = 0; bar < WardenBars; bar += 2)
        {
            var start = bar * 6 * WardenBeatTime;
            Add(sound, low, s_wardenChords[bar][0] + 12, start, 3.2f, 0.34f, time => MathF.Min(1, time * 120) * MathF.Exp(-1.4f * time));
            Add(sound, low, s_wardenChords[bar][2] + 12.3f, start, 2.2f, 0.12f, time => MathF.Min(1, time * 120) * MathF.Exp(-2.4f * time));
        }
    }

    private static void PlayGallop(float[] sound)
    {
        var table = CreateTable(1, 0.7f, 0.5f, 0.35f, 0.22f, 0.14f);
        for (var i = 0; i < WardenBars * 6; i++)
        {
            var chord = s_wardenChords[i / 6];
            var strength = (i % 6) switch { 0 => 0.32f, 3 => 0.26f, 1 or 4 => 0, _ => 0.17f };
            if (strength == 0)
            {
                continue;
            }

            Add(sound, table, chord[0] + (i % 6 == 5 ? 12 : 0), i * WardenBeatTime, 0.34f, strength, time => MathF.Min(1, time * 90) * MathF.Exp(-9 * time));
            Add(sound, table, chord[1 + (i % 2)], i * WardenBeatTime, 0.26f, strength * 0.4f, time => MathF.Min(1, time * 90) * MathF.Exp(-11 * time));
        }
    }

    private static void PlayIceDrums(float[] sound)
    {
        for (var i = 0; i < WardenBars * 6; i++)
        {
            var isRoll = i % 48 >= 42;
            Beat(sound, i * WardenBeatTime, (i % 6) switch { 0 => 0.9f, 3 => 0.6f, 5 => 0.35f, _ => isRoll ? 0.45f : 0 });
        }
    }

    /// <summary>
    /// Plays a melody with the sound of a table. A part an octave lower makes it larger.
    /// </summary>
    private static void PlayTune(float[] sound, (float Length, int Note)[] melody, float beatTime, float[] table, float attack, float release, float shift)
    {
        var beat = 0f;
        foreach (var (beats, note) in melody)
        {
            var length = (beats * beatTime) + release;
            Add(sound, table, note + shift, beat * beatTime, length, 0.26f, time => Hold(time, attack, length, release), 0.1f);
            Add(sound, table, note + shift - 12.04f, beat * beatTime, length, 0.14f, time => Hold(time, attack, length, release), 0.08f);
            beat += beats;
        }
    }
}
