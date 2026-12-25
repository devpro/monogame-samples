using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace FallenKeep;

/// <summary>
/// Plays the wind, the music, the steps and the blades. Stays silent on a computer without sound.
/// </summary>
public sealed class Sounds : IDisposable
{
    // makes the pieces equally loud, because each one was recorded in its own way
    private static readonly Dictionary<string, float> s_volumes = new()
    {
        ["march"] = 0.34f,
        ["keep"] = 0.46f,
        ["guardian"] = 0.17f,
        ["duel"] = 0.13f,
        ["keeper"] = 0.16f,
        ["crypt"] = 0.12f,
        ["beast"] = 0.20f,
        ["cave"] = 0.34f,
        ["queen"] = 0.16f
    };

    private readonly Dictionary<string, List<SoundEffect>> _effects = [];
    private readonly Random _random = new(1);
    private readonly WindSound? _wind = WindSound.TryStart();
    private readonly MusicPlayer? _music;
    private SoundEffectInstance? _burn;
    private float _crow = 20;

    public Sounds(string assets)
    {
        if (_wind is null)
        {
            return;
        }

        _effects["bell"] = [Bell.Create()];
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

    /// <param name="fire">The distance to the nearest fire.</param>
    /// <param name="isDeep">Tells if the knight is under the ground, where the wind is only a breath.</param>
    /// <param name="graves">The distance to the graveyard, where the crows sit.</param>
    public void Step(float elapsed, float time, float z, string? piece, float fire, bool isDeep, float graves)
    {
        _wind?.Step(time, z, isDeep ? 0.22f : 1);
        if (_burn is null && _effects.TryGetValue("burn", out var burn))
        {
            _burn = burn[0].CreateInstance();
            (_burn.IsLooped, _burn.Volume) = (true, 0);
            _burn.Play();
        }

        if (_burn is not null)
        {
            // follows softly, because the nearest fire can change at once
            var near = Land.Ease(9, 1.5f, fire) * 0.2f;
            _burn.Volume += (near - _burn.Volume) * (1 - MathF.Exp(-elapsed * 3));
        }

        _crow -= elapsed;
        if (_crow <= 0)
        {
            _crow = 14 + (_random.NextSingle() * 26);
            if (!isDeep)
            {
                Play("crow", 0.34f * Land.Ease(55, 12, graves), (_random.NextSingle() - 0.5f) * 1.2f, -0.1f);
            }
        }

        _music?.Step(elapsed, piece, piece is null ? 0 : s_volumes[piece]);
    }

    public void Play(string name, float volume, float pan = 0, float pitch = 0)
    {
        if (!_effects.TryGetValue(name, out var versions) || volume < 0.01f)
        {
            return;
        }

        // changes each sound a little, because the ear knows a repeat at once
        // leaves the bell alone, whose tone would sound out of tune
        var change = name == "bell" ? 0 : (_random.NextSingle() - 0.5f) * 0.16f;
        versions[_random.Next(versions.Count)].Play(MathHelper.Clamp(volume, 0, 1), MathHelper.Clamp(pitch + change, -1, 1), MathHelper.Clamp(pan, -1, 1));
    }

    public void Dispose()
    {
        _burn?.Dispose();
        _wind?.Dispose();
        _music?.Dispose();
        foreach (var effect in _effects.Values.SelectMany(versions => versions))
        {
            effect.Dispose();
        }
    }
}
