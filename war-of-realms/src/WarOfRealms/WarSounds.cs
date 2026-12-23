using Microsoft.Xna.Framework.Audio;

namespace WarOfRealms;

/// <summary>
/// Plays the sounds of the war. Stays silent on a machine without an audio device.
/// </summary>
public sealed class WarSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];

    public WarSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    public void Play(WarEventKind kind)
    {
        var (name, volume, pitch) = kind switch
        {
            WarEventKind.Conquest => ("enemy_attack", 0.35f, -0.2f),
            WarEventKind.Defence => ("enemy_hurt", 0.35f, -0.3f),
            WarEventKind.Recruit => ("coin", 0.25f, 0),
            WarEventKind.Build => ("weapon_change", 0.35f, -0.3f),
            WarEventKind.Shard => ("coin", 0.5f, 0.5f),
            WarEventKind.CompanyHealed => ("coin", 0.3f, 0.2f),
            WarEventKind.CompanyHurt or WarEventKind.CompanyLost => ("enemy_hurt", 0.5f, -0.6f),
            WarEventKind.Awakening => ("enemy_attack", 0.4f, -0.8f),
            _ => ("land", 0.25f, 0)
        };
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, 0);
        }
    }

    public void Dispose()
    {
        foreach (var sound in _sounds.Values)
        {
            sound.Dispose();
        }

        _sounds.Clear();
    }
}
