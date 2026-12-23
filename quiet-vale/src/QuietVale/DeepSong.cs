namespace QuietVale;

/// <summary>
/// Holds the music of the galleries. It is the song of the Vale, heard through the rock: it has the same length, so that both can be mixed,
/// and its melody stops before the end.
/// </summary>
public static partial class Song
{
    private const float MirrorBeatTime = 60 / 152f;

    // leaves out the last two bars, which nobody down there has ever heard
    private const int KnownNotes = 33;

    private static void PlayDrip(float[] sound)
    {
        var table = CreateTable(1, 0.1f, 0.03f, 0.05f);
        int[] order = [3, -1, 1, -1, 2, 3, 2, -1, -1, 1, 3, -1];
        for (var i = 0; i < Beats * 2; i++)
        {
            var step = order[i % order.Length];
            if (step >= 0)
            {
                Add(sound, table, s_chords[i / 6][step] + 24, i * BeatTime / 2, 2.8f, i % 6 == 0 ? 0.26f : 0.18f, time => MathF.Min(1, time * 220) * MathF.Exp(-1.9f * time));
            }
        }
    }

    private static void PlayDrone(float[] sound)
    {
        var table = CreateTable(1, 0.45f, 0.16f, 0.06f);
        const float length = 6 * BeatTime;
        for (var i = 0; i < s_chords.Length; i += 2)
        {
            foreach (var (note, strength) in new[] { (38f, 0.3f), (45.05f, 0.18f), (s_chords[i][1] + 0.04f, 0.13f), (s_chords[i][2] - 0.04f, 0.1f) })
            {
                Add(sound, table, note, i * 3 * BeatTime, length + 1.6f, strength, time => Hold(time, 1.6f, length + 1.6f, 1.6f));
            }
        }
    }

    private static void PlayHum(float[] sound)
    {
        PlayTune(sound, s_melody[..KnownNotes], BeatTime, CreateTable(1, 0.34f, 0.08f, 0.02f), 0.2f, 0.5f, -12);
    }

    private static void PlayDeepDrums(float[] sound)
    {
        for (var i = 0; i < Beats * 4; i++)
        {
            Beat(sound, i * BeatTime / 4, (i % 12) switch { 0 => 0.9f, 3 => 0.4f, 6 => 0.7f, 8 => 0.35f, 10 => 0.45f, _ => 0f });
        }

        var table = CreateTable(1, 0.6f, 0.4f, 0.25f, 0.15f);
        for (var i = 0; i < Beats * 4; i++)
        {
            Add(sound, table, s_chords[i / 12][0] - 12, i * BeatTime / 4, 0.24f, i % 3 == 0 ? 0.24f : 0.11f, time => MathF.Min(1, time * 80) * MathF.Exp(-13 * time));
        }
    }

    private static void PlayMirrorBass(float[] sound)
    {
        var table = CreateTable(1, 0.7f, 0.5f, 0.32f, 0.2f, 0.12f);
        int[] order = [0, 12, 7, 12, 0, 7];
        for (var i = 0; i < Beats * 2; i++)
        {
            Add(sound, table, s_chords[i / 6][0] - 12 + order[i % 6], i * MirrorBeatTime / 2, 0.36f, i % 6 == 0 ? 0.32f : 0.2f,
                time => MathF.Min(1, time * 90) * MathF.Exp(-8 * time));
        }
    }

    /// <summary>
    /// Plays the melody of the Vale. A late start makes it answer itself, as the Listener does.
    /// </summary>
    private static void PlayMirror(float[] sound, float late, float shift)
    {
        // keeps the high voice soft, because its overtones would hiss
        var table = shift < 0 ? CreateTable(1, 0.62f, 0.4f, 0.24f, 0.12f) : CreateTable(1, 0.4f, 0.14f, 0.04f);
        var beat = late;
        foreach (var (beats, note) in s_melody)
        {
            var length = (beats * MirrorBeatTime) + 0.12f;
            Add(sound, table, note + shift, beat * MirrorBeatTime, length, 0.26f, time => Hold(time, 0.03f, length, 0.1f), 0.1f);
            beat += beats;
        }
    }

    private static void PlayMirrorDrums(float[] sound)
    {
        for (var i = 0; i < Beats * 2; i++)
        {
            var isRoll = i % 48 >= 42;
            Beat(sound, i * MirrorBeatTime / 2, (i % 6) switch { 0 => 0.9f, 2 => 0.45f, 3 => 0.7f, 5 => 0.4f, _ => isRoll ? 0.5f : 0 });
        }
    }
}
