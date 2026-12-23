using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace CometKarts;

/// <summary>
/// Plays the sounds around the kart of the player. Stays silent on a machine without an audio device.
/// </summary>
public sealed class KartSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly SoundEffectInstance? _engine;
    private readonly SoundEffectInstance? _skid;

    public KartSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }

            _engine = StartLoop("engine");
            _skid = StartLoop("skid");
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Stops the loops, which would go on while a menu is open.
    /// </summary>
    public void Pause()
    {
        if (_engine is not null && _skid is not null)
        {
            (_engine.Volume, _skid.Volume) = (0, 0);
        }
    }

    public void Update(Kart kart, float throttle, float impact, float elapsed)
    {
        if (_engine is null || _skid is null)
        {
            return;
        }

        var speed = MathHelper.Clamp(MathF.Abs(kart.Speed) / (Kart.TopSpeed * Kart.BoostRatio), 0, 1);
        _engine.Pitch = MathHelper.Lerp(-0.4f, 0.9f, speed);
        _engine.Volume = MathHelper.Lerp(_engine.Volume, throttle > 0 ? 0.35f : 0.2f, 1 - MathF.Exp(-6 * elapsed));
        var skid = kart.IsAirborne ? 0 : MathHelper.Clamp((kart.Slide - 5) / 14, 0, 0.35f);
        _skid.Volume = MathHelper.Lerp(_skid.Volume, skid, 1 - MathF.Exp(-10 * elapsed));
        if (impact > 2)
        {
            Play("impact", MathHelper.Clamp(impact / 20, 0.1f, 0.6f));
        }
    }

    public void Play(RaceEventKind kind)
    {
        switch (kind)
        {
            case RaceEventKind.Box:
                Play("coin", 0.4f);
                break;
            case RaceEventKind.Launch:
                Play("fall", 0.4f, 0.5f);
                break;
            case RaceEventKind.Drop:
                Play("land", 0.5f, 0.3f);
                break;
            case RaceEventKind.Boost:
                Play("jump", 0.35f, -0.5f);
                break;
            case RaceEventKind.Shield:
                Play("coin", 0.4f, -0.4f);
                break;
            case RaceEventKind.Slow:
                Play("fall", 0.4f, -0.5f);
                break;
            case RaceEventKind.Hit:
                Play("break", 0.5f);
                break;
            case RaceEventKind.Blocked:
                Play("land", 0.5f, 0.6f);
                break;
            case RaceEventKind.Lap:
                Play("coin", 0.4f, 0.4f);
                break;
        }
    }

    public void Play(string name, float volume, float pitch = 0)
    {
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, 0);
        }
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _skid?.Dispose();
        foreach (var sound in _sounds.Values)
        {
            sound.Dispose();
        }

        _sounds.Clear();
    }

    private SoundEffectInstance StartLoop(string name)
    {
        var instance = _sounds[name].CreateInstance();
        instance.IsLooped = true;
        instance.Volume = 0;
        instance.Play();
        return instance;
    }
}
