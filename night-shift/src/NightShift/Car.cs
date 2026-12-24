using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// What a driver does. The throttle, the brake and the hand brake go from 0 to 1, and the steering from -1, left, to 1, right.
/// </summary>
public readonly record struct Pedals(float Throttle, float Brake, float Steering, bool IsHandBraking = false);

/// <summary>
/// The surface under a car.
/// </summary>
public enum Surface
{
    Road,
    Pavement
}

/// <summary>
/// Moves a car from the forces of its tyres. The weight goes to the front under braking and to the back under power,
/// and a tyre that pushes or brakes has less grip left to turn.
/// </summary>
public sealed class Car(CarSetup setup, Vector2 position, float heading)
{
    // is short, because a tyre reacts quickly and a long step would make it shake
    private const float LongestStep = 1 / 240f;

    private const float FrontBrakes = 0.63f;
    private const float WeightHeight = 0.5f;
    private const float RollingDrag = 0.014f;
    private const float EngineDrag = 0.065f;
    private const float ReverseSpeed = 9;
    private const float ShiftTime = 0.16f;
    private const float LargestAngle = 0.6f;

    // gives the cars that push with the rear wheels wider tyres there, without which the back overtakes the front
    private const float WideTyres = 1.07f;

    // describe a tyre that gives its best grip at an angle of 8 degrees, and forgives a little more
    private const float TyreStiffness = 14;
    private const float TyreShape = 1.38f;
    private const float BestAngle = 0.15f;

    private float _side;
    private float _acceleration;
    private float _shiftTime;

    public CarSetup Setup { get; set; } = setup;

    public Vector2 Position { get; set; } = position;

    /// <summary>
    /// Gets the yaw of the car. Zero looks at -Z, and a positive angle turns left, as the rotations of MonoGame do.
    /// </summary>
    public float Heading { get; private set; } = heading;

    /// <summary>
    /// Gets the speed ahead, in meters per second.
    /// </summary>
    public float Speed { get; private set; }

    /// <summary>
    /// Gets how fast the car turns to the right, in radians per second.
    /// </summary>
    public float TurnRate { get; private set; }

    public float Steering { get; private set; }

    /// <summary>
    /// Gets the angle of the front wheels, to draw them.
    /// </summary>
    public float WheelAngle { get; private set; }

    public int Gear { get; private set; }

    public float EngineSpeed { get; private set; } = 900;

    /// <summary>
    /// Gets how much the tyres slide, where 1 is the limit of the grip.
    /// </summary>
    public float Slip { get; private set; }

    public bool IsBraking { get; private set; }

    /// <summary>
    /// Gets or sets if the car helps: the wheels never lock nor spin, and it does not turn around by itself.
    /// </summary>
    public bool HasAids { get; set; } = true;

    public Surface Surface { get; set; }

    /// <summary>
    /// Gets or sets the part of the air that another car ahead takes away, from 0 to 1.
    /// </summary>
    public float Shelter { get; set; }

    public Vector2 Forward => GetForward(Heading);

    public Vector2 Right => new(-Forward.Y, Forward.X);

    public Vector2 Velocity
    {
        get => (Forward * Speed) + (Right * _side);
        set => (Speed, _side) = (Vector2.Dot(value, Forward), Vector2.Dot(value, Right));
    }

    /// <summary>
    /// Gets the acceleration ahead and to the right, to lean the body.
    /// </summary>
    public Vector2 Lean { get; private set; }

    /// <summary>
    /// Gets or sets the speed of the hardest hit since the last reading, for its sound.
    /// </summary>
    public float LastHit { get; set; }

    private float Grip => Setup.Grip * (Surface == Surface.Pavement ? 0.8f : 1);

    public static Vector2 GetForward(float heading)
    {
        return new Vector2(-MathF.Sin(heading), -MathF.Cos(heading));
    }

    public static float GetHeading(Vector2 direction)
    {
        return MathF.Atan2(-direction.X, -direction.Y);
    }

    /// <summary>
    /// Gets the widest useful angle of the front wheels. A larger one only wears the tyres, and a key has no half position.
    /// </summary>
    public float GetSteeringLimit()
    {
        var speed = MathF.Max(MathF.Abs(Speed), 1);
        return MathF.Min(LargestAngle, (CarSetup.Wheelbase * Grip * CarSetup.Gravity / (speed * speed)) + (BestAngle * 1.05f));
    }

    public void Update(Pedals pedals, float elapsed)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(elapsed / LongestStep));
        for (var i = 0; i < steps; i++)
        {
            Step(pedals, elapsed / steps);
        }
    }

    /// <summary>
    /// Puts the car somewhere, without any speed.
    /// </summary>
    public void Place(Vector2 position, float heading)
    {
        (Position, Heading) = (position, heading);
        (Speed, _side, TurnRate, _acceleration, Gear, Steering, Slip) = (0, 0, 0, 0, 0, 0, 0);
    }

    /// <summary>
    /// Turns the car a little, after a hit.
    /// </summary>
    public void Spin(float turnRate)
    {
        TurnRate += turnRate;
    }

    private void Step(Pedals pedals, float elapsed)
    {
        // turns the wheel at the pace of two hands, and brings it back faster
        var steering = MathHelper.Clamp(pedals.Steering, -1, 1);
        var isReturning = MathF.Abs(steering) < MathF.Abs(Steering) || steering * Steering < 0;
        Steering = MoveTo(Steering, steering, (isReturning ? 7 : 4.2f) * elapsed);
        var (throttle, brake) = (MathHelper.Clamp(pedals.Throttle, 0, 1), MathHelper.Clamp(pedals.Brake, 0, 1));
        // goes back with the brake, once the car stands
        var isReverse = brake > 0 && throttle == 0 && Speed < 0.4f;
        IsBraking = brake > 0 && !isReverse;
        Shift(throttle, elapsed);

        var weight = Setup.Mass * CarSetup.Gravity;
        var shift = Setup.Mass * _acceleration * WeightHeight / CarSetup.Wheelbase;
        var frontLoad = MathF.Max(weight * 0.1f, (weight * Setup.Spec.FrontShare) - shift);
        var rearLoad = MathF.Max(weight * 0.1f, (weight * (1 - Setup.Spec.FrontShare)) + shift);
        var (frontGrip, rearGrip) = (GetGrip(frontLoad, weight), GetGrip(rearLoad, weight) * (Setup.Spec.Drive == Drive.Front ? 1 : WideTyres));

        var (frontArm, rearArm) = (CarSetup.Wheelbase * (1 - Setup.Spec.FrontShare), CarSetup.Wheelbase * Setup.Spec.FrontShare);
        var pace = MathF.Max(MathF.Abs(Speed), 1.5f);
        var bodyAngle = MathF.Atan2(_side, pace);
        WheelAngle = Steering * GetSteeringLimit();
        if (HasAids && Speed > 5)
        {
            // steers a part of a slide by itself, as quick hands do
            WheelAngle = MathHelper.Clamp(WheelAngle + (bodyAngle * 0.55f), -LargestAngle, LargestAngle);
        }

        var frontAngle = MathF.Atan2(_side + (frontArm * TurnRate), pace) - (WheelAngle * MathF.Sign(Speed == 0 ? 1 : Speed));
        var rearAngle = MathF.Atan2(_side - (rearArm * TurnRate), pace);

        var push = isReverse ? (Speed > -ReverseSpeed ? -brake * weight * 0.3f : 0) : throttle * GetEngineForce(throttle);
        var frontShare = Setup.Spec.Drive switch { Drive.Front => 1, Drive.Rear => 0, _ => 0.4f };
        var stop = IsBraking ? -brake * Setup.BrakeForce * weight * MathF.Sign(Speed) : 0;
        var (frontPush, isFrontSliding) = Limit((push * frontShare) + (stop * FrontBrakes), frontGrip, frontAngle);
        // brakes less at the back with the aids, because the back of a car that turns must keep its grip
        var rearBrakes = (1 - FrontBrakes) * (HasAids ? 1 - (0.8f * MathHelper.Clamp(MathF.Abs(rearAngle) / BestAngle, 0, 1)) : 1);
        var (rearPush, isRearSliding) = Limit((push * (1 - frontShare)) + (stop * rearBrakes), rearGrip, rearAngle);
        if (pedals.IsHandBraking && MathF.Abs(Speed) > 0.5f)
        {
            (rearPush, isRearSliding) = (-rearGrip * 0.6f * MathF.Sign(Speed), true);
        }

        var frontTurn = GetSideForce(frontAngle, frontGrip, frontPush) * (isFrontSliding ? 0.55f : 1);
        var rearTurn = GetSideForce(rearAngle, rearGrip, rearPush) * (pedals.IsHandBraking ? 0.35f : isRearSliding ? 0.6f : 1);
        var air = CarSetup.Drag * (1 - (0.35f * Shelter)) * Speed * MathF.Abs(Speed);
        var rolling = weight * (RollingDrag + (throttle == 0 ? EngineDrag : 0) + (Surface == Surface.Pavement ? 0.09f : 0)) * MathHelper.Clamp(Speed, -1, 1);
        var ahead = (frontPush * MathF.Cos(WheelAngle)) + rearPush - (frontTurn * MathF.Sin(WheelAngle)) - air - rolling;
        var sideways = (frontTurn * MathF.Cos(WheelAngle)) + rearTurn + (frontPush * MathF.Sin(WheelAngle));

        var acceleration = ahead / Setup.Mass;
        var last = Speed;
        Speed += (acceleration + (_side * TurnRate)) * elapsed;
        _side += ((sideways / Setup.Mass) - (last * TurnRate)) * elapsed;
        TurnRate += ((frontArm * ((frontTurn * MathF.Cos(WheelAngle)) + (frontPush * MathF.Sin(WheelAngle)))) - (rearArm * rearTurn))
            / (Setup.Mass * 1.45f) * elapsed;
        if (IsBraking && last * Speed <= 0)
        {
            // stops for good, because the brakes hold the car but never push it back
            Speed = 0;
        }

        KeepStable(bodyAngle, elapsed);
        HoldAtLowSpeed(elapsed);
        // moves the weight in a fifth of a second, as the springs do
        _acceleration = MathHelper.Lerp(_acceleration, acceleration, 1 - MathF.Exp(-9 * elapsed));
        Lean = Vector2.Lerp(Lean, new Vector2(sideways / Setup.Mass, acceleration), 1 - MathF.Exp(-7 * elapsed));
        Slip = MathF.Max(isFrontSliding || isRearSliding ? 1.1f : 0, MathF.Max(MathF.Abs(frontAngle), MathF.Abs(rearAngle)) / BestAngle)
            * MathHelper.Clamp((Velocity.Length() - 3) / 5, 0, 1);
        Heading = MathHelper.WrapAngle(Heading - (TurnRate * elapsed));
        Position += Velocity * elapsed;
    }

    /// <summary>
    /// Gets the grip of two tyres. A tyre with twice the load does not have twice the grip, which is why a heavy nose pushes wide.
    /// </summary>
    private float GetGrip(float load, float weight)
    {
        return Grip * load * (1.06f - (0.12f * load / weight));
    }

    private static float GetSideForce(float angle, float grip, float push)
    {
        var left = MathF.Sqrt(MathF.Max(0.04f, 1 - (push * push / (grip * grip))));
        return -grip * left * MathF.Sin(TyreShape * MathF.Atan(TyreStiffness * angle));
    }

    /// <summary>
    /// Keeps the push of the tyres under their grip. The aids leave enough of it to turn, and without them the wheels slide.
    /// </summary>
    private (float Push, bool IsSliding) Limit(float push, float grip, float angle)
    {
        if (HasAids)
        {
            var used = MathHelper.Clamp(MathF.Abs(angle) / BestAngle, 0, 1);
            var limit = grip * MathHelper.Lerp(0.98f, 0.5f, used * used);
            return (MathHelper.Clamp(push, -limit, limit), false);
        }

        return MathF.Abs(push) > grip ? (MathF.Sign(push) * grip * 0.86f, true) : (push, false);
    }

    /// <summary>
    /// Slows a turn that goes faster than the road allows, before the car turns around.
    /// </summary>
    private void KeepStable(float bodyAngle, float elapsed)
    {
        if (!HasAids || Speed < 5)
        {
            return;
        }

        var limit = Grip * CarSetup.Gravity / Speed * 1.08f;
        var slide = MathF.Max(0, MathF.Abs(bodyAngle) - 0.1f);
        // brings the nose back to where the car goes
        var target = MathHelper.Clamp(TurnRate, -limit, limit) + (MathF.Sign(bodyAngle) * slide * 5);
        var strength = 6 + (60 * slide);
        TurnRate = MathHelper.Lerp(TurnRate, target, 1 - MathF.Exp(-strength * elapsed));
    }

    /// <summary>
    /// Lets the car roll where its wheels point when it is slow, because the angles of the tyres mean nothing there.
    /// </summary>
    private void HoldAtLowSpeed(float elapsed)
    {
        var share = 1 - MathHelper.Clamp((MathF.Abs(Speed) - 2) / 3, 0, 1);
        if (share <= 0)
        {
            return;
        }

        var turn = Speed * MathF.Tan(WheelAngle) / CarSetup.Wheelbase;
        var blend = share * (1 - MathF.Exp(-25 * elapsed));
        TurnRate = MathHelper.Lerp(TurnRate, turn, blend);
        _side = MathHelper.Lerp(_side, turn * CarSetup.Wheelbase * Setup.Spec.FrontShare, blend);
    }

    private float GetEngineForce(float throttle)
    {
        return _shiftTime > 0 ? 0 : Setup.GetForce(Gear, MathF.Max(EngineSpeed, Setup.Spec.Redline * 0.42f * throttle)) * (EngineSpeed < Setup.Spec.Redline * 1.02f ? 1 : 0);
    }

    private void Shift(float throttle, float elapsed)
    {
        _shiftTime -= elapsed;
        var redline = Setup.Spec.Redline;
        var ratio = MathF.Abs(Speed) / Setup.GearSpeeds[Gear];
        if (_shiftTime <= 0 && ratio > 0.965f && Gear < Setup.GearSpeeds.Count - 1 && throttle > 0)
        {
            Gear++;
            _shiftTime = ShiftTime;
        }
        else if (_shiftTime <= 0 && Gear > 0 && MathF.Abs(Speed) / Setup.GearSpeeds[Gear - 1] < (throttle > 0.5f ? 0.8f : 0.62f))
        {
            Gear--;
            _shiftTime = ShiftTime / 2;
        }

        // lets the engine turn faster than the wheels at the start, as a clutch does
        var idle = redline * (0.13f + (0.29f * throttle * MathHelper.Clamp(1 - (Speed / 9), 0, 1)));
        var target = MathF.Max(idle, MathF.Abs(Speed) / Setup.GearSpeeds[Gear] * redline);
        EngineSpeed = MathHelper.Lerp(EngineSpeed, target, 1 - MathF.Exp(-22 * elapsed));
    }

    private static float MoveTo(float value, float target, float step)
    {
        return value + MathHelper.Clamp(target - value, -step, step);
    }
}
