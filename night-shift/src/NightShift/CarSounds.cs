using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace NightShift;

/// <summary>
/// Plays the engine, the tyres and the hits. Stays silent on a machine without an audio device.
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

    /// <summary>
    /// Follows the engine, so that each gear is heard. Without a car, everything goes quiet.
    /// </summary>
    public void Update(Car? car, float throttle, float elapsed)
    {
        // forgets the hit even without a sound, because it counts only once
        var hit = car?.LastHit ?? 0;
        if (car is not null)
        {
            car.LastHit = 0;
        }

        if (_engine is null || _skid is null || _impact is null)
        {
            return;
        }

        var pace = 1 - MathF.Exp(-9 * elapsed);
        var turns = car is null ? 0 : MathHelper.Clamp(car.EngineSpeed / car.Setup.Spec.Redline, 0, 1);
        _engine.Pitch = MathHelper.Clamp(-0.85f + (1.65f * turns), -1, 1);
        _engine.Volume = MathHelper.Lerp(_engine.Volume, car is null ? 0 : 0.16f + (0.1f * turns) + (0.14f * throttle), pace);
        _skid.Volume = MathHelper.Lerp(_skid.Volume, car is null ? 0 : MathHelper.Clamp((car.Slip - 0.85f) * 0.9f, 0, 0.35f), pace);
        if (hit > 1.5f)
        {
            _impact.Play(MathHelper.Clamp(hit / 20, 0.08f, 0.6f), 0, 0);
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
