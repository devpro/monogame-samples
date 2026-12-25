using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace FallenKeep;

/// <summary>
/// Plays the wind, the music, the steps and the blades. Stays silent on a computer without sound.
/// </summary>
public sealed class Sounds : IDisposable
{
    // makes the pieces equally loud, because each one was recorded in its own way
    private static readonly Dictionary<string, float> s_volumes = new() { ["march"] = 0.34f, ["keep"] = 0.46f, ["guardian"] = 0.17f, ["fight"] = 0.20f };

    private readonly Dictionary<string, List<SoundEffect>> _effects = [];
    private readonly Random _random = new(1);
    private readonly WindSound? _wind = WindSound.TryStart();
    private readonly MusicPlayer? _music;

    public Sounds(string assets)
    {
        if (_wind is null)
        {
            return;
        }

        _music = new MusicPlayer(Path.Combine(assets, "Music"));
        foreach (var file in Directory.GetFiles(Path.Combine(assets, "Sounds"), "*.wav").Order())
        {
            // keeps the versions of one sound together: hit1 and hit2 are both a hit
            var name = Path.GetFileNameWithoutExtension(file).TrimEnd('1', '2', '3', '4');
            if (!_effects.TryGetValue(name, out var versions))
            {
                versions = _effects[name] = [];
            }

            versions.Add(SoundEffect.FromFile(file));
        }
    }

    public void Step(float elapsed, float time, float z, string? piece)
    {
        _wind?.Step(time, z);
        _music?.Step(elapsed, piece, piece is null ? 0 : s_volumes[piece]);
    }

    public void Play(string name, float volume, float pan = 0, float pitch = 0)
    {
        if (!_effects.TryGetValue(name, out var versions) || volume < 0.01f)
        {
            return;
        }

        // changes each sound a little, because the ear knows a repeat at once
        var change = (_random.NextSingle() - 0.5f) * 0.16f;
        versions[_random.Next(versions.Count)].Play(MathHelper.Clamp(volume, 0, 1), MathHelper.Clamp(pitch + change, -1, 1), MathHelper.Clamp(pan, -1, 1));
    }

    public void Dispose()
    {
        _wind?.Dispose();
        _music?.Dispose();
        foreach (var effect in _effects.Values.SelectMany(versions => versions))
        {
            effect.Dispose();
        }
    }
}
