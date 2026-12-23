using Microsoft.Xna.Framework;

namespace CarRace;

/// <summary>
/// The controls of a car, each from -1 to 1. A positive steering turns right.
/// </summary>
public readonly record struct Controls(float Throttle, float Steering);

public sealed class Car(Color color, Vector2 position, float heading, float power = 1)
{
    public const float RoadSpeed = 46;
    public const float GrassSpeed = 14;

    private const float Acceleration = 20;
    private const float Braking = 45;
    private const float ReverseSpeed = 10;
    private const float TurnRate = 2.1f;
    private const float FastTurnRatio = 0.6f;
    private const float Grip = 5;

    public Color Color { get; } = color;

    public Vector2 Position { get; set; } = position;

    /// <summary>
    /// Gets the yaw of the car. Zero looks at -Z, and a positive angle turns left, as the rotations of MonoGame do.
    /// </summary>
    public float Heading { get; private set; } = heading;

    public Vector2 Velocity { get; set; }

    public float Steering { get; private set; }

    public Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));

    public Vector2 Right => new(-Forward.Y, Forward.X);

    public float Speed => Vector2.Dot(Velocity, Forward);

    /// <summary>
    /// Gets the sideways speed, when the car slides in a corner.
    /// </summary>
    public float Slide => MathF.Abs(Vector2.Dot(Velocity, Right));

    public static float GetHeading(Vector2 direction)
    {
        return MathF.Atan2(-direction.X, -direction.Y);
    }

    /// <summary>
    /// Gets the speed at which a full turn of the wheel just follows a curve, given as the inverse of its radius.
    /// </summary>
    public static float GetCornerSpeed(float curve)
    {
        return TurnRate / (curve + (TurnRate * (1 - FastTurnRatio) / RoadSpeed));
    }

    public void Update(Controls controls, bool isOnRoad, float elapsed)
    {
        Steering = MathHelper.Lerp(Steering, MathHelper.Clamp(controls.Steering, -1, 1), 1 - MathF.Exp(-10 * elapsed));
        // turns less when the car is slow, and the other way in reverse
        var turn = MathHelper.Clamp(Speed / 12, -1, 1) * MathHelper.Lerp(1, FastTurnRatio, MathHelper.Clamp(Speed / RoadSpeed, 0, 1));
        Heading = MathHelper.WrapAngle(Heading - (Steering * turn * TurnRate * elapsed));

        var speed = Speed;
        var slide = Vector2.Dot(Velocity, Right) * MathF.Exp(-Grip * elapsed);
        var throttle = MathHelper.Clamp(controls.Throttle, -1, 1);
        var limit = (isOnRoad ? RoadSpeed : GrassSpeed) * power;
        if (throttle < 0)
        {
            speed += throttle * (speed > 0 ? Braking : Acceleration) * elapsed;
        }
        else if (throttle > 0 && speed < limit)
        {
            speed = MathF.Min(limit, speed + (throttle * Acceleration * power * elapsed));
        }
        else if (throttle == 0)
        {
            speed *= MathF.Exp(-0.5f * elapsed);
        }

        if (speed > limit)
        {
            speed = MathHelper.Lerp(speed, limit, 1 - MathF.Exp(-3 * elapsed));
        }

        Velocity = (Forward * MathF.Max(speed, -ReverseSpeed)) + (Right * slide);
        Position += Velocity * elapsed;
    }
}
