using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace Rogue3D;

/// <summary>
/// Plays the music, the noises of the place and the sounds of the fights. Stays silent on a machine without an audio device.
/// </summary>
public sealed class RogueSounds : IDisposable
{
    private const float FireReach = 6;

    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly List<SoundEffectInstance> _loops = [];
    private readonly RogueMusic? _music;
    private readonly SoundEffectInstance? _steps;
    private readonly SoundEffectInstance? _wind;
    private readonly SoundEffectInstance? _drops;
    private readonly SoundEffectInstance? _fire;
    private float _fight;
    private int _count;

    public RogueSounds(string folder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(folder, "*.wav"))
            {
                _sounds[Path.GetFileNameWithoutExtension(path)] = SoundEffect.FromFile(path);
            }

            Add("warning", Score.PlayWarning());
            Add("arrival", Score.PlayChime(0.22f, 57, 64, 69));
            Add("level", Score.PlayChime(0.09f, 62, 66, 69, 74));
            Add("victory", Score.PlayChime(0.16f, 62, 69, 74, 78, 81, 86));
            Add("bell", Score.PlayChime(0.5f, 38, 37));
            Add("wind", Score.PlayWind());
            Add("drops", Score.PlayDrops());
            Add("fire", Score.PlayFire());
            _steps = StartLoop("walking");
            _wind = StartLoop("wind");
            _drops = StartLoop("drops");
            _fire = StartLoop("fire");
            _music = new RogueMusic();
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Gets how far to the side a sound is, from -1 on the left to 1 on the right. The camera never turns, so that the right is always X.
    /// </summary>
    public static float GetPan(Vector2 source, Vector2 ear)
    {
        // keeps a part of the sound in both ears, because a sound in only one of them is unpleasant
        return MathHelper.Clamp((source.X - ear.X) / 10, -0.6f, 0.6f);
    }

    /// <summary>
    /// Gets how strong a sound is at a distance, from 0 to 1.
    /// </summary>
    public static float GetNearness(Vector2 source, Vector2 ear)
    {
        return 1 / (1 + (Vector2.Distance(source, ear) * 0.08f));
    }

    /// <summary>
    /// Changes the music, the steps and the noises of the place softly.
    /// </summary>
    /// <param name="torches">The tiles that have a flame.</param>
    public void Update(RogueWorld world, IReadOnlyList<Point> torches, bool isMenu, float elapsed)
    {
        var hero = world.Hero;
        var isPlaying = !isMenu && world.Status == GameStatus.Playing;
        var isBossFight = isPlaying && world.Boss is { IsAwake: true };
        var isFight = isPlaying && world.IsFighting;
        // lets a fight end slowly, because the next monster is often near
        _fight = MathHelper.Lerp(_fight, isFight ? 1 : 0, 1 - MathF.Exp((isFight ? -3 : -0.5f) * elapsed));
        // keeps the piece of the boss during a pause
        var isBossPiece = world is { Status: GameStatus.Playing, Boss.IsAwake: true };
        _music?.Update(Score.GetPiece(world.Depth, isBossPiece), isBossFight ? 1 : _fight, isPlaying ? 1 : isMenu ? 0.6f : 0.2f, elapsed);

        Fade(_steps, isPlaying && hero is { IsMoving: true, State: CreatureState.Ready } ? 0.2f : 0, 14, elapsed);
        var share = isMenu ? 0.5f : 1;
        var wind = world.Place.Ground switch { Ground.Snow => 0.3f, Ground.Graveyard => 0.16f, Ground.Wood => 0.12f, _ => 0 };
        Fade(_wind, wind * share, 1.5f, elapsed);
        Fade(_drops, world.Place.IsOutside ? 0 : (world.Place.IsCave ? 0.22f : 0.1f) * share, 1.5f, elapsed);

        var fire = torches.Count == 0 ? 0 : 1 - (torches.Min(torch => Vector2.Distance(torch.ToVector2(), hero.Position)) / FireReach);
        Fade(_fire, 0.12f * MathF.Max(0, fire) * share, 4, elapsed);
    }

    public void PlayArrival()
    {
        Play("arrival", 0.3f, 0, 0);
    }

    public void PlayMenuMove()
    {
        Play("land", 0.18f, 0.8f, 0);
    }

    public void PlayMenuChoice()
    {
        Play("weapon_change", 0.25f, 0.2f, 0);
    }

    public void Play(WorldEvent item, Vector2 ear)
    {
        var isHeroHit = item.Target?.Kind == CreatureKind.Hero;
        var (name, volume, pitch) = item.Kind switch
        {
            WorldEventKind.Slash => ("jump", 0.2f, 0.4f),
            WorldEventKind.Spin => ("jump", 0.3f, -0.5f),
            WorldEventKind.Dash => ("jump", 0.18f, 0.9f),
            WorldEventKind.Prepare when item.Actor.IsBoss => ("warning", 0.4f, -0.6f),
            WorldEventKind.Prepare => ("warning", 0.25f, item.Actor.Kind == CreatureKind.Warrior ? -0.3f : item.Actor.Kind == CreatureKind.Archer ? 0.5f : 0.1f),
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
            WorldEventKind.LevelUp => ("level", 0.45f, 0),
            _ => (null, 0f, 0f)
        };
        if (name is null)
        {
            return;
        }

        // changes the pitch a little each time, because the same blow again and again tires the ear
        var shift = 0.07f * MathF.Sin(_count++ * 2.4f);
        var source = (item.Target ?? item.Actor).Position;
        Play(name, volume * GetNearness(source, ear), MathHelper.Clamp(pitch + shift, -1, 1), GetPan(source, ear));
        if (item.Kind == WorldEventKind.BossAwake || (item.Kind == WorldEventKind.Death && isHeroHit))
        {
            Play("bell", 0.45f, 0, 0);
        }
        else if (item.Kind == WorldEventKind.BossDeath)
        {
            PlayVictory();
        }
    }

    public void PlayVictory()
    {
        Play("victory", 0.45f, 0, 0);
    }

    public void Dispose()
    {
        _music?.Dispose();
        foreach (var loop in _loops)
        {
            loop.Dispose();
        }

        foreach (var sound in _sounds.Values)
        {
            sound.Dispose();
        }

        _loops.Clear();
        _sounds.Clear();
    }

    private static void Fade(SoundEffectInstance? loop, float target, float speed, float elapsed)
    {
        if (loop is { IsDisposed: false })
        {
            loop.Volume = MathHelper.Lerp(loop.Volume, target, 1 - MathF.Exp(-speed * elapsed));
        }
    }

    private void Play(string name, float volume, float pitch, float pan)
    {
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, pan);
        }
    }

    private void Add(string name, float[] sound)
    {
        _sounds[name] = new SoundEffect(Score.ToBytes(sound), Score.Rate, AudioChannels.Mono);
    }

    private SoundEffectInstance StartLoop(string name)
    {
        var loop = _sounds[name].CreateInstance();
        (loop.IsLooped, loop.Volume) = (true, 0);
        loop.Play();
        _loops.Add(loop);
        return loop;
    }
}
