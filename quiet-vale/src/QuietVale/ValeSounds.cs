using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace QuietVale;

/// <summary>
/// Plays the song of the Vale and the sounds of the fights. Stays silent on a machine without an audio device.
/// </summary>
public sealed class ValeSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly Dictionary<Voice, SoundEffectInstance> _voices = [];
    private readonly SoundEffectInstance? _steps;
    private bool _isBossFight;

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
    /// Gets the strength of each voice of the song: every stone that is found adds one.
    /// </summary>
    public static float GetVolume(Voice voice, Tale tale, bool isMenu)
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
        foreach (var (voice, instance) in _voices)
        {
            var target = GetVolume(voice, tale, isMenu);
            // brings a voice in slowly, like somebody who starts to sing
            instance.Volume = MathHelper.Lerp(instance.Volume, target, 1 - MathF.Exp((isBossFight || voice == Voice.Drums ? -2.5f : -0.8f) * elapsed));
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
            TaleEventKind.Crescendo => ("chime", 0.6f, -0.2f),
            TaleEventKind.Shield or TaleEventKind.Heal => ("chime", 0.32f, 0.3f),
            TaleEventKind.Death => ("enemy_destroy", 0.3f, 0),
            TaleEventKind.LevelUp or TaleEventKind.StoneGrows => ("chime", 0.5f, 0.1f),
            TaleEventKind.StoneTaken or TaleEventKind.GateOpened or TaleEventKind.BossDown => ("rest", 0.6f, 0),
            TaleEventKind.ChestOpened => ("coin", 0.35f, 0),
            TaleEventKind.EchoHeard => ("echo", 0.5f, 0),
            TaleEventKind.Rest or TaleEventKind.Return => ("rest", 0.5f, -0.1f),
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
