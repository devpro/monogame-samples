namespace QuietVale;

public enum Voice
{
    Harp,
    Strings,
    Flute,
    Choir,
    Drums,
    Organ,
    March,
    Chant,
    BossDrums,
    Bells,
    Pads,
    Horn,
    Carol,
    SnowDrums,
    Toll,
    Gallop,
    Brass,
    IceDrums,
    Drip,
    Drone,
    Hum,
    DeepDrums,
    MirrorBass,
    MirrorLead,
    MirrorAnswer,
    MirrorDrums,
    Rain,
    Squeeze,
    Fiddle,
    Whistle,
    Hands,
    QuayDrums,
    StormBass,
    StormReed,
    StormPipe,
    StormDrums,
    Waves,
    Lute,
    Glow,
    Reed,
    Sing,
    NoonDrums,
    HourBass,
    HourHarp,
    HourLead,
    HourDrums
}

/// <summary>
/// The voices of a piece have the same length, and loop together.
/// </summary>
public enum Piece
{
    Vale,
    Choirmaster,
    Road,
    Warden,
    Deep,
    Mirror,
    Harbour,
    Storm,
    Noon,
    Hours
}

/// <summary>
/// The music of the tale, written and played by the code. Each stone that is found, and each lamp that burns, adds a voice.
/// </summary>
public static partial class Song
{
    public const int Rate = 22050;

    private const int Beats = 48;
    private const float BeatTime = 60 / 84f;
    private const int BossBars = 16;
    private const float BossBeatTime = 60 / 132f;
    private const int TableSize = 2048;

    // holds the notes as (length in beats, MIDI number), over sixteen bars of three beats
    private static readonly (float Length, int Note)[] s_melody =
    [
        (1, 69), (2, 74), (1.5f, 77), (0.5f, 76), (1, 74), (2, 72), (1, 69), (1, 67), (2, 76),
        (1, 74), (1, 69), (1, 74), (2, 77), (1, 79), (1.5f, 82), (0.5f, 81), (1, 79), (3, 81),
        (1, 77), (2, 81), (1.5f, 79), (0.5f, 77), (1, 74), (1, 72), (2, 77), (2, 76), (1, 72),
        (1, 74), (1, 70), (1, 74), (1.5f, 77), (0.5f, 76), (1, 74), (1, 76), (1, 72), (1, 76), (3, 74)
    ];

    // holds one chord for each bar, from its lowest note
    private static readonly int[][] s_chords =
    [
        [50, 57, 62, 65], [46, 53, 58, 62], [53, 57, 60, 65], [48, 55, 60, 64], [50, 57, 62, 65], [46, 53, 58, 62], [43, 55, 58, 62], [45, 57, 61, 64],
        [50, 57, 62, 65], [46, 53, 58, 62], [53, 57, 60, 65], [48, 55, 60, 64], [43, 55, 58, 62], [46, 53, 58, 62], [48, 55, 60, 64], [50, 57, 62, 65]
    ];

    // holds the piece of the Choirmaster: faster, with four beats in a bar
    private static readonly (float Length, int Note)[] s_bossMelody =
    [
        (1.5f, 74), (0.5f, 77), (1, 76), (1, 74), (2, 69), (2, 74), (1.5f, 77), (0.5f, 76), (1, 74), (1, 70), (3, 73), (1, 76),
        (1.5f, 79), (0.5f, 77), (1, 74), (1, 70), (2, 74), (2, 69), (1, 76), (1, 79), (1, 76), (1, 73), (2, 73), (2, 69),
        (1, 74), (1, 76), (2, 77), (1.5f, 79), (0.5f, 77), (1, 76), (1, 72), (1, 77), (1, 81), (2, 82), (3, 81), (1, 79),
        (1.5f, 82), (0.5f, 81), (1, 79), (1, 74), (2, 77), (2, 74), (1, 76), (1, 73), (1, 76), (1, 79), (4, 74)
    ];

    private static readonly (float Length, int Note)[] s_chant =
    [
        (2, 69), (2, 74), (2, 77), (2, 74), (2, 74), (2, 70), (2, 73), (2, 76), (2, 74), (2, 70), (2, 69), (2, 74), (2, 76), (2, 73), (2, 73), (2, 69),
        (2, 74), (2, 77), (2, 76), (2, 72), (2, 74), (2, 77), (2, 76), (2, 73), (2, 74), (2, 79), (2, 77), (2, 74), (2, 73), (2, 76), (4, 74)
    ];

    private static readonly int[][] s_bossChords =
    [
        [38, 50, 57, 62, 65], [38, 50, 57, 62, 65], [34, 46, 58, 62, 65], [33, 45, 57, 61, 64],
        [31, 43, 58, 62, 67], [38, 50, 57, 62, 65], [33, 45, 57, 61, 64], [33, 45, 57, 61, 64],
        [38, 50, 57, 62, 65], [36, 48, 55, 60, 64], [34, 46, 58, 62, 65], [33, 45, 57, 61, 64],
        [31, 43, 58, 62, 67], [34, 46, 58, 62, 65], [33, 45, 57, 61, 64], [38, 50, 57, 62, 65]
    ];

    /// <summary>
    /// Tells if a voice belongs to the piece of a last fight.
    /// </summary>
    public static bool IsBoss(Voice voice)
    {
        return GetPiece(voice) is Piece.Choirmaster or Piece.Warden or Piece.Mirror or Piece.Storm or Piece.Hours;
    }

    public static Piece GetPiece(Voice voice)
    {
        return voice >= Voice.HourBass ? Piece.Hours : voice >= Voice.Waves ? Piece.Noon
            : voice >= Voice.StormBass ? Piece.Storm : voice >= Voice.Rain ? Piece.Harbour : voice >= Voice.MirrorBass ? Piece.Mirror : voice >= Voice.Drip ? Piece.Deep
            : voice >= Voice.Toll ? Piece.Warden : voice >= Voice.Bells ? Piece.Road : voice >= Voice.Organ ? Piece.Choirmaster : Piece.Vale;
    }

    public static int GetLength(Voice voice)
    {
        var time = GetPiece(voice) switch
        {
            Piece.Hours => Beats * HourBeatTime,
            Piece.Vale or Piece.Deep or Piece.Noon => Beats * BeatTime,
            Piece.Mirror => Beats * MirrorBeatTime,
            Piece.Harbour => HarbourBars * 3 * HarbourBeatTime,
            Piece.Storm => StormBars * 6 * StormBeatTime,
            Piece.Choirmaster => BossBars * 4 * BossBeatTime,
            Piece.Road => RoadBars * 4 * RoadBeatTime,
            _ => WardenBars * 6 * WardenBeatTime
        };
        return (int)(time * Rate);
    }

    /// <summary>
    /// Plays one voice, with values from -1 to 1. The end of the last notes goes on over the start, so that the loop is not heard.
    /// </summary>
    public static float[] Play(Voice voice)
    {
        var sound = new float[GetLength(voice)];
        switch (voice)
        {
            case Voice.Harp:
                PlayHarp(sound);
                break;
            case Voice.Strings:
                PlayStrings(sound);
                break;
            case Voice.Drums:
                PlayDrums(sound);
                break;
            case Voice.Organ:
                PlayOrgan(sound);
                break;
            case Voice.March:
                PlayMarch(sound);
                break;
            case Voice.Chant:
                PlayChant(sound);
                break;
            case Voice.BossDrums:
                PlayBossDrums(sound);
                break;
            case Voice.Bells:
                PlayBells(sound);
                break;
            case Voice.Pads:
                PlayPads(sound);
                break;
            case Voice.Horn:
                PlayTune(sound, s_roadMelody, RoadBeatTime, CreateTable(1, 0.5f, 0.22f, 0.1f, 0.04f), 0.09f, 0.3f, -12);
                break;
            case Voice.Carol:
                PlayTune(sound, s_roadMelody, RoadBeatTime, CreateTable(1, 0.5f, 0.24f, 0.07f, 0.03f), 0.22f, 0.5f, 0);
                break;
            case Voice.SnowDrums:
                PlaySnowDrums(sound);
                break;
            case Voice.Toll:
                PlayToll(sound);
                break;
            case Voice.Gallop:
                PlayGallop(sound);
                break;
            case Voice.Brass:
                PlayTune(sound, s_wardenMelody, WardenBeatTime, CreateTable(1, 0.75f, 0.55f, 0.36f, 0.22f, 0.12f), 0.035f, 0.1f, -12);
                break;
            case Voice.IceDrums:
                PlayIceDrums(sound);
                break;
            case Voice.Drip:
                PlayDrip(sound);
                break;
            case Voice.Drone:
                PlayDrone(sound);
                break;
            case Voice.Hum:
                PlayHum(sound);
                break;
            case Voice.DeepDrums:
                PlayDeepDrums(sound);
                break;
            case Voice.MirrorBass:
                PlayMirrorBass(sound);
                break;
            case Voice.MirrorLead:
                PlayMirror(sound, 0, 0);
                break;
            case Voice.MirrorAnswer:
                PlayMirror(sound, 1, -12);
                break;
            case Voice.MirrorDrums:
                PlayMirrorDrums(sound);
                break;
            case Voice.Rain:
                PlayRain(sound);
                break;
            case Voice.Squeeze:
                PlaySqueeze(sound);
                break;
            case Voice.Fiddle:
                PlayTune(sound, s_harbourMelody, HarbourBeatTime, CreateTable(1, 0.5f, 0.3f, 0.16f, 0.06f), 0.09f, 0.25f, -12);
                break;
            case Voice.Whistle:
                PlayTune(sound, s_harbourMelody, HarbourBeatTime, CreateTable(1, 0.12f, 0.04f), 0.06f, 0.2f, 0);
                break;
            case Voice.Hands:
                PlayTune(sound, s_harbourMelody, HarbourBeatTime, CreateTable(1, 0.6f, 0.34f, 0.1f, 0.05f), 0.24f, 0.5f, -12);
                break;
            case Voice.QuayDrums:
                PlayQuayDrums(sound);
                break;
            case Voice.StormBass:
                PlayStormBass(sound);
                break;
            case Voice.StormReed:
                PlayTune(sound, s_stormMelody, StormBeatTime, CreateTable(1, 0.5f, 0.42f, 0.2f, 0.1f), 0.03f, 0.08f, -12);
                break;
            case Voice.StormPipe:
                PlayTune(sound, s_stormMelody, StormBeatTime, CreateTable(1, 0.14f, 0.05f), 0.03f, 0.08f, 0);
                break;
            case Voice.StormDrums:
                PlayStormDrums(sound);
                break;
            case Voice.Waves:
                PlayWaves(sound);
                break;
            case Voice.Lute:
                PlayLute(sound);
                break;
            case Voice.Glow:
                PlayGlow(sound);
                break;
            case Voice.Reed:
                PlayTune(sound, BrightMelody, BeatTime, CreateTable(1, 0.18f, 0.24f, 0.05f), 0.07f, 0.25f, 0);
                break;
            case Voice.Sing:
                PlayTune(sound, BrightMelody, BeatTime, CreateTable(1, 0.6f, 0.34f, 0.1f, 0.05f), 0.22f, 0.5f, -12);
                break;
            case Voice.NoonDrums:
                PlayNoonDrums(sound);
                break;
            case Voice.HourBass:
                PlayHourBass(sound);
                break;
            case Voice.HourHarp:
                PlayHourHarp(sound);
                break;
            case Voice.HourLead:
                PlayTune(sound, s_melody, HourBeatTime, CreateTable(1, 0.42f, 0.2f, 0.06f), 0.03f, 0.1f, 0);
                break;
            case Voice.HourDrums:
                PlayHourDrums(sound);
                break;
            default:
                PlayMelody(sound, voice);
                break;
        }

        Echo(sound);
        var peak = sound.Max(MathF.Abs);
        for (var i = 0; i < sound.Length; i++)
        {
            sound[i] *= 0.8f / peak;
        }

        return sound;
    }

    /// <summary>
    /// Plays a few notes of a harp one after the other, for what is found on the way.
    /// </summary>
    public static float[] PlayChime(params int[] notes)
    {
        var sound = new float[(int)((1.6f + (notes.Length * 0.11f)) * Rate)];
        var table = CreateTable(1, 0.35f, 0.12f, 0.05f);
        for (var i = 0; i < notes.Length; i++)
        {
            Add(sound, table, notes[i], i * 0.11f, 1.5f, 0.3f, time => MathF.Min(1, time * 200) * MathF.Exp(-3.2f * time));
        }

        FadeOut(sound);
        return sound;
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

    private static void PlayHarp(float[] sound)
    {
        var table = CreateTable(1, 0.42f, 0.2f, 0.1f, 0.05f);
        int[] order = [0, 1, 2, 3, 2, 1];
        for (var bar = 0; bar < s_chords.Length; bar++)
        {
            for (var i = 0; i < order.Length; i++)
            {
                var strength = i == 0 ? 0.34f : 0.22f;
                Add(sound, table, s_chords[bar][order[i]] + 12, ((bar * 3) + (i * 0.5f)) * BeatTime, 2.4f, strength,
                    time => MathF.Min(1, time * 150) * MathF.Exp(-2 * time));
            }
        }
    }

    private static void PlayStrings(float[] sound)
    {
        var table = CreateTable(1, 0.5f, 0.33f, 0.2f, 0.12f, 0.06f);
        const float length = 3 * BeatTime;
        for (var bar = 0; bar < s_chords.Length; bar++)
        {
            foreach (var note in s_chords[bar])
            {
                // plays each note twice, a little out of tune, which makes it wide and soft
                foreach (var detune in new[] { -0.05f, 0.06f })
                {
                    Add(sound, table, note + detune, bar * length, length + 0.9f, 0.09f,
                        time => MathF.Min(1, time / 0.7f) * MathF.Min(1, (length + 0.9f - time) / 0.9f));
                }
            }
        }
    }

    private static void PlayMelody(float[] sound, Voice voice)
    {
        var isChoir = voice == Voice.Choir;
        // makes the choir round like an "oh", with strong low harmonics and few high ones
        var table = isChoir ? CreateTable(1, 0.7f, 0.42f, 0.1f, 0.06f, 0.05f, 0.03f) : CreateTable(1, 0.16f, 0.09f, 0.02f);
        var beat = 0f;
        foreach (var (beats, note) in s_melody)
        {
            var length = beats * BeatTime;
            var release = isChoir ? 0.5f : 0.22f;
            var attack = isChoir ? 0.22f : 0.07f;
            foreach (var (shift, strength) in isChoir ? new[] { (-12f, 0.16f), (-12.07f, 0.12f), (0.05f, 0.1f), (-0.06f, 0.08f) } : [(0f, 0.3f)])
            {
                Add(sound, table, note + shift, beat * BeatTime, length + release, strength,
                    time => MathF.Min(1, time / attack) * MathF.Min(1, (length + release - time) / release), isChoir ? 0.12f : 0.18f);
            }

            if (isChoir)
            {
                // adds the lower voices from the chord of the bar
                var chord = s_chords[(int)(beat / 3) % s_chords.Length];
                Add(sound, table, chord[1], beat * BeatTime, length + release, 0.1f,
                    time => MathF.Min(1, time / attack) * MathF.Min(1, (length + release - time) / release), 0.1f);
            }

            beat += beats;
        }
    }

    private static void PlayDrums(float[] sound)
    {
        for (var beat = 0; beat < Beats * 2; beat++)
        {
            Beat(sound, beat * BeatTime / 2, (beat % 6) switch { 0 => 0.9f, 3 => 0.6f, 5 => 0.4f, _ => 0f });
        }

        var table = CreateTable(1, 0.6f, 0.4f, 0.25f, 0.15f);
        for (var i = 0; i < Beats * 2; i++)
        {
            Add(sound, table, s_chords[i / 6][0] - 12, i * BeatTime / 2, 0.3f, i % 3 == 0 ? 0.22f : 0.13f, time => MathF.Min(1, time * 80) * MathF.Exp(-11 * time));
        }
    }

    private static void PlayOrgan(float[] sound)
    {
        // stacks the octaves and the fifths, as the pipes of an organ do
        var pipes = CreateTable(1, 0.7f, 0.45f, 0.4f, 0, 0.25f, 0, 0.2f);
        const float bar = 4 * BossBeatTime;
        for (var i = 0; i < s_bossChords.Length; i++)
        {
            foreach (var note in s_bossChords[i])
            {
                Add(sound, pipes, note, i * bar, bar + 0.12f, 0.07f, time => Hold(time, 0.05f, bar + 0.12f, 0.12f));
            }
        }

        var beat = 0f;
        foreach (var (beats, note) in s_bossMelody)
        {
            var length = (beats * BossBeatTime) + 0.06f;
            Add(sound, pipes, note, beat * BossBeatTime, length, 0.16f, time => Hold(time, 0.02f, length, 0.07f));
            beat += beats;
        }
    }

    private static void PlayMarch(float[] sound)
    {
        var table = CreateTable(1, 0.7f, 0.5f, 0.35f, 0.25f, 0.18f, 0.12f);
        int[] order = [0, 0, 12, 0, 7, 0, 12, 7];
        for (var i = 0; i < BossBars * order.Length; i++)
        {
            var note = s_bossChords[i / order.Length][1] + order[i % order.Length];
            Add(sound, table, note, i * BossBeatTime / 2, 0.4f, i % 4 == 0 ? 0.3f : 0.2f, time => MathF.Min(1, time * 90) * MathF.Exp(-9 * time));
        }
    }

    private static void PlayChant(float[] sound)
    {
        var table = CreateTable(1, 0.7f, 0.42f, 0.1f, 0.06f, 0.05f, 0.03f);
        var beat = 0f;
        foreach (var (beats, note) in s_chant)
        {
            var length = (beats * BossBeatTime) + 0.35f;
            foreach (var (shift, strength) in new[] { (0.05f, 0.14f), (-0.06f, 0.12f), (-12f, 0.16f) })
            {
                Add(sound, table, note + shift, beat * BossBeatTime, length, strength, time => Hold(time, 0.14f, length, 0.35f), 0.12f);
            }

            beat += beats;
        }
    }

    private static void PlayBossDrums(float[] sound)
    {
        for (var i = 0; i < BossBars * 8; i++)
        {
            // rolls at the end of each fourth bar
            var isRoll = i % 32 >= 28;
            Beat(sound, i * BossBeatTime / 2, (i % 8) switch { 0 => 0.9f, 3 => 0.55f, 4 => 0.75f, 6 => 0.4f, _ => isRoll ? 0.5f : 0 });
        }
    }

    private static float Hold(float time, float attack, float length, float release)
    {
        return MathF.Min(1, time / attack) * MathF.Min(1, (length - time) / release);
    }

    private static void Beat(float[] sound, float at, float strength)
    {
        var start = (int)(at * Rate);
        var phase = 0f;
        for (var i = 0; i < Rate / 2 && strength > 0; i++)
        {
            var time = i / (float)Rate;
            phase += (52 + (60 * MathF.Exp(-22 * time))) / Rate;
            sound[(start + i) % sound.Length] += strength * MathF.Sin(phase * MathF.Tau) * MathF.Exp(-9 * time) * MathF.Min(1, time * 400);
        }
    }

    /// <summary>
    /// Makes one turn of a wave from the strength of its harmonics.
    /// </summary>
    private static float[] CreateTable(params float[] harmonics)
    {
        var table = new float[TableSize];
        for (var i = 0; i < TableSize; i++)
        {
            for (var harmonic = 0; harmonic < harmonics.Length; harmonic++)
            {
                table[i] += harmonics[harmonic] * MathF.Sin(MathF.Tau * (harmonic + 1) * i / TableSize);
            }
        }

        return table;
    }

    private static void Add(float[] sound, float[] table, float note, float start, float length, float strength, Func<float, float> shape, float vibrato = 0)
    {
        var frequency = 440 * MathF.Pow(2, (note - 69) / 12);
        var first = (int)(start * Rate);
        // uses a double, because a phase that grows for long loses its tune
        var phase = 0.0;
        for (var i = 0; i < length * Rate; i++)
        {
            var time = i / (float)Rate;
            // lets the vibrato come after the start of the note, as a player does
            var sway = vibrato == 0 ? 0 : vibrato * MathF.Min(1, time * 1.6f) * MathF.Sin(MathF.Tau * 4.8f * time);
            phase += frequency * (1 + (sway * 0.0578f)) / Rate;
            sound[(first + i) % sound.Length] += table[(int)(phase * TableSize) % TableSize] * strength * shape(time);
        }
    }

    /// <summary>
    /// Adds a soft echo, as in a valley. It goes around the end, like the notes.
    /// </summary>
    private static void Echo(float[] sound)
    {
        var dry = (float[])sound.Clone();
        foreach (var (delay, strength) in new[] { (0.13f, 0.22f), (0.31f, 0.16f), (0.53f, 0.1f) })
        {
            var shift = (int)(delay * Rate);
            for (var i = 0; i < sound.Length; i++)
            {
                sound[(i + shift) % sound.Length] += dry[i] * strength;
            }
        }
    }

    private static void FadeOut(float[] sound)
    {
        const int length = Rate / 5;
        for (var i = 0; i < length; i++)
        {
            sound[^(i + 1)] *= i / (float)length;
        }
    }
}
