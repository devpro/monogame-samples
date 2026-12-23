using Microsoft.Xna.Framework;

namespace DungeonShooter;

/// <summary>
/// The orders of the player for one step. The move is from -1 to 1 on each axis, with a positive Y forward.
/// The turn is in radians: a positive X turns left, and a positive Y looks up.
/// </summary>
public readonly record struct Orders(Vector2 Move, Vector2 Turn, bool IsFiring, WeaponKind? Weapon = null, bool TakesNextWeapon = false);

public sealed class Player
{
    public const float EyeHeight = 1.7f;
    public const float Radius = 0.45f;
    public const float MaxHealth = 100;

    private const float Speed = 8;
    private const float MaxPitch = 1.35f;

    private readonly Dictionary<WeaponKind, int> _ammo = new() { [WeaponKind.Blaster] = 0 };

    public Vector2 Position { get; private set; }

    public Vector2 Velocity { get; private set; }

    public float Yaw { get; private set; }

    public float Pitch { get; private set; }

    public float Health { get; private set; } = MaxHealth;

    public WeaponKind Weapon { get; private set; }

    public bool HasKey { get; set; }

    public bool IsAlive => Health > 0;

    public Vector3 Eye => new(Position.X, EyeHeight, Position.Y);

    public Vector2 Forward => new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));

    public Vector3 Aim => new(Forward.X * MathF.Cos(Pitch), MathF.Sin(Pitch), Forward.Y * MathF.Cos(Pitch));

    /// <summary>
    /// Gets the shots left, or nothing for a weapon that never runs out.
    /// </summary>
    public int? Ammo => Weapon == WeaponKind.Blaster ? null : _ammo[Weapon];

    public bool Has(WeaponKind weapon)
    {
        return _ammo.ContainsKey(weapon);
    }

    /// <summary>
    /// Copies the player, so that a lost level starts again with the same weapons.
    /// </summary>
    public Player Copy()
    {
        var copy = new Player { Health = Health, Weapon = Weapon };
        foreach (var (weapon, ammo) in _ammo)
        {
            copy._ammo[weapon] = ammo;
        }

        return copy;
    }

    public void Enter(Vector2 position, float yaw)
    {
        (Position, Yaw, Pitch, Velocity, HasKey) = (position, yaw, 0, Vector2.Zero, false);
    }

    public void Move(Orders orders, Level level, IEnumerable<Barrel> barrels, float elapsed)
    {
        Yaw = MathHelper.WrapAngle(Yaw + orders.Turn.X);
        Pitch = MathHelper.Clamp(Pitch + orders.Turn.Y, -MaxPitch, MaxPitch);
        var move = orders.Move;
        if (move.LengthSquared() > 1)
        {
            move.Normalize();
        }

        var right = new Vector2(-Forward.Y, Forward.X);
        var target = ((Forward * move.Y) + (right * move.X)) * Speed;
        Velocity = Vector2.Lerp(Velocity, target, 1 - MathF.Exp(-12 * elapsed));
        var position = Position + (Velocity * elapsed);
        foreach (var barrel in barrels)
        {
            position = Level.PushAway(position, barrel.Position, Radius + Barrel.Radius);
        }

        Position = level.KeepOut(position, Radius);
    }

    public void Select(Orders orders)
    {
        if (orders.Weapon is { } weapon && Has(weapon))
        {
            Weapon = weapon;
        }
        else if (orders.TakesNextWeapon)
        {
            var owned = _ammo.Keys.Order().ToList();
            Weapon = owned[(owned.IndexOf(Weapon) + 1) % owned.Count];
        }
    }

    /// <summary>
    /// Uses one shot of the weapon. Goes back to the blaster when there is none left.
    /// </summary>
    public bool UseAmmo()
    {
        if (Weapon == WeaponKind.Blaster)
        {
            return true;
        }

        if (_ammo[Weapon] == 0)
        {
            Weapon = WeaponKind.Blaster;
            return false;
        }

        _ammo[Weapon]--;
        return true;
    }

    public void Suffer(float damage)
    {
        Health = MathF.Max(0, Health - damage);
    }

    /// <summary>
    /// Takes an object. Leaves it on the floor when it would be of no use.
    /// </summary>
    public bool Take(PickupKind kind)
    {
        switch (kind)
        {
            case PickupKind.Health when Health >= MaxHealth:
                return false;
            case PickupKind.Health:
                Health = MathF.Min(MaxHealth, Health + 25);
                return true;
            case PickupKind.Key:
                HasKey = true;
                return true;
            case PickupKind.Repeater:
                return TakeWeapon(WeaponKind.Repeater, 60);
            case PickupKind.Staff:
                return TakeWeapon(WeaponKind.Staff, 6);
            default:
                // counts both, because the second one must fill even when the first one is full
                var hasRepeaterAmmo = AddAmmo(WeaponKind.Repeater, 30);
                var hasStaffAmmo = AddAmmo(WeaponKind.Staff, 2);
                return hasRepeaterAmmo || hasStaffAmmo;
        }
    }

    private bool TakeWeapon(WeaponKind weapon, int ammo)
    {
        _ammo.TryAdd(weapon, 0);
        AddAmmo(weapon, ammo);
        Weapon = weapon;
        return true;
    }

    private bool AddAmmo(WeaponKind weapon, int count)
    {
        var max = DungeonShooter.Weapon.Get(weapon).MaxAmmo;
        if (!_ammo.TryGetValue(weapon, out var ammo) || ammo >= max)
        {
            return false;
        }

        _ammo[weapon] = Math.Min(max, ammo + count);
        return true;
    }
}
