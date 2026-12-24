using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace Rogue3D;

/// <summary>
/// Plays the sounds of the fights. Stays silent on a machine without an audio device.
/// </summary>
public sealed class RogueSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly SoundEffectInstance? _steps;

    public RogueSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }

            _steps = _sounds["walking"].CreateInstance();
            _steps.IsLooped = true;
            _steps.Volume = 0;
            _steps.Play();
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    public void Update(bool isWalking, float elapsed)
    {
        if (_steps is not null)
        {
            _steps.Volume = MathHelper.Lerp(_steps.Volume, isWalking ? 0.2f : 0, 1 - MathF.Exp(-14 * elapsed));
        }
    }

    public void Play(WorldEvent item)
    {
        var isHeroHit = item.Target?.Kind == CreatureKind.Hero;
        var (name, volume, pitch) = item.Kind switch
        {
            WorldEventKind.Slash => ("jump", 0.2f, 0.4f),
            WorldEventKind.Spin => ("jump", 0.3f, -0.5f),
            WorldEventKind.Dash => ("jump", 0.18f, 0.9f),
            WorldEventKind.Blow when item.Actor.Kind == CreatureKind.Archer => ("jump", 0.22f, 0.1f),
            WorldEventKind.Crash => ("land", 0.6f, -0.8f),
            WorldEventKind.BoltReturned => ("weapon_change", 0.5f, 0.6f),
            WorldEventKind.Blow when item.Actor.IsBoss => ("enemy_attack", 0.35f, -0.7f),
            WorldEventKind.Blow => ("enemy_attack", 0.25f, item.Actor.Kind == CreatureKind.Warrior ? -0.6f : 0),
            WorldEventKind.Cast => ("jump", 0.35f, -0.9f),
            WorldEventKind.Block => ("land", 0.5f, 0.5f),
            WorldEventKind.PerfectBlock => ("weapon_change", 0.5f, 0.6f),
            WorldEventKind.BoltBroken => ("enemy_hurt", 0.25f, 0.6f),
            WorldEventKind.BossAwake => ("enemy_attack", 0.45f, -0.9f),
            WorldEventKind.BossDeath => ("enemy_destroy", 0.55f, -0.8f),
            WorldEventKind.Hit when isHeroHit => ("land", 0.7f, -0.4f),
            WorldEventKind.Hit => ("enemy_hurt", 0.35f, 0),
            WorldEventKind.Death => ("enemy_destroy", 0.35f, isHeroHit ? -0.7f : 0),
            WorldEventKind.Pickup => ("coin", 0.35f, 0),
            WorldEventKind.Potion => ("weapon_change", 0.4f, 0.3f),
            WorldEventKind.LevelUp => ("coin", 0.5f, 0.6f),
            _ => (null, 0f, 0f)
        };
        if (name is not null && _sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, 0);
        }
    }

    public void Dispose()
    {
        _steps?.Dispose();
        foreach (var sound in _sounds.Values)
        {
            sound.Dispose();
        }

        _sounds.Clear();
    }
}
