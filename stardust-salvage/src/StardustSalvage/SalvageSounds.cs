using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace StardustSalvage;

/// <summary>
/// Plays the music and the sounds. Stays silent on a machine without an audio device.
/// </summary>
public sealed class SalvageSounds : IDisposable
{
    private const float MusicVolume = 0.3f;

    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly Dictionary<(int Piece, Voice Voice), SoundEffectInstance> _voices = [];
    private readonly SoundEffectInstance? _steps;
    private readonly SoundEffectInstance? _hum;
    private readonly SoundEffectInstance? _rain;
    private readonly SoundEffectInstance? _wind;
    private float _cogPitch;
    private float _fight;
    private int _piece = -1;

    public SalvageSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }

            Add("boom", Score.PlayBoom(0.9f, 62));
            Add("thump", Score.PlayBoom(0.5f, 85));
            Add("low", Score.PlayBoom(1.6f, 40));
            Add("hum", Score.PlayHum());
            Add("rain", Score.PlayNoise(0.45f, 0.15f));
            Add("wind", Score.PlayNoise(0.03f, 0.6f));
            Add("goal", Score.PlayChime(0.1f, 69, 74, 78, 81));
            Add("level", Score.PlayChime(0.07f, 67, 71, 74, 79, 83));
            Add("star", Score.PlayChime(0.08f, 74, 78, 81, 86, 90));
            Add("glass", Score.PlayChime(0.06f, 83, 90));
            Add("disco", Score.PlayChime(0.13f, 62, 69, 74, 69, 77, 74, 69, 74));

            // plays all the voices at once, because one after the other makes the player wait
            var voices = Enumerable.Range(0, Score.Count).SelectMany(piece => Enum.GetValues<Voice>().Select(voice => (piece, voice)));
            foreach (var (piece, voice, sound) in voices.AsParallel().Select(entry => (entry.piece, entry.voice, Score.Play(entry.piece, entry.voice))).ToList())
            {
                Add($"{piece}{voice}", sound);
                var instance = _sounds[$"{piece}{voice}"].CreateInstance();
                (instance.IsLooped, instance.Volume) = (true, 0);
                _voices[(piece, voice)] = instance;
            }

            _steps = CreateLoop("walking");
            _hum = CreateLoop("hum");
            _rain = CreateLoop("rain");
            _wind = CreateLoop("wind");
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Changes the strength of the voices softly. A fight adds the bass and the drums.
    /// </summary>
    public void UpdateMusic(int piece, bool isFighting, float strength, float elapsed)
    {
        if (_voices.Count == 0)
        {
            return;
        }

        if (piece != _piece)
        {
            _piece = piece;
            foreach (var voice in Enum.GetValues<Voice>())
            {
                _voices[(piece, voice)].Stop();
                _voices[(piece, voice)].Play();
            }
        }

        _fight = MathHelper.Lerp(_fight, isFighting ? 1 : 0, 1 - MathF.Exp((isFighting ? -2.5f : -0.6f) * elapsed));
        foreach (var ((number, voice), instance) in _voices)
        {
            var wanted = number != piece ? 0 : MusicVolume * strength * voice switch
            {
                Voice.Pads => 0.75f,
                Voice.Melody => 0.5f,
                Voice.Bass => 0.18f + (0.6f * _fight),
                _ => 0.1f + (0.75f * _fight)
            };
            instance.Volume = MathHelper.Lerp(instance.Volume, wanted, 1 - MathF.Exp(-2.5f * elapsed));
            if (number != piece && instance.Volume < 0.005f && instance.State == SoundState.Playing)
            {
                instance.Stop();
            }
        }
    }

    public void Update(Mission? mission, float elapsed)
    {
        _cogPitch = MathF.Max(0, _cogPitch - (elapsed * 0.6f));
        var speed = mission is null ? 0 : new Vector2(mission.Hero.Velocity.X, mission.Hero.Velocity.Z).Length() / Hero.Speed;
        Fade(_steps, mission is { IsDown: false } && mission.Hero.IsGrounded ? speed * 0.22f : 0, elapsed);
        Fade(_hum, mission is null ? 0 : mission.Ribbon.Count > 0 || mission.Hero.Rail is not null ? 0.16f : 0, elapsed);
        Fade(_rain, mission?.Zone.Weather switch { Weather.Rain => 0.1f, Weather.Storm => 0.05f, _ => 0 }, elapsed);
        var isLifted = mission is { Hero.IsGliding: true } && mission.Zone.GetWind(mission.Hero.Position) is not null;
        Fade(_wind, isLifted ? 0.4f : mission?.Zone.Weather switch { Weather.Storm => 0.2f, Weather.Snow => 0.12f, _ => 0 }, elapsed);
    }

    public void Play(MissionEvent happening, Vector3 ear)
    {
        // makes what is far away softer
        var near = 1 / (1 + (Vector3.Distance(happening.Place, ear) * 0.045f));
        switch (happening.Kind)
        {
            case EventKind.Cog:
                // goes up with each cog of a group, which makes them pleasant to collect
                Play("coin", 0.16f, -0.2f + _cogPitch);
                _cogPitch = MathF.Min(0.9f, _cogPitch + 0.04f);
                break;
            case EventKind.Shot:
                Play(happening.Weapon switch { WeaponKind.Comet => "low", WeaponKind.Swarm => "blaster_repeater", _ => "blaster" }, happening.Weapon == WeaponKind.Comet ? 0.5f : 0.2f, happening.Weapon == WeaponKind.Swarm ? 0.5f : 0.1f);
                break;
            case EventKind.LevelUp:
                Play("level", 0.55f, 0);
                break;
            default:
                var (name, volume, pitch) = happening.Kind switch
                {
                    EventKind.Jump => ("jump", 0.26f, 0f),
                    EventKind.Land => ("land", 0.25f, 0),
                    EventKind.Dash => ("jump", 0.24f, 0.7f),
                    EventKind.Strike => ("jump", 0.22f, -0.5f),
                    EventKind.StrikeHit => ("enemy_hurt", 0.4f, -0.3f),
                    EventKind.HammerSlam => ("boom", 0.4f, 0.1f),
                    EventKind.Lob => ("jump", 0.3f, -0.8f),
                    EventKind.Empty => ("weapon_change", 0.3f, -0.4f),
                    EventKind.FoeShot => ("enemy_attack", 0.25f, 0.1f),
                    EventKind.Bite => ("enemy_attack", 0.25f, -0.6f),
                    EventKind.FoeHit => ("enemy_hurt", 0.1f, 0.2f),
                    EventKind.FoeDown => ("enemy_destroy", 0.38f, 0),
                    EventKind.Burst => ("boom", 0.5f, 0.1f),
                    EventKind.CrateBroken => ("break", 0.4f, 0),
                    EventKind.Health => ("coin", 0.35f, 0.9f),
                    EventKind.Ammo => ("weapon_change", 0.35f, 0.2f),
                    EventKind.Glass => ("glass", 0.45f, 0),
                    EventKind.Star => ("star", 0.55f, 0),
                    EventKind.QuestStep => ("star", 0.35f, 0.15f),
                    EventKind.QuestDone => ("goal", 0.55f, 0.1f),
                    EventKind.QuestLost => ("weapon_change", 0.4f, -0.4f),
                    EventKind.Cell or EventKind.GoalDone => ("goal", 0.5f, 0),
                    EventKind.HeroHurt => ("enemy_hurt", 0.45f, -0.7f),
                    EventKind.HeroDown or EventKind.HeroFell => ("fall", 0.4f, 0),
                    EventKind.Music => ("disco", 0.5f, 0),
                    EventKind.Roar => ("low", 0.75f, 0.2f),
                    EventKind.Sand => ("thump", 0.35f, -0.3f),
                    EventKind.Slam => ("boom", 0.75f, -0.4f),
                    EventKind.Crash => ("boom", 0.8f, 0),
                    EventKind.Shield => ("star", 0.35f, -0.7f),
                    EventKind.Spring => ("jump", 0.4f, 0.9f),
                    EventKind.Splash => ("break", 0.25f, -0.8f),
                    EventKind.LampLit => ("goal", 0.35f, 0.3f),
                    EventKind.LampOut => ("fall", 0.3f, 0.4f),
                    EventKind.Treasure => ("star", 0.6f, -0.2f),
                    EventKind.Saved => ("level", 0.6f, -0.4f),
                    EventKind.Coil => ("weapon_change", 0.25f, -0.6f),
                    EventKind.Return => ("enemy_hurt", 0.5f, -0.6f),
                    EventKind.BossDown => ("low", 0.9f, -0.2f),
                    _ => ("coin", 0.4f, -0.2f)
                };
                Play(name, volume * near, pitch);
                break;
        }
    }

    public void Play(string name, float volume, float pitch)
    {
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, MathHelper.Clamp(pitch, -1, 1), 0);
        }
    }

    public void Dispose()
    {
        _steps?.Dispose();
        _hum?.Dispose();
        _rain?.Dispose();
        _wind?.Dispose();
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

    private static void Fade(SoundEffectInstance? loop, float volume, float elapsed)
    {
        if (loop is not null)
        {
            loop.Volume = MathHelper.Lerp(loop.Volume, MathHelper.Clamp(volume, 0, 1), 1 - MathF.Exp(-14 * elapsed));
        }
    }

    private SoundEffectInstance CreateLoop(string name)
    {
        var loop = _sounds[name].CreateInstance();
        (loop.IsLooped, loop.Volume) = (true, 0);
        loop.Play();
        return loop;
    }

    private void Add(string name, float[] sound)
    {
        _sounds[name] = new SoundEffect(Score.ToBytes(sound), Score.Rate, AudioChannels.Mono);
    }
}
