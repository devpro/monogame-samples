using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace CarRace;

/// <summary>
/// Plays the sounds of the car of the player. Stays silent on a machine without an audio device.
/// </summary>
public sealed class CarSounds : IDisposable
{
    private readonly List<SoundEffect> _effects = [];
    private readonly SoundEffectInstance? _engine;
    private readonly SoundEffectInstance? _skid;
    private readonly SoundEffect? _impact;

    public CarSounds(string folder)
    {
        try
        {
            _engine = StartLoop(Path.Combine(folder, "engine.wav"));
            _skid = StartLoop(Path.Combine(folder, "skid.wav"));
            _impact = Load(Path.Combine(folder, "impact.wav"));
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    public void Update(Car car, float throttle, float impact, float elapsed)
    {
        if (_engine is null || _skid is null || _impact is null)
        {
            return;
        }

        var speed = MathHelper.Clamp(MathF.Abs(car.Speed) / Car.RoadSpeed, 0, 1);
        _engine.Pitch = MathHelper.Lerp(-0.6f, 0.7f, speed);
        _engine.Volume = MathHelper.Lerp(_engine.Volume, throttle > 0 ? 0.45f : 0.25f, 1 - MathF.Exp(-6 * elapsed));
        _skid.Volume = MathHelper.Lerp(_skid.Volume, MathHelper.Clamp((car.Slide - 4) / 10, 0, 0.5f), 1 - MathF.Exp(-13 * elapsed));
        if (impact > 2)
        {
            _impact.Play(MathHelper.Clamp(impact / 20, 0.1f, 0.8f), 0, 0);
        }
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _skid?.Dispose();
        foreach (var effect in _effects)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    private SoundEffect Load(string path)
    {
        var effect = SoundEffect.FromFile(path);
        _effects.Add(effect);
        return effect;
    }

    private SoundEffectInstance StartLoop(string path)
    {
        var instance = Load(path).CreateInstance();
        instance.IsLooped = true;
        instance.Volume = 0;
        instance.Play();
        return instance;
    }
}
