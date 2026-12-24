namespace Rogue3D;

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
/// The music and the noises of the places, written and played by the code.
/// </summary>
public static class Score
{
    public const int Rate = 22050;
    public const int Boss = 8;
    public const int King = 9;

    private const int Bars = 16;
    private const int TableSize = 2048;

    // holds one piece for each level, in their order, then the ones of the bosses, with the chords as (lowest note, is it minor), one for two bars, and the steps of the melody in eighths, where -1 is a rest
    private static readonly Piece[] s_pieces =
    [
        // the wood: calm, and a little sad
        new(84, [(45, true), (43, false), (41, false), (43, false), (45, true), (48, false), (38, true), (40, true)],
            [0, -1, -1, 2, 3, -1, 2, -1, 4, -1, -1, -1, -1, -1, 3, 2, 1, -1, -1, 2, 0, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1]),
        // the cellar: few notes
        new(72, [(38, true), (38, true), (46, false), (45, true), (38, true), (43, true), (46, false), (45, true)],
            [0, -1, -1, -1, 2, -1, 1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 3, -1, 2, -1, 1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1]),
        // the crypt: slower, with a step of a half tone that sounds like a threat
        new(64, [(43, true), (43, true), (44, false), (43, true), (36, true), (43, true), (44, false), (38, true)],
            [4, -1, -1, -1, -1, -1, 3, -1, 2, -1, -1, -1, -1, -1, -1, -1, 1, -1, -1, -1, -1, -1, 2, -1, 0, -1, -1, -1, -1, -1, -1, -1]),
        // the graves: a slow walk
        new(70, [(42, true), (42, true), (38, false), (37, true), (42, true), (47, true), (38, false), (37, false)],
            [0, -1, 0, -1, 2, -1, -1, -1, 1, -1, 0, -1, -1, -1, -1, -1, 3, -1, 3, -1, 2, -1, 1, -1, 0, -1, -1, -1, -1, -1, -1, -1]),
        // the snow: high and cold
        new(76, [(40, true), (48, false), (45, true), (47, true), (40, true), (43, false), (45, true), (47, true)],
            [4, -1, -1, -1, 3, -1, 2, -1, 3, -1, -1, -1, -1, -1, -1, -1, 2, -1, -1, -1, 1, -1, 0, -1, -1, -1, -1, -1, -1, -1, -1, -1]),
        // the caves: slow, like water
        new(66, [(41, true), (41, true), (37, false), (37, false), (46, true), (41, true), (37, false), (39, false)],
            [0, -1, 2, -1, 4, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 5, -1, 4, -1, 2, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1]),
        // the embers: heavy
        new(80, [(36, true), (36, true), (37, false), (36, true), (41, true), (36, true), (44, false), (37, false)],
            [0, -1, -1, 0, 1, -1, -1, -1, 0, -1, -1, -1, -1, -1, -1, -1, 3, -1, -1, 2, 1, -1, -1, -1, 0, -1, -1, -1, -1, -1, -1, -1]),
        // the throne: wide and grave, the calm before the king
        new(60, [(38, true), (34, false), (43, true), (45, false), (38, true), (34, false), (39, false), (45, false)],
            [0, -1, -1, -1, 2, -1, 3, -1, 5, -1, -1, -1, -1, -1, -1, -1, 4, -1, -1, -1, 3, -1, 2, -1, 1, -1, -1, -1, -1, -1, -1, -1]),
        // the bosses
        new(126, [(38, true), (38, true), (46, false), (45, true), (38, true), (43, true), (39, false), (45, true)],
            [0, -1, 0, 1, 2, -1, 1, 0, 3, -1, 2, -1, 1, -1, -1, -1, 0, -1, 0, 1, 2, -1, 3, 4, 5, -1, 4, -1, 2, -1, -1, -1]),
        // the Ashen King: takes the chords of his throne, and runs
        new(138, [(38, true), (34, false), (43, true), (45, false), (38, true), (34, false), (39, false), (45, false)],
            [0, -1, 2, 3, 5, -1, 4, 3, 2, -1, 3, -1, 1, -1, 0, -1, 5, -1, 4, 3, 4, -1, 3, 2, 1, -1, 2, 1, 0, -1, -1, -1], true)
    ];

    public static int Count => s_pieces.Length;

    /// <summary>
    /// Gets the piece of a level. An awake boss brings another one, and the king has his own.
    /// </summary>
    public static int GetPiece(int depth, bool isBossFight)
    {
        return !isBossFight ? depth - 1 : Place.Get(depth).Boss == CreatureKind.King ? King : Boss;
    }

    /// <summary>
    /// Plays one voice of a piece, with values from -1 to 1. The end of the last notes goes on over the start, so that the loop is not heard.
    /// </summary>
    public static float[] Play(int number, Voice voice)
    {
        var piece = s_pieces[number];
        var eighth = 30 / piece.Tempo;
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
        return Normalize(sound);
    }

    /// <summary>
    /// Plays a few notes one after the other. Low notes with a long pause sound like a bell.
    /// </summary>
    public static float[] PlayChime(float pause, params int[] notes)
    {
        var sound = new float[(int)((1.8f + (notes.Length * pause)) * Rate)];
        var table = CreateTable(1, 0.4f, 0.2f, 0.08f, 0.05f);
        for (var i = 0; i < notes.Length; i++)
        {
            Add(sound, table, notes[i], i * pause, 1.7f, 0.3f, time => MathF.Min(1, time * 150) * MathF.Exp(-3 * time) * MathF.Min(1, (1.7f - time) * 8));
        }

        return Normalize(sound);
    }

    /// <summary>
    /// Plays the breath of a weapon that rises, which warns of a blow.
    /// </summary>
    public static float[] PlayWarning()
    {
        const float length = 0.32f;
        var random = new Random(4);
        var sound = new float[(int)(length * Rate)];
        var (low, phase) = (0f, 0f);
        for (var i = 0; i < sound.Length; i++)
        {
            var share = i / (float)sound.Length;
            low += ((random.NextSingle() * 2) - 1 - low) * (0.04f + (0.2f * share));
            phase += (170 + (190 * share)) / Rate;
            sound[i] = (low + (0.35f * MathF.Sin(phase * MathF.Tau))) * MathF.Sin(share * MathF.PI);
        }

        return Normalize(sound);
    }

    /// <summary>
    /// Plays the wind, as a loop.
    /// </summary>
    public static float[] PlayWind()
    {
        return PlayNoise(8, 0.035f, 0.65f);
    }

    /// <summary>
    /// Plays the drops that fall in the dark over a low rumble, as a loop.
    /// </summary>
    public static float[] PlayDrops()
    {
        var sound = PlayNoise(11, 0.012f, 0.3f);
        for (var i = 0; i < sound.Length; i++)
        {
            sound[i] *= 0.3f;
        }

        var table = CreateTable(1, 0.1f);
        // spaces the drops without a regular pace, because the ear finds a pace at once
        foreach (var (start, note) in new[] { (0.7f, 88), (3.1f, 84), (3.9f, 91), (6.8f, 86), (9.6f, 83) })
        {
            Add(sound, table, note, start, 0.5f, 0.5f, time => MathF.Min(1, time * 300) * MathF.Exp(-16 * time));
        }

        Echo(sound, 0.31f);
        return Normalize(sound);
    }

    /// <summary>
    /// Plays the fire of a torch, as a loop.
    /// </summary>
    public static float[] PlayFire()
    {
        const int length = 5;
        var random = new Random(9);
        var sound = PlayNoise(length, 0.06f, 0.3f);
        for (var i = 0; i < length * 9; i++)
        {
            var first = random.Next(sound.Length);
            var (strength, last) = (0.2f + (0.5f * random.NextSingle()), 0f);
            for (var j = 0; j < Rate / 50; j++)
            {
                // takes the highest tones away, because a dry crack is hard on the ears
                last += 0.45f * ((random.NextSingle() * 2) - 1 - last);
                sound[(first + j) % sound.Length] += last * strength * MathF.Min(1, j / 20f) * MathF.Exp(-j / 90f);
            }
        }

        return Normalize(sound);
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

    private static float[] PlayNoise(int length, float tone, float swing)
    {
        var random = new Random(8);
        var sound = new float[(length + 1) * Rate];
        var low = 0f;
        for (var i = 0; i < sound.Length; i++)
        {
            var wave = 1 - (swing * (0.5f + (0.5f * MathF.Cos(i / (float)Rate * MathF.Tau / length * 2))));
            low += ((random.NextSingle() * 2) - 1 - low) * tone * wave;
            sound[i] = low * wave;
        }

        // mixes the end into the start, so that the loop has no edge
        for (var i = 0; i < Rate; i++)
        {
            var amount = i / (float)Rate;
            sound[i] = (sound[i] * MathF.Sqrt(amount)) + (sound[(length * Rate) + i] * MathF.Sqrt(1 - amount));
        }

        return Normalize(sound[..(length * Rate)]);
    }

    private static float[] Normalize(float[] sound)
    {
        var peak = MathF.Max(0.001f, sound.Max(MathF.Abs));
        for (var i = 0; i < sound.Length; i++)
        {
            sound[i] *= 0.8f / peak;
        }

        return sound;
    }

    private static int[] GetNotes((int Root, bool IsMinor) chord)
    {
        return [chord.Root, chord.Root + 7, chord.Root + 12, chord.Root + (chord.IsMinor ? 15 : 16), chord.Root + 19];
    }

    private static void PlayPads(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.32f, 0.16f, 0.06f);
        var length = (16 * eighth) + 1;
        for (var i = 0; i < piece.Chords.Length; i++)
        {
            foreach (var note in GetNotes(piece.Chords[i]))
            {
                // plays each note twice, a little apart, which sounds like several strings
                foreach (var detune in new[] { -0.05f, 0.05f })
                {
                    Add(sound, table, note + detune, i * 16 * eighth, length, 0.1f, time => MathF.Min(1, time) * MathF.Min(1, length - time));
                }
            }
        }
    }

    private static void PlayMelody(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.5f, 0.25f, 0.14f, 0.06f);
        for (var i = 0; i < Bars * 8; i++)
        {
            var step = piece.Steps[i % piece.Steps.Length];
            if (step < 0)
            {
                continue;
            }

            var chord = piece.Chords[i / 16];
            int[] scale = chord.IsMinor ? [0, 3, 5, 7, 10, 12] : [0, 2, 4, 7, 9, 12];
            const float length = 2.4f;
            // doubles the melody one octave lower, which makes it larger
            foreach (var octave in piece.IsGrand ? new[] { 24, 12 } : [24])
            {
                Add(sound, table, chord.Root + octave + scale[step], i * eighth, length, 0.3f,
                    time => MathF.Min(1, time * 120) * MathF.Exp(-2.2f * time) * MathF.Min(1, (length - time) * 5));
            }
        }
    }

    private static void PlayBass(float[] sound, Piece piece, float eighth)
    {
        var table = CreateTable(1, 0.6f, 0.4f, 0.22f, 0.12f);
        int[] steps = [0, -1, 0, 0, -1, 0, 1, -1];
        for (var i = 0; i < Bars * 8; i++)
        {
            var step = steps[i % 8];
            if (step >= 0)
            {
                var length = eighth * 1.6f;
                Add(sound, table, GetNotes(piece.Chords[i / 16])[step], i * eighth, length, 0.3f,
                    time => MathF.Min(1, time * 100) * MathF.Exp(-4 * time) * MathF.Min(1, (length - time) * 25));
            }
        }
    }

    private static void PlayDrums(float[] sound, Piece piece, float eighth)
    {
        var random = new Random(6);
        for (var i = 0; i < Bars * 8; i++)
        {
            var beat = i % 8;
            if (beat is 0 or 3 or 6)
            {
                Drum(i * eighth, 0.5f, 0.9f, time => MathF.Sin(MathF.Tau * ((58 * time) + (2.5f * (1 - MathF.Exp(-26 * time))))) * MathF.Exp(-8 * time));
            }

            if (beat == 4 || i % 32 > 28 || (piece.IsGrand && beat is 2 or 7))
            {
                Drum(i * eighth, 0.35f, 0.55f, time => MathF.Sin(MathF.Tau * ((104 * time) + (2 * (1 - MathF.Exp(-30 * time))))) * MathF.Exp(-11 * time));
            }

            var last = 0f;
            Drum(i * eighth, 0.08f, beat % 2 == 0 ? 0.3f : 0.18f, time =>
            {
                last += 0.5f * ((random.NextSingle() * 2) - 1 - last);
                return last * MathF.Exp(-50 * time);
            });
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

    private static void Add(float[] sound, float[] table, float note, float start, float length, float volume, Func<float, float> envelope)
    {
        var step = 440 * MathF.Pow(2, (note - 69) / 12) * TableSize / Rate;
        var first = (int)(start * Rate);
        var place = 0f;
        for (var i = 0; i < length * Rate; i++)
        {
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
            sound[(i + shift) % sound.Length] += dry[i] * 0.25f;
            sound[(i + (shift * 2)) % sound.Length] += dry[i] * 0.1f;
        }
    }

    private sealed record Piece(float Tempo, (int Root, bool IsMinor)[] Chords, int[] Steps, bool IsGrand = false);
}
