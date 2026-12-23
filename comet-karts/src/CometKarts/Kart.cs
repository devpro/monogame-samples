using Microsoft.Xna.Framework;

namespace CometKarts;

/// <summary>
/// What a driver asks for in one step. A positive steering turns right.
/// </summary>
public readonly record struct Orders(float Throttle, float Steering, bool IsHopPressed = false, bool IsDriftHeld = false, bool IsItemPressed = false);

/// <summary>
/// One of the characters, and the small strengths of its kart.
/// </summary>
public sealed record Driver(string Name, string Description, string Model, Color Color, float Speed = 1, float Acceleration = 1, float Handling = 1)
{
    public static IReadOnlyList<Driver> All { get; } =
    [
        new("Sir Tumble", "Good at everything", "hero/Knight", new Color(178, 66, 62)),
        new("Fern", "Turns well", "hero/Rogue_Hooded", new Color(64, 142, 96), 0.985f, 1, 1.1f),
        new("Rattle", "Starts fast", "skeletons/Skeleton_Minion", new Color(196, 156, 74), 0.98f, 1.25f, 1.04f),
        new("Nettle", "Starts fast and turns well", "skeletons/Skeleton_Rogue", new Color(142, 74, 136), 0.975f, 1.12f, 1.08f),
        new("Boulder", "The fastest, but slow to start", "skeletons/Skeleton_Warrior", new Color(80, 104, 150), 1.025f, 0.82f, 0.95f),
        new("Cinder", "Fast in a straight line", "skeletons/Skeleton_Mage", new Color(90, 84, 104), 1.015f, 0.95f, 0.97f)
    ];
}

public sealed class Kart(Driver driver, Vector2 position, float heading)
{
    public const float TopSpeed = 31;
    public const float LandSpeed = 13;
    public const float BoostRatio = 1.32f;

    /// <summary>
    /// Gets the times of a drift that give a small, a good and a great boost.
    /// </summary>
    public static readonly float[] DriftTimes = [0.6f, 1.2f, 2];

    private static readonly float[] s_driftBoosts = [0.6f, 1.1f, 1.8f];

    private const float Acceleration = 17;
    private const float BoostAcceleration = 60;
    private const float Braking = 40;
    private const float ReverseSpeed = 9;
    private const float TurnRate = 1.9f;
    private const float FastTurnRatio = 0.62f;
    private const float Grip = 6.5f;
    private const float DriftGrip = 3.4f;
    private const float DriftSpeed = 10;
    private const float DriftStick = 0.15f;

    // turns from a wide curve to a tighter one than without a drift, as the wheel goes from one side to the other
    private const float DriftTurn = 0.95f;
    private const float DriftSteering = 0.7f;

    private const float HopSpeed = 3.4f;
    private const float Gravity = 24;
    private const float SpinDuration = 1.1f;

    public Driver Driver { get; } = driver;

    public Vector2 Position { get; set; } = position;

    /// <summary>
    /// Gets the yaw of the kart. Zero looks at -Z, and a positive angle turns left, as the rotations of MonoGame do.
    /// </summary>
    public float Heading { get; private set; } = heading;

    public Vector2 Velocity { get; set; }

    public float Height { get; private set; }

    public float VerticalSpeed { get; private set; }

    public bool IsAirborne { get; private set; }

    public float Steering { get; private set; }

    /// <summary>
    /// Gets the side of the drift: 1 to the right, -1 to the left, or 0 without a drift.
    /// </summary>
    public int Drift { get; private set; }

    public float DriftTime { get; private set; }

    /// <summary>
    /// Gets the boost that the drift gives when it ends, from 0 to 3.
    /// </summary>
    public int DriftLevel => Drift == 0 ? 0 : DriftTimes.Count(time => DriftTime >= time);

    public float BoostTime { get; private set; }

    public float SpinTime { get; private set; }

    public float ShieldTime { get; private set; }

    public float SlowTime { get; private set; }

    /// <summary>
    /// Gets or sets the part of the top speed that the kart may use, which keeps the race open.
    /// </summary>
    public float Pace { get; set; } = 1;

    public Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));

    public Vector2 Right => new(-Forward.Y, Forward.X);

    public float Speed => Vector2.Dot(Velocity, Forward);

    /// <summary>
    /// Gets the sideways speed, when the kart slides in a corner.
    /// </summary>
    public float Slide => MathF.Abs(Vector2.Dot(Velocity, Right));

    private float SafeTime { get; set; }

    private int HopSide { get; set; }

    public static float GetHeading(Vector2 direction)
    {
        return MathF.Atan2(-direction.X, -direction.Y);
    }

    /// <summary>
    /// Gets the speed at which a full turn of the wheel just follows a curve, given as the inverse of its radius.
    /// </summary>
    public static float GetCornerSpeed(float curve)
    {
        return TurnRate / (curve + (TurnRate * (1 - FastTurnRatio) / TopSpeed));
    }

    public void Update(Orders orders, Track track, float elapsed)
    {
        PassTime(elapsed);
        if (SpinTime > 0)
        {
            orders = default;
        }

        Steering = MathHelper.Lerp(Steering, MathHelper.Clamp(orders.Steering, -1, 1), 1 - MathF.Exp(-10 * elapsed));
        var isOnRoad = track.GetDistance(Position) < Track.HalfWidth + 0.5f;
        UpdateDrift(orders, isOnRoad, elapsed);
        Turn(elapsed);
        Move(orders, isOnRoad, track.World.Grip, elapsed);
        Fall(track, elapsed);
    }

    public void Boost(float time)
    {
        BoostTime = MathF.Max(BoostTime, time);
    }

    public void Shield(float time)
    {
        ShieldTime = time;
    }

    public void Slow(float time)
    {
        if (ShieldTime <= 0)
        {
            SlowTime = time;
        }
    }

    /// <summary>
    /// Makes the kart spin, unless a shield stops the blow or the last one is too recent.
    /// </summary>
    public bool Hit()
    {
        if (ShieldTime > 0)
        {
            (ShieldTime, SafeTime) = (0, 1);
            return false;
        }

        if (SafeTime > 0)
        {
            return false;
        }

        (SpinTime, SafeTime, BoostTime) = (SpinDuration, SpinDuration + 1.5f, 0);
        StopDrift();
        return true;
    }

    /// <summary>
    /// Stops the kart on the ground.
    /// </summary>
    public void Place(Track track)
    {
        Velocity = Vector2.Zero;
        Height = track.GetGround(Position);
        VerticalSpeed = 0;
        IsAirborne = false;
        StopDrift();
    }

    private void PassTime(float elapsed)
    {
        BoostTime = MathF.Max(0, BoostTime - elapsed);
        SpinTime = MathF.Max(0, SpinTime - elapsed);
        ShieldTime = MathF.Max(0, ShieldTime - elapsed);
        SlowTime = MathF.Max(0, SlowTime - elapsed);
        SafeTime = MathF.Max(0, SafeTime - elapsed);
    }

    private void UpdateDrift(Orders orders, bool isOnRoad, float elapsed)
    {
        if (orders.IsHopPressed && Drift == 0 && !IsAirborne)
        {
            HopSide = 0;
            // adds to the speed of the slope, because a hop on a descent would last twice as long
            VerticalSpeed += HopSpeed;
            IsAirborne = true;
        }

        if (Drift == 0)
        {
            // remembers the side of the stick in the air, because a player often lets it go before the kart lands
            HopSide = !orders.IsDriftHeld ? 0 : MathF.Abs(orders.Steering) > DriftStick ? MathF.Sign(orders.Steering) : HopSide;
            if (!IsAirborne && Speed > DriftSpeed)
            {
                (Drift, HopSide) = (HopSide, 0);
            }

            return;
        }

        if (Speed < DriftSpeed * 0.7f)
        {
            StopDrift();
        }
        else if (!orders.IsDriftHeld)
        {
            BoostFromDrift();
            StopDrift();
        }
        else if (orders.IsHopPressed)
        {
            // gives the boost and lets the drift go on, so that a long corner can give several
            BoostFromDrift();
            DriftTime = 0;
        }
        else if (isOnRoad)
        {
            // charges faster in a tight drift, which is harder to hold
            DriftTime += elapsed * (0.75f + (0.5f * MathF.Max(0, Steering * Drift)));
        }
    }

    private void BoostFromDrift()
    {
        Boost(DriftLevel > 0 ? s_driftBoosts[DriftLevel - 1] : 0);
    }

    private void StopDrift()
    {
        (Drift, DriftTime) = (0, 0);
    }

    private void Turn(float elapsed)
    {
        // turns less when the kart is slow, and the other way in reverse
        var turn = MathHelper.Clamp(Speed / 10, -1, 1) * MathHelper.Lerp(1, FastTurnRatio, MathHelper.Clamp(Speed / TopSpeed, 0, 1));
        var steering = Drift == 0 ? Steering : Drift * (DriftTurn + (DriftSteering * Steering * Drift));
        var air = IsAirborne ? 0.5f : 1;
        Heading = MathHelper.WrapAngle(Heading - (steering * turn * air * TurnRate * Driver.Handling * elapsed));
    }

    private void Move(Orders orders, bool isOnRoad, float worldGrip, float elapsed)
    {
        var speed = Speed;
        var grip = IsAirborne ? 0.4f : (Drift == 0 ? Grip : DriftGrip) * worldGrip;
        var slide = Vector2.Dot(Velocity, Right) * MathF.Exp(-grip * elapsed);
        if (Drift != 0 && speed > 0)
        {
            // keeps the speed around the corner, because a drift that slows down is never worth it
            speed = MathF.Sqrt(MathF.Max(speed * speed, Velocity.LengthSquared() - (slide * slide)));
        }

        var throttle = MathHelper.Clamp(orders.Throttle, -1, 1);
        var isBoosted = BoostTime > 0;
        // lets a boost cross the grass, which rewards a shortcut
        var limit = (isOnRoad || isBoosted ? TopSpeed : LandSpeed) * Driver.Speed * Pace * (isBoosted ? BoostRatio : 1) * (SlowTime > 0 ? 0.55f : 1);
        if (IsAirborne)
        {
            // keeps its speed, because the wheels turn in the air
        }
        else if (SpinTime > 0)
        {
            speed *= MathF.Exp(-2.4f * elapsed);
        }
        else if (isBoosted && speed < limit && throttle >= 0)
        {
            speed = MathF.Min(limit, speed + (BoostAcceleration * elapsed));
        }
        else if (throttle < 0)
        {
            speed += throttle * (speed > 0 ? Braking : Acceleration) * elapsed;
        }
        else if (throttle > 0 && speed < limit)
        {
            speed = MathF.Min(limit, speed + (throttle * Acceleration * Driver.Acceleration * elapsed));
        }
        else if (throttle == 0)
        {
            speed *= MathF.Exp(-0.6f * elapsed);
        }

        if (speed > limit && !IsAirborne)
        {
            speed = MathHelper.Lerp(speed, limit, 1 - MathF.Exp(-2.5f * elapsed));
        }

        Velocity = (Forward * MathF.Max(speed, -ReverseSpeed)) + (Right * slide);
        Position += Velocity * elapsed;
    }

    /// <summary>
    /// Follows the ground, and leaves it when it falls away faster than the kart: a crest gives a jump.
    /// </summary>
    private void Fall(Track track, float elapsed)
    {
        var ground = track.GetGround(Position);
        if (IsAirborne)
        {
            var before = VerticalSpeed;
            VerticalSpeed -= Gravity * elapsed;
            Height += (before + VerticalSpeed) / 2 * elapsed;
            if (Height <= ground)
            {
                // follows the slope at once, because a landing without its speed throws the kart in the air again
                var slope = (ground - track.GetGround(Position - (Velocity * elapsed))) / elapsed;
                (Height, VerticalSpeed, IsAirborne) = (ground, MathHelper.Clamp(slope, -20, 9), false);
            }

            return;
        }

        var climb = (ground - Height) / elapsed;
        if (climb < VerticalSpeed - (Gravity * elapsed) - 1.8f)
        {
            IsAirborne = true;
            Height += VerticalSpeed * elapsed;
            return;
        }

        VerticalSpeed = MathHelper.Clamp(climb, -20, 9);
        Height = ground;
    }
}
