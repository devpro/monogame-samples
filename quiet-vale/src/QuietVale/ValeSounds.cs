using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace QuietVale;

/// <summary>
/// Plays the music of the lands and the sounds of the fights. Stays silent on a machine without an audio device.
/// </summary>
public sealed class ValeSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly Dictionary<Voice, SoundEffectInstance> _voices = [];
    private readonly SoundEffectInstance? _steps;
    private bool _isBossFight;
    private bool _isTune;

    public ValeSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }

            Add("chime", Song.PlayChime(74, 77, 81, 86));
            Add("echo", Song.PlayChime(81, 77, 74));
            Add("rest", Song.PlayChime(62, 69, 74, 77, 81));
            Add("low", Song.PlayChime(50, 46));
            for (var note = 0; note < Tunes.Pitches.Length; note++)
            {
                Add($"note{note}", Song.PlayChime(Tunes.Pitches[note]));
            }

            // plays all the voices at once, because one after the other makes the player wait
            foreach (var (voice, sound) in Enum.GetValues<Voice>().AsParallel().Select(voice => (voice, Song.Play(voice))).ToList())
            {
                Add(voice.ToString(), sound);
                var instance = _sounds[voice.ToString()].CreateInstance();
                instance.IsLooped = true;
                instance.Volume = 0;
                _voices[voice] = instance;
            }

            _steps = _sounds["walking"].CreateInstance();
            _steps.IsLooped = true;
            _steps.Volume = 0;
            _steps.Play();
            // starts all the voices together, because they play the same bars
            foreach (var voice in _voices.Values)
            {
                voice.Play();
            }
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Gets the strength of each voice of the music: every stone that is found, or lamp that burns, adds one.
    /// </summary>
    public static float GetVolume(Voice voice, Tale tale, bool isMenu)
    {
        return (tale.Land.Kind, Song.GetPiece(voice)) switch
        {
            (LandKind.Vale, Piece.Vale or Piece.Choirmaster) => GetValeVolume(voice, tale, isMenu),
            (LandKind.Road, Piece.Road or Piece.Warden) => GetRoadVolume(voice, tale, isMenu),
            (LandKind.Deep, Piece.Deep or Piece.Mirror or Piece.Vale) => GetDeepVolume(voice, tale, isMenu),
            (LandKind.Island, Piece.Noon or Piece.Hours) => GetNoonVolume(voice, tale, isMenu),
            (LandKind.Feast, Piece.Vale) => GetFeastVolume(voice, tale, isMenu),
            (LandKind.Harbour, Piece.Harbour or Piece.Storm) => GetHarbourVolume(voice, tale, isMenu),
            _ => 0
        };
    }

    private static float GetNoonVolume(Voice voice, Tale tale, bool isMenu)
    {
        if (isMenu)
        {
            return voice switch { Voice.Waves => 0.1f, Voice.Lute => 0.24f, _ => 0 };
        }

        var isTalk = tale.Talk is not null;
        if (tale.Boss is { IsAngry: true })
        {
            return voice switch
            {
                Voice.HourBass => isTalk ? 0.08f : 0.28f,
                Voice.HourHarp => isTalk ? 0 : 0.2f,
                Voice.HourLead => isTalk || !tale.Has("Truth") ? 0 : 0.22f,
                Voice.HourDrums => isTalk ? 0 : 0.34f,
                _ => 0
            };
        }

        if (Song.IsBoss(voice))
        {
            return 0;
        }

        var isFight = tale.IsFighting && !isTalk;
        var isEvening = tale.Chapter == Chapter.TheEvening;
        // sings with Neve, from the moment when she does
        var isSinging = tale.Has(Tale.Duet) || (tale.Talk?.End == TalkEnd.GiveDuet && tale.LineIndex >= 5) || isEvening;
        return voice switch
        {
            Voice.Waves => 0.09f,
            Voice.Lute => isFight ? 0.12f : 0.22f,
            Voice.Glow => tale.SleepingDials >= 1 ? 0.16f : 0,
            Voice.Reed => tale.SleepingDials >= 2 && !isFight ? 0.14f : 0,
            Voice.Sing => isSinging && !isFight ? isEvening ? 0.26f : 0.18f : 0,
            _ => isFight ? 0.32f : 0
        };
    }

    /// <summary>
    /// Plays the whole song on the last evening. It ends once, with the words that say so, and then it begins again.
    /// </summary>
    private static float GetFeastVolume(Voice voice, Tale tale, bool isMenu)
    {
        var isOver = tale.Chapter == Chapter.TheLastSong;
        var line = isMenu || isOver ? Story.SongIsOver + 1 : tale.Talk?.End == TalkEnd.FinishTale ? tale.LineIndex : 0;
        if (line == Story.SongIsOver)
        {
            return 0;
        }

        return voice switch
        {
            Voice.Harp => 0.24f,
            Voice.Flute => line >= Story.SongIsOver - 3 ? 0.24f : 0,
            Voice.Strings => line >= Story.SongIsOver - 2 ? 0.24f : 0,
            Voice.Choir => line >= Story.SongIsOver - 2 ? 0.28f : 0,
            _ => 0
        };
    }

    private static float GetHarbourVolume(Voice voice, Tale tale, bool isMenu)
    {
        if (isMenu)
        {
            return voice switch { Voice.Rain => 0.12f, Voice.Squeeze => 0.2f, _ => 0 };
        }

        // stops the rain with the words that say so
        var isDry = tale.Chapter == Chapter.TheSail || (tale.Talk?.End == TalkEnd.FinishRain && tale.LineIndex >= Story.RainStops);
        var rain = isDry ? 0 : 0.14f;
        var isTalk = tale.Talk is not null;
        if (tale.Boss is { IsAngry: true })
        {
            return voice switch
            {
                Voice.Rain => rain,
                Voice.StormBass => isTalk ? 0.08f : 0.28f,
                Voice.StormReed => isTalk ? 0 : 0.24f,
                Voice.StormPipe => isTalk || !tale.Has("Truth") ? 0 : 0.16f,
                Voice.StormDrums => isTalk ? 0 : 0.34f,
                _ => 0
            };
        }

        if (Song.IsBoss(voice))
        {
            return 0;
        }

        var isFight = tale.IsFighting && !isTalk;
        return voice switch
        {
            Voice.Rain => rain,
            Voice.Squeeze => isFight ? 0.1f : 0.17f,
            Voice.Fiddle => tale.Voices >= 1 && !isFight ? 0.17f : 0,
            Voice.Whistle => tale.Voices >= 2 && !isFight ? 0.13f : 0,
            // hums a little while a lost voice follows the hero
            Voice.Hands => isFight ? 0 : tale.Voices >= 3 ? 0.2f : tale.Carried is not null ? 0.08f : 0,
            _ => isFight ? 0.32f : 0
        };
    }

    private static float GetDeepVolume(Voice voice, Tale tale, bool isMenu)
    {
        if (isMenu)
        {
            return voice switch { Voice.Drip => 0.26f, Voice.Drone => 0.2f, _ => 0 };
        }

        if (tale.Chapter == Chapter.TheChorus || tale.Talk?.End == TalkEnd.FinishDeep)
        {
            // gives the whole song of the Vale at last, one voice after the other
            var line = tale.Chapter == Chapter.TheChorus ? 9 : tale.LineIndex;
            return voice switch
            {
                Voice.Drip => 0.18f,
                Voice.Flute => line >= 1 ? 0.2f : 0,
                Voice.Strings => line >= 2 ? 0.2f : 0,
                Voice.Harp => line >= 3 ? 0.22f : 0,
                Voice.Choir => line >= 3 ? 0.24f : 0,
                _ => 0
            };
        }

        var isTalk = tale.Talk is not null;
        if (tale.Boss is { IsAngry: true })
        {
            return voice switch
            {
                Voice.MirrorBass => isTalk ? 0 : 0.28f,
                Voice.MirrorLead => isTalk ? 0 : 0.22f,
                Voice.MirrorAnswer => tale.IsSplit ? 0.24f : isTalk ? 0.1f : 0.1f,
                Voice.MirrorDrums => isTalk ? 0 : 0.34f,
                _ => 0
            };
        }

        if (Song.IsBoss(voice))
        {
            return 0;
        }

        if (tale.Bell is not null || tale.Chapter == Chapter.TheVerse)
        {
            // leaves the room to the notes of the bell
            return voice == Voice.Drone ? 0.1f : 0;
        }

        var isFight = tale.IsFighting && !isTalk;
        return voice switch
        {
            Voice.Drip => isFight ? 0.12f : 0.24f,
            Voice.Drone => 0.22f,
            Voice.Hum => isFight ? 0 : 0.1f + (0.05f * tale.Bells),
            Voice.Strings => tale.Bells >= 2 ? 0.14f : 0,
            Voice.DeepDrums => isFight ? 0.34f : 0,
            _ => 0
        };
    }

    private static float GetRoadVolume(Voice voice, Tale tale, bool isMenu)
    {
        if (isMenu)
        {
            return voice switch { Voice.Bells => 0.28f, Voice.Pads => 0.16f, _ => 0 };
        }

        var isTalk = tale.Talk is not null;
        if (tale.Talk?.End == TalkEnd.FinishRoad)
        {
            // lets the voices come back one after the other, like the lamps
            return voice switch
            {
                Voice.Bells => 0.2f,
                Voice.Pads => tale.LineIndex >= 1 ? 0.24f : 0,
                Voice.Horn => tale.LineIndex >= 1 ? 0.22f : 0,
                Voice.Carol => tale.LineIndex >= 2 ? 0.26f : 0,
                _ => 0
            };
        }

        if (tale.Boss is { IsAngry: true })
        {
            // takes the melody away in the dark, and gives it back with the light
            return voice switch
            {
                Voice.Toll => 0.28f,
                Voice.Gallop => isTalk ? 0 : 0.28f,
                Voice.Brass => isTalk || tale.IsDark ? 0 : 0.24f,
                Voice.IceDrums => isTalk ? 0 : tale.IsDark ? 0.18f : 0.34f,
                _ => 0
            };
        }

        if (Song.IsBoss(voice))
        {
            return 0;
        }

        var isFight = tale.IsFighting && !isTalk;
        return voice switch
        {
            Voice.Bells => isFight ? 0.14f : 0.25f,
            Voice.Pads => tale.Lamps >= 1 ? 0.22f : 0.08f,
            Voice.Horn => tale.Lamps >= 2 && !isFight ? 0.18f : 0,
            Voice.Carol => tale.Lamps >= 4 && !isFight ? 0.18f : 0,
            _ => isFight ? 0.32f : 0
        };
    }

    private static float GetValeVolume(Voice voice, Tale tale, bool isMenu)
    {
        if (isMenu)
        {
            return voice switch { Voice.Harp => 0.3f, Voice.Strings => 0.18f, _ => 0 };
        }

        if (tale.Talk?.End == TalkEnd.GiveSong)
        {
            // leaves one voice, then none
            return voice == Voice.Harp && tale.LineIndex < 4 ? 0.2f : 0;
        }

        if (tale.Talk?.End == TalkEnd.Finish)
        {
            return voice switch
            {
                Voice.Flute => 0.3f,
                Voice.Choir => tale.LineIndex >= 1 ? 0.26f : 0,
                Voice.Drums => 0,
                _ => tale.LineIndex >= 2 ? 0.3f : 0
            };
        }

        if (tale.Boss is { IsAngry: true } boss)
        {
            // leaves only a low organ for the words in the middle of the fight
            var isTalk = tale.Talk is not null;
            return voice switch
            {
                Voice.Organ => isTalk ? 0.08f : 0.26f,
                Voice.March => isTalk ? 0 : 0.26f,
                Voice.Chant => boss.Health <= boss.MaxHealth / 2 ? 0.24f : 0,
                Voice.BossDrums => isTalk ? 0 : 0.36f,
                _ => 0
            };
        }

        if (Song.IsBoss(voice))
        {
            return 0;
        }

        var isFree = tale.Chapter >= Chapter.TheWayHome;
        var isFight = tale.IsFighting && tale.Talk is null;
        return voice switch
        {
            Voice.Harp => isFight ? 0.16f : tale.Chapter == Chapter.TheQuiet ? 0.13f : 0.26f,
            Voice.Strings => isFree || tale.FindStone(StoneKind.Frost) is not null ? 0.22f : 0,
            Voice.Flute => isFight ? 0 : isFree || tale.FindStone(StoneKind.Dawn) is not null ? 0.2f : 0,
            Voice.Choir => isFree ? 0.26f : 0,
            _ => isFight ? 0.34f : 0
        };
    }

    public void Update(Tale tale, bool isMenu, bool isWalking, float elapsed)
    {
        var isBossFight = !isMenu && tale.Boss is { IsAngry: true };
        if (isBossFight && !_isBossFight)
        {
            // starts the piece from its first bar with the fight
            foreach (var (_, instance) in _voices.Where(entry => Song.IsBoss(entry.Key)))
            {
                instance.Stop();
                instance.Volume = 0;
                instance.Play();
            }
        }

        _isBossFight = isBossFight;
        // makes room at once, because the first note of a bell comes soon
        _isTune = tale.Bell is not null;
        foreach (var (voice, instance) in _voices)
        {
            var target = GetVolume(voice, tale, isMenu);
            // brings a voice in slowly, like somebody who starts to sing
            var isFast = isBossFight || _isTune || voice is Voice.Drums or Voice.SnowDrums or Voice.DeepDrums or Voice.QuayDrums or Voice.NoonDrums
                || (tale.Talk?.End == TalkEnd.FinishTale && tale.LineIndex == Story.SongIsOver);
            instance.Volume = MathHelper.Lerp(instance.Volume, target, 1 - MathF.Exp((isFast ? -2.5f : -0.8f) * elapsed));
        }

        if (_steps is not null)
        {
            _steps.Volume = MathHelper.Lerp(_steps.Volume, isWalking ? 0.16f : 0, 1 - MathF.Exp(-14 * elapsed));
        }
    }

    public void Play(TaleEvent item)
    {
        var isHero = item.Actor?.Kind == FighterKind.Hero;
        var isBoss = item.Actor?.IsBoss == true;
        var (name, volume, pitch) = item.Kind switch
        {
            TaleEventKind.Slash => ("jump", 0.18f, item.Amount == 2 ? 0 : 0.4f),
            TaleEventKind.Dash => ("jump", 0.16f, 0.9f),
            TaleEventKind.Hit when isHero => ("land", 0.6f, -0.4f),
            TaleEventKind.Hit => ("enemy_hurt", 0.28f, isBoss ? -0.6f : 0),
            TaleEventKind.Block => ("land", 0.5f, 0.5f),
            TaleEventKind.PerfectBlock => ("weapon_change", 0.5f, 0.6f),
            TaleEventKind.Blow => ("enemy_attack", 0.2f, isBoss ? -0.7f : 0),
            TaleEventKind.Cast => ("jump", 0.3f, -0.8f),
            TaleEventKind.Burst => ("enemy_destroy", 0.3f, -0.5f),
            TaleEventKind.Frost => ("weapon_change", 0.4f, -0.3f),
            TaleEventKind.Gale => ("jump", 0.5f, -0.6f),
            TaleEventKind.LampLit => ("chime", 0.4f, 0),
            TaleEventKind.Note => ($"note{item.Amount}", 0.6f, 0),
            TaleEventKind.WrongNote => ("low", 0.3f, 0.2f),
            TaleEventKind.BellRung => ("rest", 0.6f, 0),
            TaleEventKind.VoiceTaken => ("echo", 0.5f, 0),
            TaleEventKind.VoiceHome => ("rest", 0.6f, 0),
            TaleEventKind.Tide => ("jump", 0.5f, -0.9f),
            TaleEventKind.Hooked => ("land", 0.5f, -0.2f),
            TaleEventKind.Wave => ("low", 0.4f, -0.4f),
            TaleEventKind.MirrorTurned => ("weapon_change", 0.3f, 0.4f),
            TaleEventKind.DialSleeps => ("rest", 0.6f, 0),
            TaleEventKind.Landed => ("land", 0.6f, -0.6f),
            TaleEventKind.Split => ("low", 0.6f, 0.3f),
            TaleEventKind.Chime => ("chime", 0.4f, 0.4f),
            TaleEventKind.LampsOut => ("low", 0.6f, -0.2f),
            TaleEventKind.Crescendo => ("chime", 0.6f, -0.2f),
            TaleEventKind.Shield or TaleEventKind.Heal => ("chime", 0.32f, 0.3f),
            TaleEventKind.Death => ("enemy_destroy", 0.3f, 0),
            TaleEventKind.LevelUp or TaleEventKind.StoneGrows => ("chime", 0.5f, 0.1f),
            TaleEventKind.StoneTaken or TaleEventKind.GateOpened or TaleEventKind.BossDown => ("rest", 0.6f, 0),
            TaleEventKind.ChestOpened => ("coin", 0.35f, 0),
            TaleEventKind.EchoHeard => ("echo", 0.5f, 0),
            TaleEventKind.Rest or TaleEventKind.Return or TaleEventKind.Traveled => ("rest", 0.5f, -0.1f),
            TaleEventKind.AreaFound => ("echo", 0.3f, -0.3f),
            TaleEventKind.Fall => ("low", 0.6f, 0),
            TaleEventKind.Refused => ("land", 0.2f, 0.8f),
            _ => ("", 0f, 0f)
        };
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, 0);
        }
    }

    public void Dispose()
    {
        _steps?.Dispose();
        foreach (var voice in _voices.Values)
        {
            voice.Dispose();
        }

        foreach (var sound in _sounds.Values)
        {
            sound.Dispose();
        }

        _voices.Clear();
        _sounds.Clear();
    }

    private void Add(string name, float[] sound)
    {
        _sounds[name] = new SoundEffect(Song.ToBytes(sound), Song.Rate, AudioChannels.Mono);
    }
}
