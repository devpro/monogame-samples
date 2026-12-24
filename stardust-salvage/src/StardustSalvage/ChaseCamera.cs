using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Follows the hero from behind, and comes over the shoulder to aim.
/// </summary>
public sealed class ChaseCamera
{
    private const float Distance = 7.6f;
    private const float AimDistance = 4.6f;
    private const float RestPitch = 0.27f;
    private const float LowPitch = -0.04f;
    private const float FreeTime = 1.4f;
    private const float AimPitch = 0.05f;
    private const float RaiseTime = 0.3f;

    private float _pitch = RestPitch;
    private float _sinceTurn = FreeTime;
    private float _near;
    private float _sinceAim = RaiseTime;
    private bool _wasAiming;
    private float _reach = Distance;
    private float _shake;
    private float _time;
    private Vector3 _focus;

    /// <summary>
    /// Gets the direction of the view on the ground. Zero looks at -Z.
    /// </summary>
    public float Yaw { get; private set; }

    public Vector3 Position { get; private set; }

    public Vector3 Forward => new(-MathF.Sin(Yaw) * MathF.Cos(_pitch), -MathF.Sin(_pitch), -MathF.Cos(Yaw) * MathF.Cos(_pitch));

    public Matrix View { get; private set; }

    public void Reset(Vector3 hero, float yaw)
    {
        (Yaw, _pitch, _focus, _reach, _near) = (yaw, RestPitch, hero + new Vector3(0, 1.5f, 0), Distance, 0);
        Place(0);
    }

    /// <summary>
    /// Shows a place from around, for the menu and the talks.
    /// </summary>
    public void Orbit(Vector3 place, float yaw, float pitch, float distance)
    {
        (Yaw, _pitch, _focus, _reach, _near) = (yaw, pitch, place, distance, 0);
        Place(0);
    }

    /// <summary>
    /// Shakes the view a little. It stays small and slow, because a hard shake hurts the eyes.
    /// </summary>
    public void Shake(float strength)
    {
        _shake = MathF.Min(0.22f, MathF.Max(_shake, strength));
    }

    public Vector2 ToGround(Vector2 move)
    {
        var forward = new Vector2(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        return (forward * move.Y) + (new Vector2(-forward.Y, forward.X) * move.X);
    }

    public void Update(Mission mission, Vector2 turn, bool isAiming, bool isFiring, bool hasStick, float elapsed)
    {
        var hero = mission.Hero;
        _time += elapsed;
        _shake *= MathF.Exp(-5 * elapsed);
        Yaw = MathHelper.WrapAngle(Yaw + turn.X);
        // looks higher while the player aims, so that an enemy in the air can be reached
        _pitch = MathHelper.Clamp(_pitch - turn.Y, MathHelper.Lerp(-0.45f, -0.85f, _near), 1.15f);
        _sinceTurn = turn.LengthSquared() > 0.0000001f ? 0 : _sinceTurn + elapsed;

        // follows a target softly with a game pad, and never in the free aim, where only the player turns the view
        if (hasStick && isFiring && !isAiming && mission.Aimed is { } target)
        {
            var way = target.Center - Position;
            Yaw = MathHelper.WrapAngle(Yaw + (MathHelper.WrapAngle(MathF.Atan2(-way.X, -way.Z) - Yaw) * (1 - MathF.Exp(-2 * elapsed))));
        }

        // raises the view when the aim starts, because it looks down at the ground in a run
        _sinceAim = isAiming && !_wasAiming ? 0 : _sinceAim + elapsed;
        _wasAiming = isAiming;
        if (isAiming && _sinceAim < RaiseTime && _sinceTurn > 0)
        {
            _pitch = MathHelper.Lerp(_pitch, AimPitch, 1 - MathF.Exp(-12 * elapsed));
        }

        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length() / Hero.Speed;
        if ((_sinceTurn > FreeTime || hero.Rail is not null) && speed > 0.2f && !isAiming && !isFiring)
        {
            var way = MathF.Atan2(-hero.Velocity.X, -hero.Velocity.Z);
            var side = MathHelper.WrapAngle(way - Yaw);
            // does not turn when the hero runs to the camera, because the view would spin
            var amount = hero.Rail is not null ? side * 2.4f : MathF.Sin(side) * 0.9f;
            Yaw = MathHelper.WrapAngle(Yaw + (amount * MathF.Min(1, speed) * elapsed));
            _pitch = MathHelper.Lerp(_pitch, RestPitch, 1 - MathF.Exp(-0.8f * elapsed));
        }

        // looks up by itself at a boss that flies, because it leaves the top of the screen
        if (!isAiming && _sinceTurn > FreeTime && mission.Boss is { IsAlive: true } boss && boss.Center.Y > hero.Position.Y + 5)
        {
            _pitch = MathHelper.Lerp(_pitch, LowPitch, 1 - MathF.Exp(-2 * elapsed));
        }

        _near = MathHelper.Lerp(_near, isAiming ? 1 : 0, 1 - MathF.Exp(-10 * elapsed));

        // follows a jump softly, because a view that goes up and down each time is tiring
        var focus = hero.Position + new Vector3(0, 1.5f, 0);
        var isFar = focus.Y < _focus.Y - 1.5f || focus.Y > _focus.Y + 3;
        var rise = hero.IsGrounded || isFar || hero.Rail is not null ? 8 : 2;
        _focus = new Vector3(
            MathHelper.Lerp(_focus.X, focus.X, 1 - MathF.Exp(-16 * elapsed)),
            MathHelper.Lerp(_focus.Y, focus.Y, 1 - MathF.Exp(-rise * elapsed)),
            MathHelper.Lerp(_focus.Z, focus.Z, 1 - MathF.Exp(-16 * elapsed)));

        // comes nearer at once when something is in the way, and goes back slowly
        var wanted = MathHelper.Lerp(Distance, AimDistance, _near);
        var free = MathF.Max(1.2f, mission.Zone.GetFreeWay(_focus + GetShoulder(), -Forward, wanted, 0.35f));
        // comes before a large enemy that hides the hero, softly because it moves
        var hidden = mission.Foes.Where(foe => foe is { IsAlive: true, Radius: > 1 }).Select(GetRoom).Append(wanted).Min();
        free = MathF.Min(free, MathHelper.Lerp(_reach, hidden, 1 - MathF.Exp(-6 * elapsed)));
        _reach = free < _reach ? free : MathHelper.Lerp(_reach, free, 1 - MathF.Exp(-4 * elapsed));
        Place(_shake);

        float GetRoom(Foe foe)
        {
            var way = foe.Center - _focus;
            var along = Vector3.Dot(way, -Forward);
            var isInTheWay = along > 0 && along < wanted + foe.Radius && (way + (Forward * along)).Length() < foe.Radius + 0.9f;
            return isInTheWay ? MathF.Max(2.6f, along - foe.Radius - 0.4f) : wanted;
        }
    }

    private Vector3 GetShoulder()
    {
        return new Vector3(MathF.Cos(Yaw), 0, -MathF.Sin(Yaw)) * (1.15f * _near);
    }

    private void Place(float shake)
    {
        var focus = _focus + GetShoulder() + (new Vector3(MathF.Sin(_time * 31), MathF.Sin(_time * 37), 0) * shake);
        Position = focus - (Forward * _reach);
        View = Matrix.CreateLookAt(Position, focus, Vector3.Up);
    }
}
