using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace LanternSky;

/// <summary>
/// Plays the wind, the weather, the engine, the music and the events. Stays silent on a machine without an audio device.
/// </summary>
public sealed class SkySounds : IDisposable
{
    private static readonly float[] s_scale = [523.25f, 587.33f, 659.25f, 783.99f, 880, 1046.5f];

    private const float MusicVolume = 0.5f;
    private const float FadeOutTime = 1.2f;
    private const float FadeInTime = 1.8f;

    private readonly string _folder;
    private readonly List<SoundEffect> _all = [];
    private readonly Dictionary<VoyageEvent, SoundEffect> _events = [];
    private readonly SoundEffect[] _motes = [];
    private readonly SoundEffectInstance? _wind;
    private readonly SoundEffectInstance? _engine;
    private readonly SoundEffectInstance? _rain;
    private readonly SoundEffectInstance? _lava;
    private readonly SoundEffect[] _calls = [];
    private readonly SoundEffect[] _shots = [];
    private readonly MoodWatch _watch = new();
    private readonly Dictionary<string, TimeSpan> _places = [];
    private Song? _track;
    private string _name = string.Empty;
    private float _strength = 1;
    private float _callWait = 2;
    private int _call;
    private int _shot;
    private int _mote;
    private float _moteTime;

    public SkySounds(string folder)
    {
        _folder = Path.Combine(folder, "Music");
        var sounds = Path.Combine(folder, "Sounds");
        try
        {
            _motes = [.. s_scale.Select(frequency => Create(Tones.Bell(frequency, 0.9f)))];
            _shots = [.. Enumerable.Range(1, 4).Select(seed => Create(Tones.Breath(0.2f, seed)))];
            _events[VoyageEvent.FoeFired] = Create(Tones.Slide(210, 120, 0.4f));
            _events[VoyageEvent.FoeHit] = Create(Tones.Bell(392, 0.16f));
            _events[VoyageEvent.FoeGone] = Create(Tones.Slide(330, 90, 0.8f));
            _events[VoyageEvent.KnotGone] = Create(Tones.Slide(262, 60, 1.3f));
            _events[VoyageEvent.Hurt] = Create(Tones.Slide(150, 70, 0.45f));
            _events[VoyageEvent.Fainted] = Create(Tones.Slide(300, 55, 1.8f));
            _events[VoyageEvent.Lit] = Create(Tones.Bell(261.63f, 4.5f));
            _events[VoyageEvent.ErrandStep] = Create(Tones.Bell(523.25f, 1.6f));
            _events[VoyageEvent.ErrandLost] = Create(Tones.Slide(294, 147, 1.1f));
            _events[VoyageEvent.ErrandDone] = Create(Tones.Bell(392, 3));
            _events[VoyageEvent.BossGone] = Create(Tones.Bell(130.81f, 6));
            _events[VoyageEvent.Rolled] = Create(Tones.Slide(260, 620, 0.42f));
            _rain = Repeat(Load(sounds, "rain.wav"));
            _lava = Repeat(Load(sounds, "lava.wav"));
            _calls = [Load(sounds, "serpent-1.wav"), Load(sounds, "serpent-2.wav")];
            _wind = Repeat(Create(Tones.Wind(5, 0.06f, 3)));
            _engine = Repeat(Create(Tones.Wind(3, 0.018f, 8)));
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Gets the file with the music of a region, or of a fight in it.
    /// </summary>
    public static string GetTrack(RegionKind kind, Mood mood)
    {
        return (mood, kind) switch
        {
            (Mood.Fight, _) => "race-the-sun.ogg",
            (Mood.Boss, _) => "ignis.ogg",
            (_, RegionKind.Snow or RegionKind.Night) => "snowfall.ogg",
            (_, RegionKind.Rain or RegionKind.Ember) => "undertow.ogg",
            (_, RegionKind.Blossom or RegionKind.Clouds) => "aurora.ogg",
            _ => "distant-sun.ogg"
        };
    }

    public void StartMusic(RegionKind kind)
    {
        if (_wind is null)
        {
            return;
        }

        _watch.Reset();
        _places.Clear();
        _strength = 1;
        Play(GetTrack(kind, Mood.Calm));
    }

    /// <summary>
    /// Follows the speed of the ship, or calms down while a menu is open.
    /// </summary>
    public void Update(Voyage voyage, bool isFlying, bool isTelling, float dark, float elapsed)
    {
        if (isTelling)
        {
            _watch.Step(voyage.IsInFight, voyage.IsBossNear, elapsed);
        }

        FollowMood(voyage.Region.Kind, dark, elapsed);

        var flight = voyage.Flight;
        _moteTime += elapsed;
        if (_wind is null || _engine is null || _rain is null || _lava is null)
        {
            return;
        }

        var speed = isFlying ? MathHelper.Clamp((flight.Speed - Flight.Slow) / (Flight.Fast - Flight.Slow), 0, 1) : 0;
        var amount = 1 - MathF.Exp(-3 * elapsed);
        _wind.Volume = MathHelper.Lerp(_wind.Volume, 0.07f + (speed * 0.3f), amount);
        _wind.Pitch = MathHelper.Lerp(_wind.Pitch, (speed * 0.7f) - 0.3f, amount);
        _engine.Volume = MathHelper.Lerp(_engine.Volume, isFlying ? 0.22f + (speed * 0.25f) : 0.06f, amount);
        var kind = voyage.Region.Kind;
        _rain.Volume = MathHelper.Lerp(_rain.Volume, kind == RegionKind.Rain ? 0.3f : 0, amount);
        // gets louder near the ground, where the lava is
        var depth = 1 - MathHelper.Clamp((flight.Position.Y - voyage.Land.Surface) / 320, 0, 1);
        _lava.Volume = MathHelper.Lerp(_lava.Volume, kind == RegionKind.Ember ? 0.08f + (depth * 0.3f) : 0, amount);
        if (isFlying)
        {
            CallSerpent(voyage, elapsed);
        }

        _engine.Pitch = MathHelper.Lerp(_engine.Pitch, speed - 0.4f, amount);
    }

    public void Play(VoyageEvent happened)
    {
        if (happened == VoyageEvent.Mote && _motes.Length > 0)
        {
            // goes up with each mote of a line, and starts again after a break
            _mote = _moteTime < 1.6f ? Math.Min(_mote + 1, _motes.Length - 1) : 0;
            _moteTime = 0;
            _motes[_mote].Play(0.22f, 0, 0);
        }
        else if (happened == VoyageEvent.Fired && _shots.Length > 0)
        {
            // changes a little with each shot, or a row of them would sound like a machine
            _shot++;
            _shots[_shot % _shots.Length].Play(0.2f, -0.2f + (0.1f * (_shot % 3)), 0);
        }
        else if (_events.TryGetValue(happened, out var sound))
        {
            sound.Play(happened switch { VoyageEvent.FoeHit => 0.12f, VoyageEvent.Lit => 0.5f, _ => 0.3f }, 0, 0);
        }
    }

    public void Dispose()
    {
        StopMusic();
        _wind?.Dispose();
        _engine?.Dispose();
        _rain?.Dispose();
        _lava?.Dispose();
        foreach (var sound in _all)
        {
            sound.Dispose();
        }

        _all.Clear();
        _events.Clear();
    }

    /// <summary>
    /// Lets the serpent call now and then. It is heard from far away, which tells that something waits there.
    /// </summary>
    private void CallSerpent(Voyage voyage, float elapsed)
    {
        if (voyage.Boss is not { Kind: BossKind.Serpent } boss)
        {
            return;
        }

        _callWait -= elapsed;
        var distance = Vector3.Distance(boss.Position, voyage.Flight.Position);
        if (_callWait > 0 || distance > 1500)
        {
            return;
        }

        // changes the tone a little each time, so that two calls do not sound like one record
        _calls[_call % _calls.Length].Play(0.08f + (0.42f * MathF.Pow(1 - (distance / 1500), 2)), -0.12f + (0.08f * (_call % 4)), 0);
        _call++;
        _callWait = 8 + (_call % 3 * 2.5f);
    }

    /// <summary>
    /// Fades to another track when the mood changes.
    /// </summary>
    private void FollowMood(RegionKind kind, float dark, float elapsed)
    {
        if (_track is null)
        {
            return;
        }

        var name = GetTrack(kind, _watch.Mood);
        _strength = MathHelper.Clamp(_strength + (name == _name ? elapsed / FadeInTime : -elapsed / FadeOutTime), 0, 1);
        if (name != _name && _strength <= 0)
        {
            _places[_name] = MediaPlayer.PlayPosition;
            Play(name);
        }

        // follows the picture, which gets dark between two regions, so that no music stops at once
        MediaPlayer.Volume = MusicVolume * (1 - dark) * _strength;
    }

    /// <summary>
    /// Goes on where a track stopped, or each fight would begin with the same notes.
    /// </summary>
    private void Play(string name)
    {
        StopMusic();
        _name = name;
        _track = Song.FromUri(name, new Uri(Path.Combine(_folder, name)));
        (MediaPlayer.IsRepeating, MediaPlayer.Volume) = (true, 0);
        MediaPlayer.Play(_track, _places.GetValueOrDefault(name));
    }

    private void StopMusic()
    {
        if (_track is not null)
        {
            MediaPlayer.Stop();
            _track.Dispose();
            _track = null;
        }
    }

    private SoundEffect Create(float[] tone)
    {
        var sound = new SoundEffect(Tones.ToBytes(tone), Tones.Rate, AudioChannels.Mono);
        _all.Add(sound);
        return sound;
    }

    private SoundEffect Load(string folder, string name)
    {
        var sound = SoundEffect.FromFile(Path.Combine(folder, name));
        _all.Add(sound);
        return sound;
    }

    private static SoundEffectInstance Repeat(SoundEffect effect)
    {
        var sound = effect.CreateInstance();
        (sound.IsLooped, sound.Volume) = (true, 0);
        sound.Play();
        return sound;
    }
}
