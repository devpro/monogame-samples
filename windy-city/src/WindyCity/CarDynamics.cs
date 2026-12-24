using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Chooses how a car behaves.
/// </summary>
public enum Handling
{
    /// <summary>
    /// Keeps the car stable, and drifts by itself after a press of the hand brake.
    /// </summary>
    Easy,

    /// <summary>
    /// Uses the real forces, with brakes that do not lock, a softer throttle and a hand against a spin.
    /// </summary>
    Sport,

    /// <summary>
    /// Uses the real forces, without any help.
    /// </summary>
    Real
}

/// <summary>
/// Moves the car from the forces of its tyres alone: its wheels lock and spin, its weight swings on the springs, and a slide starts and ends by itself.
/// </summary>
public sealed partial class Car
{
    // is the part of the braking on the front wheels, which carry most of the weight then
    private const float FrontBrakeShare = 0.7f;
    private const float Track = 1.55f;

    // is the mass that the two wheels of an axle feel like when their turning changes
    private const float WheelMass = 22;
    private const float EngineInertia = 0.1f;
    private const float LargestSteering = 0.8f;

    // are the grips that full braking adds, because a player expects a race car to stop at once
    private const float SportBrakes = 0.42f;
    private const float RealBrakes = 0.24f;

    // are the parts of the grip that the rear brakes may use, because a back that brakes at its limit has nothing left to follow the nose
    private const float SportRearBrakes = 0.68f;
    private const float RealRearBrakes = 0.6f;

    private const float BrakeHold = 0.45f;

    // describe how fast the body leans on its springs, and how fast it comes to rest
    private const float SpringPace = 10.5f;
    private const float Damping = 0.5f;

    private Vector2 _leanSpeed;
    private float _throttle;
    private float _brake;
    private float _frontPush;
    private float _rearPush;

    /// <summary>
    /// Gets or sets how the car behaves.
    /// </summary>
    public Handling Handling { get; set; }

    /// <summary>
    /// Gets the speed of the tread of the front wheels, which is zero when they are locked.
    /// </summary>
    public float FrontSpin { get; private set; }

    public float RearSpin { get; private set; }

    /// <summary>
    /// Gets how much the front tyres slide, where 1 is the best grip.
    /// </summary>
    public float FrontSlide { get; private set; }

    public float RearSlide { get; private set; }

    private void StepTyres(Pedals pedals, float elapsed)
    {
        var isSport = Handling == Handling.Sport;
        var (throttle, brake) = (MathHelper.Clamp(pedals.Throttle, 0, 1), MathHelper.Clamp(pedals.Brake, 0, 1));
        var isReverse = IsReversing(throttle, brake, elapsed) && !pedals.IsHandBraking;
        (throttle, brake) = StopRollingBack(throttle, brake);
        IsBraking = brake > 0 && !isReverse;
        // moves the pedals at the pace of a foot, because a key is only up or down
        _throttle = MoveTo(_throttle, throttle, (throttle > _throttle ? 5 : 12) * elapsed);
        _brake = MoveTo(_brake, IsBraking ? brake : 0, (brake > _brake ? 30 : 25) * elapsed);
        Shift(throttle, elapsed, MathF.Abs(Setup.Drive == Drive.Front ? FrontSpin : RearSpin));
        var bodyAngle = Speed > 2 ? MathF.Atan2(_side, Speed) : 0;
        Steer(pedals.Steering, bodyAngle, elapsed);

        // puts the weight where the springs carry it now, a moment after the pedals
        var weight = Setup.Mass * CarSpec.Gravity;
        // keeps weight on the back under braking, as a low car on stiff springs does, or the grip added below would lift it
        var shift = Setup.Mass * Lean.Y * WeightHeight / CarSpec.Wheelbase * (1 - (BrakeHold * _brake));
        var frontLoad = MathF.Max(weight * 0.08f, (weight * Setup.FrontShare) - shift);
        var rearLoad = MathF.Max(weight * 0.08f, (weight * (1 - Setup.FrontShare)) + shift);
        var roll = Setup.Mass * MathF.Abs(Lean.X) * WeightHeight / Track;
        var frontGrip = GetGrip(frontLoad, weight) * GetRollShare(roll * 0.56f / frontLoad);
        var rearGrip = GetGrip(rearLoad, weight) * GetRollShare(roll * 0.44f / rearLoad) * (Setup.Drive == Drive.Front ? 1 : WideTyres);

        var bite = 1 + ((isSport ? SportBrakes : RealBrakes) * _brake);
        (frontGrip, rearGrip) = (frontGrip * bite, rearGrip * bite);

        var engine = isReverse
            // stays under the grip of the driven wheels, because the back is light in reverse, or the wheels would only spin
            ? -brake * MathF.Min(GetReverseForce(weight), Setup.Drive switch { Drive.Front => frontGrip, Drive.Rear => rearGrip, _ => frontGrip + rearGrip } * 0.92f)
            : (MathF.Pow(_throttle, 1.3f) * GetEngineForce(_throttle)) - ((1 - _throttle) * EngineDrag * weight * MathHelper.Clamp(Speed / 4, -1, 1));
        if (isSport)
        {
            // lets the driven wheels spin more in a slide, because only the power of the engine holds one
            var spin = 1.8f + (26 * MathF.Max(0, MathF.Abs(bodyAngle) - 0.06f));
            engine *= engine > 0 ? MathHelper.Clamp((spin - MathF.Max(_frontPush, _rearPush)) / 1.2f, 0, 1) : 1;
        }

        var frontShare = Setup.Drive switch { Drive.Front => 1, Drive.Rear => 0, _ => 0.4f };
        // opens the clutch with the hand brake, or the engine would push against it
        var rearEngine = pedals.IsHandBraking ? 0 : engine * (1 - frontShare);
        var stop = _brake * Setup.BrakeForce * weight * (isSport ? 1.6f : 1.3f);
        // looks at the way aside only, because a wheel that brakes slides a little too
        var rearAside = MathF.Abs(_side - (CarSpec.Wheelbase * Setup.FrontShare * TurnRate)) / MathF.Max(5, MathF.Abs(Speed)) / Tyre.BestAngle;
        var frontStop = isSport ? MathF.Min(stop * FrontBrakeShare, frontGrip * 1.04f) * GetRelease(_frontPush) : stop * FrontBrakeShare;
        var rearStop = (MathF.Min(stop * (1 - FrontBrakeShare), rearGrip * (isSport ? SportRearBrakes : RealRearBrakes)) * (isSport ? GetRelease(_rearPush) * (1 - (0.85f * MathHelper.Clamp((rearAside - 0.2f) / 0.5f, 0, 1))) : 1)) + (pedals.IsHandBraking ? weight * 0.95f : 0);
        var turns = Setup.Redline * MathF.Tau / 60 / Setup.GearSpeeds[Gear];
        var engineMass = _shiftTime > 0 ? 0 : EngineInertia * turns * turns * (isSport ? 1 - (0.7f * _brake) : 1);

        var (frontArm, rearArm) = (CarSpec.Wheelbase * (1 - Setup.FrontShare), CarSpec.Wheelbase * Setup.FrontShare);
        var (cos, sin) = (MathF.Cos(WheelAngle), MathF.Sin(WheelAngle));
        var frontSide = _side + (frontArm * TurnRate);
        var front = TurnWheels(
            FrontSpin, (Speed * cos) + (frontSide * sin), (frontSide * cos) - (Speed * sin), frontGrip, engine * frontShare, frontStop, WheelMass + (engineMass * frontShare), elapsed);
        var rear = TurnWheels(
            RearSpin, Speed, _side - (rearArm * TurnRate), rearGrip, rearEngine, rearStop, WheelMass + (pedals.IsHandBraking ? 0 : engineMass * (1 - frontShare)), elapsed);
        (FrontSpin, RearSpin, FrontSlide, RearSlide) = (front.Spin, rear.Spin, front.Slide, rear.Slide);
        _frontPush = MathF.Abs(front.Spin - Speed) / MathF.Max(5, MathF.Max(MathF.Abs(front.Spin), MathF.Abs(Speed))) / Tyre.BestSpin;
        _rearPush = MathF.Abs(rear.Spin - Speed) / MathF.Max(5, MathF.Max(MathF.Abs(rear.Spin), MathF.Abs(Speed))) / Tyre.BestSpin;

        var frontTurn = (front.Ahead * sin) + (front.Right * cos);
        var air = CarSpec.Drag * Speed * MathF.Abs(Speed);
        var rolling = weight * RollingDrag * MathHelper.Clamp(Speed, -1, 1);
        var ahead = ((front.Ahead * cos) - (front.Right * sin) + rear.Ahead - air - rolling) / Setup.Mass;
        var sideways = (frontTurn + rear.Right) / Setup.Mass;
        var last = Speed;
        Speed += (ahead + (_side * TurnRate)) * elapsed;
        _side += (sideways - (last * TurnRate)) * elapsed;
        TurnRate += ((frontArm * frontTurn) - (rearArm * rear.Right)) / (Setup.Mass * YawShare) * elapsed;
        if (isSport)
        {
            HoldBack(bodyAngle, ((sideways * Speed) - (ahead * _side)) / MathF.Max(Velocity.LengthSquared(), 25), pedals.IsHandBraking, elapsed);
            if (!pedals.IsHandBraking)
            {
                TurnAsSteered(_brake, elapsed);
            }
        }

        if ((IsBraking || pedals.IsHandBraking) && (last * Speed <= 0 || MathF.Abs(Speed) < 0.2f) && MathF.Abs(_side) < 0.5f)
        {
            // stops for good, because brakes hold a car but never push it back
            (Speed, FrontSpin, RearSpin) = (0, 0, 0);
        }

        if (!pedals.IsHandBraking && RearSlide < 2)
        {
            HoldAtLowSpeed(elapsed);
        }

        // swings the body past its end and back, as real springs do
        _leanSpeed += (((new Vector2(sideways, ahead) - Lean) * SpringPace * SpringPace) - (_leanSpeed * 2 * Damping * SpringPace)) * elapsed;
        Lean += _leanSpeed * elapsed;
        Slip = MathF.Max(FrontSlide, RearSlide) * MathHelper.Clamp((MathF.Max(Velocity.Length(), RearSpin) - 3) / 5, 0, 1);
        Heading = MathHelper.WrapAngle(Heading - (TurnRate * elapsed));
        Position += Velocity * elapsed;
    }

    /// <summary>
    /// Turns the front wheels. The tyres pull them to the way of the car, which is how a slide is caught when the hands let go.
    /// </summary>
    private void Steer(float steering, float bodyAngle, float elapsed)
    {
        steering = MathHelper.Clamp(steering, -1, 1);
        var isReturning = MathF.Abs(steering) < MathF.Abs(Steering) || steering * Steering < 0;
        Steering = MoveTo(Steering, steering, (isReturning ? 8 : 5) * elapsed);
        var speed = MathF.Max(MathF.Abs(Speed), 1);
        // stops near the best angle of the tyres in a steady corner, because more steering only pushes the nose wide
        var limit = MathF.Min(LargestAngle, (CarSpec.Wheelbase * Grip * CarSpec.Gravity / (speed * speed)) + (Tyre.BestAngle * 0.7f));
        var isSport = Handling == Handling.Sport;
        var slide = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((MathF.Abs(bodyAngle) - 0.06f) / 0.16f, 0, 1));
        var help = MathHelper.Lerp(0.45f, isSport ? 0.95f : 0.9f, slide);
        var angle = MathHelper.Clamp((Steering * limit) + (bodyAngle * help), -LargestSteering, LargestSteering);
        WheelAngle = MathHelper.Lerp(WheelAngle, angle, 1 - MathF.Exp(-28 * elapsed));
    }

    /// <summary>
    /// Changes the turning of the wheels from the engine, the brakes and the road, and gives the force of the tyres.
    /// </summary>
    private static (float Spin, float Ahead, float Right, float Slide) TurnWheels(
        float spin, float along, float across, float grip, float engine, float stop, float mass, float elapsed)
    {
        const float probe = 0.05f;
        var before = Tyre.GetForce(along, across, spin, grip).Ahead;
        // looks at the change of the force too, because the road holds a wheel so firmly that a plain step would make it shake
        var firmness = MathF.Max(0, (Tyre.GetForce(along, across, spin + probe, grip).Ahead - before) / probe);
        var inertia = mass + (elapsed * firmness);
        spin += (engine - before) / inertia * elapsed;
        spin = MoveTo(spin, 0, stop / inertia * elapsed);
        var (ahead, right, slide) = Tyre.GetForce(along, across, spin, grip);
        return (spin, ahead, right, slide);
    }

    /// <summary>
    /// Opens the brake before the wheel locks, so that the car still steers.
    /// </summary>
    private static float GetRelease(float push)
    {
        return MathHelper.Clamp((1.15f - push) / 0.35f, 0, 1);
    }

    /// <summary>
    /// Gets what is left of the grip when the weight leans on the two outer wheels.
    /// </summary>
    private static float GetRollShare(float moved)
    {
        return 1 - (0.16f * MathF.Min(1, moved * moved));
    }

    /// <summary>
    /// Slows the turn when the back is about to pass the front. It leaves the turn that follows the corner, so that the slide goes on.
    /// </summary>
    /// <param name="pathRate">How fast the way of the car turns to the right.</param>
    private void HoldBack(float bodyAngle, float pathRate, bool isHandBraking, float elapsed)
    {
        var excess = MathF.Abs(bodyAngle) - (isHandBraking ? 0.6f : 0.42f);
        if (Speed > 4 && excess > 0 && (TurnRate - pathRate) * bodyAngle < 0)
        {
            TurnRate = MathHelper.Lerp(pathRate, TurnRate, MathF.Exp(-26 * excess * elapsed));
        }
    }
}
