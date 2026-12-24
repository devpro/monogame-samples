namespace StardustSalvage;

/// <summary>
/// The voices of a piece. They have the same length and loop together, so that a fight only adds the last two.
/// </summary>
public enum Voice
{
    Pads,
    Melody,
    Bass,
    Drums
}

/// <summary>
/// The music, written and played by the code: one piece for each world, and one for the bosses.
/// </summary>
public static class Score
{
    public const int Rate = 22050;
    public const int Boss = 4;

    private const int Bars = 16;
    private const int TableSize = 2048;

    // holds the chords as (lowest note, is it minor), one for two bars, and the steps of the melody in eighths, where -1 is a rest
    private static readonly Piece[] s_pieces =
    [
        new(96, [(45, true), (41, false), (48, false), (43, false), (45, true), (41, false), (38, true), (43, false)],
            [0, -1, 4, 2, -1, 1, -1, 2, 4, -1, -1, 5, 4, -1, 2, -1, 1, -1, 2, 4, -1, 2, -1, -1, 0, -1, 1, 2, -1, -1, -1, -1], 0.5f),
        new(108, [(38, true), (38, true), (39, false), (38, true), (43, true), (43, true), (39, false), (38, true)],
            [0, 1, 2, -1, 1, 0, -1, -1, 2, 3, 4, -1, 3, 2, 1, -1, 4, -1, 5, 4, 3, -1, 2, -1, 1, 2, 1, 0, -1, -1, -1, -1], 0.62f),
        new(118, [(41, false), (48, false), (50, true), (46, false), (41, false), (48, false), (46, false), (48, false)],
            [4, -1, -1, 5, -1, 4, 2, -1, 1, -1, 2, -1, 4, -1, -1, -1, 5, -1, -1, 6, -1, 5, 4, -1, 2, -1, 4, -1, 1, -1, -1, -1], 0.5f),
        new(112, [(40, true), (40, true), (36, false), (38, false), (40, true), (40, true), (45, true), (35, false)],
            [0, -1, 0, 2, -1, 0, -1, 3, 2, -1, 0, -1, 1, -1, -1, -1, 0, -1, 0, 4, -1, 3, -1, 2, 1, -1, 2, -1, 0, -1, -1, -1], 0.7f),
        new(144, [(38, true), (38, true), (34, false), (36, false), (38, true), (43, true), (34, false), (33, false)],
            [0, 0, 2, 0, 4, 0, 2, 3, 0, 0, 2, 0, 5, 4, 2, 1, 0, 0, 2, 0, 4, 5, 6, 4, 5, 4, 2, 1, 2, -1, 1, -1], 0.8f),
        // follows with the worlds of the sun, the rain, the snow, the storm and the night
        new(124, [(48, false), (53, false), (48, false), (43, false), (45, true), (53, false), (43, false), (48, false)],
            [2, -1, 4, -1, 5, 4, -1, 2, 3, -1, 2, 1, -1, -1, 0, -1, 2, -1, 4, -1, 5, -1, 6, 5, 4, -1, 3, 2, -1, -1, -1, -1], 0.55f),
        new(88, [(43, true), (39, false), (46, false), (41, false), (43, true), (36, true), (39, false), (38, false)],
            [4, -1, -1, 2, -1, -1, 3, -1, 2, -1, 1, -1, -1, -1, -1, -1, 4, -1, -1, 5, -1, -1, 4, 2, 1, -1, -1, -1, 0, -1, -1, -1], 0.5f),
        new(100, [(50, false), (45, false), (47, true), (42, true), (43, false), (50, false), (43, false), (45, false)],
            [4, -1, 5, -1, 4, -1, 2, -1, -1, -1, 1, 2, 4, -1, -1, -1, 5, -1, 6, -1, 5, -1, 4, -1, -1, -1, 2, 1, 2, -1, -1, -1], 0.5f),
        new(126, [(40, true), (43, false), (38, false), (45, true), (40, true), (36, false), (38, false), (47, true)],
            [0, -1, 2, 3, -1, 4, -1, 2, 3, -1, -1, 1, 2, -1, -1, -1, 4, -1, 5, 6, -1, 5, -1, 4, 3, -1, 2, -1, 0, -1, -1, -1], 0.7f),
        new(84, [(42, true), (38, false), (45, false), (40, false), (42, true), (38, false), (47, true), (37, true)],
            [2, -1, -1, -1, 4, -1, 3, -1, -1, -1, 1, -1, 0, -1, -1, -1, 2, -1, -1, -1, 5, -1, 4, -1, -1, -1, 2, -1, 1, -1, -1, -1], 0.4f),
        // follows with the moon, the fair and the volcano
        new(92, [(41, false), (45, true), (46, false), (48, false), (41, false), (38, true), (46, false), (48, false)],
            [4, -1, -1, 6, -1, -1, 5, -1, -1, 4, -1, -1, 2, -1, -1, -1, 1, -1, -1, 2, -1, -1, 4, -1, -1, 5, -1, -1, 4, -1, -1, -1], 0.45f),
        new(132, [(43, false), (43, false), (50, false), (50, false), (48, false), (43, false), (50, false), (43, false)],
            [0, 2, 4, -1, 2, 4, 5, -1, 4, 2, 1, -1, 2, -1, -1, -1, 0, 2, 4, -1, 6, 5, 4, -1, 2, 1, 0, 1, 0, -1, -1, -1], 0.55f),
        new(114, [(36, true), (36, true), (44, false), (43, false), (41, true), (36, true), (44, false), (43, false)],
            [0, -1, -1, 0, 2, -1, 1, -1, 0, -1, -1, -1, 3, -1, 2, -1, 4, -1, -1, 4, 5, -1, 3, -1, 2, -1, 1, -1, 0, -1, -1, -1], 0.7f)
    ];

    public static int Count => s_pieces.Length;

    /// <summary>
    /// Gets the piece of a world. The piece of the bosses stands between the first worlds and the others.
    /// </summary>
    public static int GetPiece(int chapter)
    {
        return chapter < Boss ? chapter : chapter + 1;
    }

    /// <summary>
    /// Plays one voice of a piece, with values from -1 to 1. The end of the last notes goes on over the start, so that the loop is not heard.
    /// </summary>
    public static float[] Play(int index, Voice voice)
    {
        var piece = s_pieces[index];
        var eighth = 30f / piece.Tempo;
        var sound = new float[(int)(Bars * 8 * eighth * Rate)];
        switch (voice)
        {
            case Voice.Pads:
                PlayPads(sound, piece, eighth);
                break;
            case Voice.Melody:
                PlayMelody(sound, piece, eighth);
                break;
            case Voice.Bass:
                PlayBass(sound, piece, eighth);
                break;
            default:
                PlayDrums(sound, piece, eighth);
                break;
        }

        Echo(sound, eighth * 3);
        var peak = MathF.Max(0.001f, sound.Max(MathF.Abs));
        for (var i = 0; i < sound.Length; i++)
        {
            sound[i] *= 0.8f / peak;
        }

        return sound;
    }

    /// <summary>
    /// Plays a few notes one after the other, for a reward.
    /// </summary>
    public static float[] PlayChime(float pause, params int[] notes)
    {
        var sound = new float[(int)((1.3f + (notes.Length * pause)) * Rate)];
        var table = CreateTable(1, 0.3f, 0.14f, 0.05f);
        for (var i = 0; i < notes.Length; i++)
        {
            Add(sound, table, notes[i], i * pause, 1.2f, 0.3f, time => MathF.Min(1, time * 200) * MathF.Exp(-4 * time), false);
        }

        return sound;
    }

    /// <summary>
    /// Plays a soft and low blast.
    /// </summary>
    public static float[] PlayBoom(float length, float pitch)
    {
        var random = new Random(3);
        var sound = new float[(int)(length * Rate)];
        var (low, phase) = (0f, 0f);
        for (var i = 0; i < sound.Length; i++)
        {
            var time = i / (float)Rate;
            var fall = MathF.Exp(-4.5f * time / length);
            low += ((random.NextSingle() * 2) - 1 - low) * (0.03f + (0.16f * fall * fall));
            phase += pitch * (0.5f + fall) / Rate;
            sound[i] = Math.Clamp(((low * 1.7f) + (0.5f * MathF.Sin(phase * MathF.Tau))) * fall * MathF.Min(1, time * 300) * MathF.Min(1, (length - time) * 12), -1, 1);
        }

        return sound;
    }

    /// <summary>
    /// Plays the hum of the beam, as a loop.
    /// </summary>
    public static float[] PlayHum()
    {
        var sound = new float[Rate];
        for (var i = 0; i < sound.Length; i++)
        {
            var time = i / (float)Rate * MathF.Tau;
            sound[i] = ((0.4f * MathF.Sin(time * 220)) + (0.25f * MathF.Sin(time * 331)) + (0.15f * MathF.Sin(time * 442))) * (0.8f + (0.2f * MathF.Sin(time * 7)));
        }

        return sound;
    }

    /// <summary>
    /// Plays the soft noise of the rain or of the wind, as a loop. A lower tone sounds like wind.
    /// </summary>
    public static float[] PlayNoise(float tone, float swing)
    {
        const int length = 6;
        var random = new Random(8);
        var sound = new float[(length + 1) * Rate];
        var low = 0f;
        for (var i = 0; i < sound.Length; i++)
        {
            var wave = 1 - (swing * (0.5f + (0.5f * MathF.Cos(i / (float)Rate * MathF.Tau / length * 2))));
            low += ((random.NextSingle() * 2) - 1 - low) * tone * wave;
            sound[i] = low * wave * 0.5f / MathF.Sqrt(tone);
        }

        // mixes the end into the start, so that the loop has no edge
        for (var i = 0; i < Rate; i++)
        {
            var amount = i / (float)Rate;
            sound[i] = (sound[i] * amount) + (sound[(length * Rate) + i] * (1 - amount));
        }

        return sound[..(length * Rate)];
    }

    public static byte[] ToBytes(float[] sound)
    {
        var bytes = new byte[sound.Length * 2];
        for (var i = 0; i < sound.Length; i++)
        {
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(Math.Clamp(sound[i], -1, 1) * short.MaxValue));
        }

        return bytes;
    }

    private static int[] GetNotes((int Root, bool IsMinor) chord)
    {
        return [chord.Root, chord.Root + 7, chord.Root + 12, chord.Root + (chord.IsMinor ? 15 : 16), chord.Root + 19];
    }

    private static void PlayPads(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.36f, 0.2f, 0.1f, 0.06f);
        var length = 16 * eighth;
        for (var i = 0; i < piece.Chords.Length; i++)
        {
            foreach (var note in GetNotes(piece.Chords[i]).Skip(1))
            {
                foreach (var detune in new[] { -0.06f, 0.05f })
                {
                    Add(sound, table, note + detune, i * length, length + 0.8f, 0.1f, time => MathF.Min(1, time * 1.6f) * MathF.Min(1, (length + 0.8f - time) * 1.3f));
                }
            }
        }

        // plays light bells over the chords
        var bell = CreateTable(1, 0.05f, 0.18f, 0.02f, 0.06f);
        int[] order = [2, 4, 3, 1, 4, 2, 3, 4];
        for (var i = 0; i < Bars * 8; i++)
        {
            var note = GetNotes(piece.Chords[i / 16])[order[i % 8]] + 12;
            Add(sound, bell, note, i * eighth, 1.1f, i % 4 == 0 ? 0.14f : 0.08f, time => MathF.Min(1, time * 150) * MathF.Exp(-4 * time));
        }
    }

    private static void PlayMelody(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.45f, 0.3f, 0.12f, 0.08f);
        for (var i = 0; i < Bars * 8; i++)
        {
            var step = piece.Steps[i % piece.Steps.Length];
            // answers the melody one step lower in the second half
            if (step < 0 || (i >= 64 && i % 32 > 27))
            {
                continue;
            }

            var chord = piece.Chords[i / 16];
            int[] scale = chord.IsMinor ? [0, 3, 5, 7, 10, 12, 15] : [0, 2, 4, 7, 9, 12, 14];
            var length = 1;
            while (length < 4 && piece.Steps[(i + length) % piece.Steps.Length] < 0)
            {
                length++;
            }

            var time = (length * eighth) + 0.12f;
            var root = chord.Root + 24 > 70 ? chord.Root + 12 : chord.Root + 24;
            Add(sound, table, root + scale[step], i * eighth, time, 0.24f, now => MathF.Min(1, now * 40) * MathF.Min(1, (time - now) * 9) * (0.6f + (0.4f * MathF.Exp(-3 * now))));
        }
    }

    private static void PlayBass(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.7f, 0.45f, 0.3f, 0.2f, 0.12f);
        int[] steps = [0, 0, 2, 0, 0, 1, 2, 1];
        for (var i = 0; i < Bars * 8; i++)
        {
            var note = GetNotes(piece.Chords[i / 16])[steps[i % 8]] - (piece.Chords[i / 16].Root > 42 ? 12 : 0);
            Add(sound, table, note, i * eighth, eighth * 0.95f, i % 2 == 0 ? 0.32f : 0.22f, time => MathF.Min(1, time * 120) * MathF.Exp(-7 * time) * MathF.Min(1, (eighth - time) * 30));
        }
    }

    private static void PlayDrums(float[] sound, Piece piece, float eighth)
    {
        var random = new Random(6);
        for (var i = 0; i < Bars * 16; i++)
        {
            var start = i * eighth / 2;
            var beat = i % 16;
            if (beat is 0 or 8 or 10 || (beat == 14 && piece.Drive > 0.6f))
            {
                Drum(start, 0.3f, 0.9f, time => MathF.Sin(MathF.Tau * ((52 * time) + (5 * (1 - MathF.Exp(-28 * time))))) * MathF.Exp(-11 * time));
            }

            if (beat is 4 or 12 || (i % 64 > 60))
            {
                Drum(start, 0.22f, 0.42f, time => (((random.NextSingle() * 2) - 1) * MathF.Exp(-20 * time)) + (0.6f * MathF.Sin(MathF.Tau * 185 * time) * MathF.Exp(-26 * time)));
            }

            if (beat % 2 == 0 || piece.Drive > 0.65f)
            {
                var last = 0f;
                Drum(start, 0.06f, beat % 4 == 2 ? 0.2f : 0.1f, time =>
                {
                    var noise = (random.NextSingle() * 2) - 1;
                    (var high, last) = (noise - last, noise);
                    return high * MathF.Exp(-60 * time);
                });
            }
        }

        void Drum(float start, float length, float volume, Func<float, float> play)
        {
            var first = (int)(start * Rate);
            for (var i = 0; i < length * Rate; i++)
            {
                sound[(first + i) % sound.Length] += play(i / (float)Rate) * volume;
            }
        }
    }

    private static float[] CreateTable(params float[] harmonics)
    {
        var table = new float[TableSize];
        for (var i = 0; i < TableSize; i++)
        {
            for (var j = 0; j < harmonics.Length; j++)
            {
                table[i] += harmonics[j] * MathF.Sin(MathF.Tau * (j + 1) * i / TableSize);
            }
        }

        return table;
    }

    private static void Add(float[] sound, float[] table, float note, float start, float length, float volume, Func<float, float> envelope, bool isLoop = true)
    {
        var step = 440 * MathF.Pow(2, (note - 69) / 12) * TableSize / Rate;
        var first = (int)(start * Rate);
        var place = 0f;
        for (var i = 0; i < length * Rate; i++)
        {
            if (first + i >= sound.Length && !isLoop)
            {
                return;
            }

            sound[(first + i) % sound.Length] += table[(int)place] * volume * envelope(i / (float)Rate);
            place = (place + step) % TableSize;
        }
    }

    private static void Echo(float[] sound, float delay)
    {
        var dry = (float[])sound.Clone();
        var shift = (int)(delay * Rate);
        for (var i = 0; i < sound.Length; i++)
        {
            sound[(i + shift) % sound.Length] += dry[i] * 0.22f;
            sound[(i + (shift * 2)) % sound.Length] += dry[i] * 0.08f;
        }
    }

    private sealed record Piece(float Tempo, (int Root, bool IsMinor)[] Chords, int[] Steps, float Drive);
}
