using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace PlanetHopper;

/// <summary>
/// Plays the sounds of the hero and the coins. Stays silent on a machine without an audio device.
/// </summary>
public sealed class HopperSounds : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly SoundEffectInstance? _steps;
    private float _coinPitch;

    public HopperSounds(string folder)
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

    /// <summary>
    /// Stops the steps, which would go on while a menu is open.
    /// </summary>
    public void StopSteps()
    {
        if (_steps is not null)
        {
            _steps.Volume = 0;
        }
    }

    public void Update(Hero hero, float elapsed)
    {
        _coinPitch = MathF.Max(0, _coinPitch - (elapsed * 0.5f));
        if (_steps is not null)
        {
            var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length() / Hero.Speed;
            _steps.Volume = MathHelper.Lerp(_steps.Volume, hero.IsGrounded ? speed * 0.3f : 0, 1 - MathF.Exp(-14 * elapsed));
        }
    }

    public void Play(AdventureEventKind kind)
    {
        switch (kind)
        {
            case AdventureEventKind.Coin:
                // goes up with each coin of a group, which makes them pleasant to collect
                Play("coin", 0.35f, _coinPitch);
                _coinPitch = MathF.Min(0.8f, _coinPitch + 0.08f);
                break;
            case AdventureEventKind.Jump:
                Play("jump", 0.35f, 0);
                break;
            case AdventureEventKind.JellyBounce:
                Play("jump", 0.45f, -0.6f);
                break;
            case AdventureEventKind.Land:
                Play("land", 0.35f, 0);
                break;
            case AdventureEventKind.Spin:
                Play("jump", 0.25f, -0.5f);
                break;
            case AdventureEventKind.CrateBroken:
                Play("break", 0.5f, 0);
                break;
            case AdventureEventKind.Bubble:
                Play("jump", 0.18f, 0.7f);
                break;
            case AdventureEventKind.Trapped:
                Play("coin", 0.25f, -0.6f);
                break;
            case AdventureEventKind.Hit:
                Play("land", 0.5f, 0.2f);
                break;
            case AdventureEventKind.CreatureDefeated:
                Play("break", 0.3f, 0.5f);
                break;
            case AdventureEventKind.Spore:
                Play("jump", 0.2f, -0.8f);
                break;
            case AdventureEventKind.MinionDefeated:
                Play("break", 0.3f, 0.5f);
                break;
            case AdventureEventKind.BossAwake:
                Play("fall", 0.4f, -0.8f);
                break;
            case AdventureEventKind.Stomp:
                Play("land", 0.8f, -0.9f);
                break;
            case AdventureEventKind.BossHit:
                Play("break", 0.5f, -0.3f);
                break;
            case AdventureEventKind.BossCalmed:
                Play("coin", 0.5f, -0.4f);
                break;
            case AdventureEventKind.Drone:
                Play("jump", 0.22f, 0.3f);
                break;
            case AdventureEventKind.Bought:
                Play("coin", 0.4f, -0.2f);
                break;
            case AdventureEventKind.LevelUp:
                Play("coin", 0.4f, 0.9f);
                break;
            case AdventureEventKind.Swim:
                Play("jump", 0.16f, -0.7f);
                break;
            case AdventureEventKind.Splash:
                Play("land", 0.4f, -0.4f);
                break;
            case AdventureEventKind.Geyser:
                Play("jump", 0.5f, -0.9f);
                break;
            case AdventureEventKind.MoonSwap:
                // comes with each jump, so it is hardly louder than the steps
                Play("coin", 0.08f, -0.8f);
                break;
            case AdventureEventKind.SnowballBroken:
                Play("break", 0.35f, 0.2f);
                break;
            case AdventureEventKind.CrystalBroken:
                Play("break", 0.5f, 0.7f);
                break;
            case AdventureEventKind.Bell:
                Play("coin", 0.5f, -0.9f);
                break;
            case AdventureEventKind.GateOpen:
                Play("land", 0.5f, -0.8f);
                break;
            case AdventureEventKind.Blocked:
                Play("land", 0.3f, 0.7f);
                break;
            case AdventureEventKind.Roll:
            case AdventureEventKind.Dive:
            case AdventureEventKind.Throw:
                Play("jump", 0.22f, -0.6f);
                break;
            case AdventureEventKind.Charge:
                Play("fall", 0.3f, -0.5f);
                break;
            case AdventureEventKind.Returned:
                Play("land", 0.45f, 0.4f);
                break;
            case AdventureEventKind.FloodCalled:
            case AdventureEventKind.Inhale:
                Play("fall", 0.35f, -1);
                break;
            case AdventureEventKind.Swallowed:
                Play("coin", 0.4f, -0.7f);
                break;
            case AdventureEventKind.Hurt:
                Play("land", 0.6f, -0.5f);
                break;
            case AdventureEventKind.Healed:
                Play("coin", 0.35f, 1);
                break;
            case AdventureEventKind.Fainted:
            case AdventureEventKind.Fall:
                Play("fall", 0.4f, 0);
                break;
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

    private void Play(string name, float volume, float pitch)
    {
        if (_sounds.TryGetValue(name, out var sound))
        {
            sound.Play(volume, pitch, 0);
        }
    }
}
