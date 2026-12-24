namespace QuietVale;

/// <summary>
/// Holds the music of Longnoon. It is the song of the Vale before anybody was sad: the same notes, in a bright key.
/// Solenne dances to it, three times as fast.
/// </summary>
public static partial class Song
{
    private const float HourBeatTime = 60 / 186f;

    private static (float Length, int Note)[] BrightMelody => [.. s_melody.Select(part => (part.Length, Brighten(part.Note)))];

    private static int[][] BrightChords => [.. s_chords.Select(chord => chord[0] % 12 == 0 ? [45, 55, 61, 64] : chord.Select(Brighten).ToArray())];

    /// <summary>
    /// Raises the three notes that make the key of the Vale sad.
    /// </summary>
    private static int Brighten(int note)
    {
        return note % 12 is 0 or 5 or 10 ? note + 1 : note;
    }

    private static void PlayWaves(float[] sound)
    {
        var random = new Random(17);
        var (low, slow) = (0f, 0f);
        const int mix = Rate;
        var sea = new float[sound.Length + mix];
        for (var i = 0; i < sea.Length; i++)
        {
            low += ((random.NextSingle() * 2) - 1 - low) * 0.12f;
            slow += (low - slow) * 0.008f;
            // comes and goes five times in the loop, as waves on a flat beach do
            var wave = 0.5f - (0.5f * MathF.Cos(MathF.Tau * 5 * i / sound.Length));
            sea[i] = (low - slow) * (0.2f + (0.8f * wave * wave));
        }

        for (var i = 0; i < sound.Length; i++)
        {
            var share = MathF.Min(1, i / (float)mix);
            sound[i] = (sea[i] * share) + (i < mix ? sea[sound.Length + i] * (1 - share) : 0);
        }
    }

    private static void PlayLute(float[] sound)
    {
        var table = CreateTable(1, 0.55f, 0.3f, 0.14f, 0.07f);
        var chords = BrightChords;
        int[] order = [0, 2, 3, 1, 3, 2];
        for (var i = 0; i < Beats * 2; i++)
        {
            var step = order[i % order.Length];
            Add(sound, table, chords[i / 6][step], i * BeatTime / 2, 1.8f, step == 0 ? 0.34f : 0.2f, time => MathF.Min(1, time * 130) * MathF.Exp(-3 * time));
        }
    }

    private static void PlayGlow(float[] sound)
    {
        var table = CreateTable(1, 0.4f, 0.2f, 0.08f);
        var chords = BrightChords;
        const float length = 3 * BeatTime;
        for (var bar = 0; bar < chords.Length; bar++)
        {
            foreach (var note in chords[bar])
            {
                foreach (var detune in new[] { -0.05f, 0.05f })
                {
                    Add(sound, table, note + detune, bar * length, length + 1, 0.09f, time => Hold(time, 0.8f, length + 1, 1));
                }
            }
        }
    }

    private static void PlayNoonDrums(float[] sound)
    {
        for (var i = 0; i < Beats * 4; i++)
        {
            Beat(sound, i * BeatTime / 4, (i % 12) switch { 0 => 0.85f, 4 => 0.45f, 6 => 0.35f, 7 => 0.55f, 10 => 0.45f, _ => 0f });
        }

        var chords = BrightChords;
        var table = CreateTable(1, 0.6f, 0.4f, 0.25f, 0.15f);
        for (var i = 0; i < Beats * 4; i++)
        {
            Add(sound, table, chords[i / 12][0], i * BeatTime / 4, 0.22f, i % 3 == 0 ? 0.22f : 0.1f, time => MathF.Min(1, time * 80) * MathF.Exp(-13 * time));
        }
    }

    private static void PlayHourBass(float[] sound)
    {
        var table = CreateTable(1, 0.6f, 0.4f, 0.22f, 0.12f);
        for (var i = 0; i < Beats; i++)
        {
            var chord = s_chords[i / 3];
            if (i % 3 == 0)
            {
                Add(sound, table, chord[0] - 12, i * HourBeatTime, 0.7f, 0.4f, time => MathF.Min(1, time * 70) * MathF.Exp(-4 * time));
                continue;
            }

            foreach (var note in chord[1..])
            {
                Add(sound, table, note, i * HourBeatTime, 0.3f, 0.12f, time => MathF.Min(1, time * 70) * MathF.Exp(-9 * time));
            }
        }
    }

    private static void PlayHourHarp(float[] sound)
    {
        var table = CreateTable(1, 0.3f, 0.1f);
        int[] order = [1, 2, 3, 2, 3, 1];
        for (var i = 0; i < Beats * 2; i++)
        {
            Add(sound, table, s_chords[i / 6][order[i % 6]] + 12, i * HourBeatTime / 2, 0.8f, 0.24f, time => MathF.Min(1, time * 130) * MathF.Exp(-5 * time));
        }
    }

    private static void PlayHourDrums(float[] sound)
    {
        for (var i = 0; i < Beats * 2; i++)
        {
            // counts to three, as the blows of Solenne do
            Beat(sound, i * HourBeatTime / 2, (i % 12) switch { 0 => 0.95f, 2 => 0.5f, 4 => 0.5f, 6 => 0.8f, 8 => 0.5f, 10 => 0.65f, 11 => 0.35f, _ => 0f });
        }
    }
}
