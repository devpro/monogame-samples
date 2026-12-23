using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace DungeonShooter;

/// <summary>
/// Plays the sounds around the player: softer when they are far, and from the side where they are.
/// Stays silent on a machine without an audio device.
/// </summary>
public sealed class ShooterSounds : IDisposable
{
    private const float Reach = 30;

    private readonly Dictionary<string, SoundEffect> _sounds = [];
    private readonly SoundEffectInstance? _steps;

    public ShooterSounds(string folder)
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

    public void Update(Player player, float elapsed)
    {
        if (_steps is not null)
        {
            var volume = player.IsAlive ? MathHelper.Clamp(player.Velocity.Length() / 8, 0, 1) * 0.25f : 0;
            _steps.Volume = MathHelper.Lerp(_steps.Volume, volume, 1 - MathF.Exp(-12 * elapsed));
        }
    }

    public void Play(BattleEvent item, Player player)
    {
        var (name, volume, pitch) = item.Kind switch
        {
            BattleEventKind.Shot when player.Weapon == WeaponKind.Repeater => ("blaster_repeater", 0.3f, 0),
            BattleEventKind.Shot when player.Weapon == WeaponKind.Staff => ("blaster", 0.4f, -0.6f),
            BattleEventKind.Shot => ("blaster", 0.35f, 0f),
            BattleEventKind.MonsterAwake => ("enemy_attack", 0.25f, -0.8f),
            BattleEventKind.MonsterAttack => ("enemy_attack", 0.4f, item.Monster?.Kind == MonsterKind.King ? -0.7f : 0),
            BattleEventKind.MonsterHurt => ("enemy_hurt", 0.4f, 0),
            BattleEventKind.MonsterDeath => ("enemy_destroy", 0.4f, 0),
            BattleEventKind.Explosion => ("enemy_destroy", 0.7f, -0.9f),
            BattleEventKind.PlayerHurt => ("land", 0.8f, -0.4f),
            BattleEventKind.Pickup => ("weapon_change", 0.5f, 0.2f),
            BattleEventKind.DoorOpened => ("weapon_change", 0.6f, -0.6f),
            _ => (null, 0f, 0f)
        };
        if (name is null || !_sounds.TryGetValue(name, out var sound))
        {
            return;
        }

        var offset = new Vector2(item.Position.X, item.Position.Z) - player.Position;
        var distance = offset.Length();
        var right = new Vector2(-player.Forward.Y, player.Forward.X);
        var pan = distance < 1 ? 0 : Vector2.Dot(offset / distance, right) * 0.7f;
        sound.Play(volume * MathHelper.Clamp(1 - (distance / Reach), 0, 1), pitch, pan);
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
