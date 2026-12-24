using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// What a driver does. The throttle, the brake and the hand brake go from 0 to 1, and the steering from -1, left, to 1, right.
/// </summary>
public readonly record struct Pedals(float Throttle, float Brake, float Steering, bool IsHandBraking = false);

/// <summary>
/// Moves a car from the forces of its tyres. The weight goes to the front under braking and to the back under power,
/// and a tyre that pushes or brakes has less grip left to turn.
/// </summary>
public sealed partial class Car(CarSpec setup, Vector2 position, float heading)
{
    // is short, because a tyre reacts quickly and a long step would make it shake
    private const float LongestStep = 1 / 240f;

    private const float FrontBrakes = 0.63f;

    // is the grip that full braking adds, because a player expects a race car to stop at once
    private const float EasyBrakes = 0.25f;

    // is how fast the help against a slide under braking works
    private const float BrakeHelp = 9;
    private const float WeightHeight = 0.5f;
    private const float RollingDrag = 0.014f;
    private const float EngineDrag = 0.065f;
    private const float ReverseSpeed = 14;
    private const float ShiftTime = 0.16f;
    private const float SlideShiftTime = 0.5f;
    private const float LargestAngle = 0.6f;

    // give the resistance of the body against turning, for each kilogram
    private const float EasyYawShare = 1.45f;
    private const float YawShare = 1.7f;

    // is the lowest speed at which a slide can start, in meters per second
    private const float DriftSpeed = 9;

    // gives the cars that push with the rear wheels wider tyres there, without which the back overtakes the front
    private const float WideTyres = 1.07f;

    // describe a tyre that gives its best grip at an angle of 8 degrees, and forgives a little more
    private const float TyreStiffness = 14;
    private const float TyreShape = 1.38f;
    private const float BestAngle = 0.15f;

    // are the heights of the ground under the wheels: front left, front right, rear left, rear right
    private readonly float[] _heights = new float[4];
    private float _side;
    private float _standingTime;
    private float _acceleration;
    private float _shiftTime;

    // is 1 in a drift to the right, -1 to the left, and 0 without one
    private int _drift;
    private bool _isLeavingDrift;

    public CarSpec Setup { get; set; } = setup;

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
    /// Gets if the back of the car slides.
    /// </summary>
    public bool IsDrifting => Handling == Handling.Easy ? _drift != 0 : Speed > 5 && RearSlide > 1 && MathF.Abs(_side) > Speed * 0.17f;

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

    /// <summary>
    /// Gets or sets the strongest bump on a kerb since the last reading, from 0 to 1.
    /// </summary>
    public float LastBump { get; set; }

    public IReadOnlyList<float> WheelHeights => _heights;

    /// <summary>
    /// Gets or sets the part of the grip that the weather leaves, where 1 is a dry road.
    /// </summary>
    public float RoadGrip { get; set; } = 1;

    private float Grip => Setup.Grip * RoadGrip * (1 + (Setup.Downforce * Speed * Speed));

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
        return MathF.Min(LargestAngle, (CarSpec.Wheelbase * Grip * CarSpec.Gravity / (speed * speed)) + (BestAngle * 1.05f));
    }

    public void Update(Pedals pedals, float elapsed)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(elapsed / LongestStep));
        for (var i = 0; i < steps; i++)
        {
            if (Handling == Handling.Easy)
            {
                Step(pedals, elapsed / steps);
            }
            else
            {
                StepTyres(pedals, elapsed / steps);
            }
        }
    }

    /// <summary>
    /// Puts the car somewhere, without any speed.
    /// </summary>
    public void Place(Vector2 position, float heading)
    {
        (Position, Heading) = (position, heading);
        (Speed, _side, TurnRate, _acceleration, Gear, Steering, Slip) = (0, 0, 0, 0, 0, 0, 0);
        (_drift, _throttle, _brake, WheelAngle, FrontSpin, RearSpin, FrontSlide, RearSlide) = (0, 0, 0, 0, 0, 0, 0, 0);
        (Lean, _leanSpeed) = (Vector2.Zero, Vector2.Zero);
        Array.Clear(_heights);
    }

    /// <summary>
    /// Follows the ground under each wheel. A kerb takes a little speed, more on the way up.
    /// </summary>
    public void Follow(Pavement pavement)
    {
        for (var i = 0; i < 4; i++)
        {
            var place = Position + (Forward * (i < 2 ? 1.3f : -1.3f)) + (Right * (i % 2 == 0 ? -0.75f : 0.75f));
            var height = pavement.GetHeight(place);
            if (height == _heights[i])
            {
                continue;
            }

            var isUp = height > _heights[i];
            _heights[i] = height;
            LastBump = MathF.Max(LastBump, MathHelper.Clamp(Velocity.Length() / 14, 0, 1) * (isUp ? 1 : 0.6f));
            Velocity *= isUp ? 0.985f : 0.995f;
        }
    }

    /// <summary>
    /// Turns the car a little, after a hit.
    /// </summary>
    public void Spin(float turnRate)
    {
        // gives the car back to its tyres, which stop the slide by themselves
        _drift = 0;
        TurnRate += turnRate;
    }

    /// <summary>
    /// Tells if the brake drives the car back, once it stands. Compares the two pedals, because a worn trigger never rests at zero.
    /// </summary>
    private bool IsReversing(float throttle, float brake, float elapsed)
    {
        // stands for a moment first, or a hard stop would end in a jump back
        _standingTime = brake > throttle && Speed < 0.4f ? _standingTime + elapsed : 0;
        return _standingTime > 0.15f || (_standingTime > 0 && Speed < -0.4f);
    }

    /// <summary>
    /// Brakes with the throttle while the car rolls back, because the engine alone takes too long to turn it around.
    /// </summary>
    private (float Throttle, float Brake) StopRollingBack(float throttle, float brake)
    {
        return throttle > brake && Speed < -1 ? (0, throttle) : (throttle, brake);
    }

    private void Step(Pedals pedals, float elapsed)
    {
        // turns the wheel at the pace of two hands, and brings it back faster
        var steering = MathHelper.Clamp(pedals.Steering, -1, 1);
        var isReturning = MathF.Abs(steering) < MathF.Abs(Steering) || steering * Steering < 0;
        Steering = MoveTo(Steering, steering, (isReturning ? 7 : 4.2f) * elapsed);
        var (throttle, brake) = (MathHelper.Clamp(pedals.Throttle, 0, 1), MathHelper.Clamp(pedals.Brake, 0, 1));
        // goes back with the brake, once the car stands
        var isReverse = IsReversing(throttle, brake, elapsed);
        (throttle, brake) = StopRollingBack(throttle, brake);
        IsBraking = brake > 0 && !isReverse;
        Shift(throttle, elapsed, MathF.Abs(Speed));
        (FrontSpin, RearSpin, FrontSlide) = (Speed, pedals.IsHandBraking ? 0 : Speed, 0);
        // stands for the tyres that this way of driving does not follow
        RearSlide = _drift != 0 || pedals.IsHandBraking ? 2 : 0;
        if (_drift == 0 && pedals.IsHandBraking && MathF.Abs(steering) > 0.25f && Speed > DriftSpeed)
        {
            (_drift, _isLeavingDrift) = (MathF.Sign(steering), false);
        }

        if (_drift != 0)
        {
            Drift(throttle, brake, pedals.IsHandBraking, elapsed);
            return;
        }

        var weight = Setup.Mass * CarSpec.Gravity;
        var shift = Setup.Mass * _acceleration * WeightHeight / CarSpec.Wheelbase;
        var frontLoad = MathF.Max(weight * 0.1f, (weight * Setup.FrontShare) - shift);
        var rearLoad = MathF.Max(weight * 0.1f, (weight * (1 - Setup.FrontShare)) + shift);
        var bite = IsBraking ? 1 + (EasyBrakes * brake) : 1;
        var (frontGrip, rearGrip) = (GetGrip(frontLoad, weight) * bite, GetGrip(rearLoad, weight) * bite * (Setup.Drive == Drive.Front ? 1 : WideTyres));

        var (frontArm, rearArm) = (CarSpec.Wheelbase * (1 - Setup.FrontShare), CarSpec.Wheelbase * Setup.FrontShare);
        var pace = MathF.Max(MathF.Abs(Speed), 1.5f);
        var bodyAngle = MathF.Atan2(_side, pace);
        WheelAngle = Steering * GetSteeringLimit();
        if (Speed > 5)
        {
            // steers a part of a slide by itself, as quick hands do
            WheelAngle = MathHelper.Clamp(WheelAngle + (bodyAngle * 0.55f), -LargestAngle, LargestAngle);
        }

        var frontAngle = MathF.Atan2(_side + (frontArm * TurnRate), pace) - (WheelAngle * MathF.Sign(Speed == 0 ? 1 : Speed));
        var rearAngle = MathF.Atan2(_side - (rearArm * TurnRate), pace);

        var push = isReverse ? -brake * GetReverseForce(weight) : throttle * GetEngineForce(throttle);
        var frontShare = Setup.Drive switch { Drive.Front => 1, Drive.Rear => 0, _ => 0.4f };
        var stop = IsBraking ? -brake * Setup.BrakeForce * 1.3f * weight * MathF.Sign(Speed) : 0;
        var frontPush = Limit((push * frontShare) + (stop * FrontBrakes), frontGrip, frontAngle);
        // brakes less at the back, because the back of a car that turns must keep its grip
        var rearBrakes = (1 - FrontBrakes) * (1 - (0.8f * MathHelper.Clamp(MathF.Abs(rearAngle) / BestAngle, 0, 1)));
        var rearPush = Limit((push * (1 - frontShare)) + (stop * rearBrakes), rearGrip, rearAngle);
        if (pedals.IsHandBraking && MathF.Abs(Speed) > 0.5f)
        {
            rearPush = -rearGrip * 0.6f * MathF.Sign(Speed);
        }

        var frontTurn = GetSideForce(frontAngle, frontGrip, frontPush);
        var rearTurn = GetSideForce(rearAngle, rearGrip, rearPush) * (pedals.IsHandBraking ? 0.35f : 1);
        var air = CarSpec.Drag * Speed * MathF.Abs(Speed);
        var rolling = weight * (RollingDrag + (throttle == 0 ? EngineDrag : 0)) * MathHelper.Clamp(Speed, -1, 1);
        var ahead = (frontPush * MathF.Cos(WheelAngle)) + rearPush - (frontTurn * MathF.Sin(WheelAngle)) - air - rolling;
        var sideways = (frontTurn * MathF.Cos(WheelAngle)) + rearTurn + (frontPush * MathF.Sin(WheelAngle));

        var acceleration = ahead / Setup.Mass;
        var last = Speed;
        Speed += (acceleration + (_side * TurnRate)) * elapsed;
        _side += ((sideways / Setup.Mass) - (last * TurnRate)) * elapsed;
        TurnRate += ((frontArm * ((frontTurn * MathF.Cos(WheelAngle)) + (frontPush * MathF.Sin(WheelAngle)))) - (rearArm * rearTurn))
            / (Setup.Mass * EasyYawShare) * elapsed;
        if (IsBraking && last * Speed <= 0)
        {
            // stops for good, because the brakes hold the car but never push it back
            Speed = 0;
        }

        KeepStable(bodyAngle, elapsed);
        TurnAsSteered(IsBraking && !pedals.IsHandBraking ? brake : 0, elapsed);
        HoldAtLowSpeed(elapsed);
        // moves the weight in a fifth of a second, as the springs do
        _acceleration = MathHelper.Lerp(_acceleration, acceleration, 1 - MathF.Exp(-9 * elapsed));
        Lean = Vector2.Lerp(Lean, new Vector2(sideways / Setup.Mass, acceleration), 1 - MathF.Exp(-7 * elapsed));
        Slip = MathF.Max(pedals.IsHandBraking ? 1.1f : 0, MathF.Max(MathF.Abs(frontAngle), MathF.Abs(rearAngle)) / BestAngle)
            * MathHelper.Clamp((Velocity.Length() - 3) / 5, 0, 1);
        Heading = MathHelper.WrapAngle(Heading - (TurnRate * elapsed));
        Position += Velocity * elapsed;
    }

    /// <summary>
    /// Slides around a corner. The driver holds the angle with the wheel, and the car keeps the slide under control:
    /// the forces of the tyres alone make a car that turns around on a key or a small stick.
    /// </summary>
    private void Drift(float throttle, float brake, bool isHandBraking, float elapsed)
    {
        var inward = Steering * _drift;
        var pace = Velocity.Length();
        _isLeavingDrift |= (inward < 0.12f && !isHandBraking) || brake > 0 || pace < DriftSpeed * 0.75f;
        var angle = MathF.Atan2(-_side * _drift, MathF.Max(Speed, 0.1f));
        var target = _isLeavingDrift ? 0 : 0.42f + (0.2f * inward);
        var turned = (target - angle) * (1 - MathF.Exp((_isLeavingDrift ? -6 : -4.5f) * elapsed));
        // turns tighter with the wheel, and goes wide without it
        var pull = Grip * CarSpec.Gravity * (_isLeavingDrift ? inward * 0.85f : 0.5f + (0.55f * inward));
        var pathRate = pull / pace;
        var engine = MathF.Min(GetEngineForce(throttle) * throttle / Setup.Mass, 6.5f);
        var drag = (CarSpec.Drag * pace * pace / Setup.Mass) + (_isLeavingDrift ? 1 : 4.6f) + (isHandBraking ? 2.2f : 0) + (brake * Setup.Braking * 0.8f);
        var acceleration = engine - drag;
        pace = MathF.Max(0.1f, pace + (acceleration * elapsed));
        angle += turned;
        (Speed, _side) = (pace * MathF.Cos(angle), -pace * MathF.Sin(angle) * _drift);
        TurnRate = ((pathRate * elapsed) + turned) / elapsed * _drift;
        // turns the front wheels against the slide, as a driver does
        WheelAngle = MathHelper.Lerp(WheelAngle, MathHelper.Clamp(-angle * _drift * 0.8f, -LargestAngle, LargestAngle), 1 - MathF.Exp(-10 * elapsed));
        _acceleration = MathHelper.Lerp(_acceleration, acceleration, 1 - MathF.Exp(-9 * elapsed));
        Lean = Vector2.Lerp(Lean, new Vector2(pull * _drift, acceleration), 1 - MathF.Exp(-7 * elapsed));
        Slip = _isLeavingDrift ? 0.95f : 1.35f;
        Heading = MathHelper.WrapAngle(Heading - (TurnRate * elapsed));
        Position += Velocity * elapsed;
        if (_isLeavingDrift && angle < 0.05f)
        {
            TurnRate = pathRate * _drift;
            _drift = 0;
        }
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
    /// Keeps the push of the tyres under their grip, and leaves enough of it to turn.
    /// </summary>
    private static float Limit(float push, float grip, float angle)
    {
        var used = MathHelper.Clamp(MathF.Abs(angle) / BestAngle, 0, 1);
        var limit = grip * MathHelper.Lerp(0.98f, 0.5f, used * used);
        return MathHelper.Clamp(push, -limit, limit);
    }

    /// <summary>
    /// Slows a turn that goes faster than the road allows, before the car turns around.
    /// </summary>
    private void KeepStable(float bodyAngle, float elapsed)
    {
        if (Speed < 5)
        {
            return;
        }

        var limit = Grip * CarSpec.Gravity / Speed * 1.08f;
        var slide = MathF.Max(0, MathF.Abs(bodyAngle) - 0.1f);
        // brings the nose back to where the car goes
        var target = MathHelper.Clamp(TurnRate, -limit, limit) + (MathF.Sign(bodyAngle) * slide * 5);
        var strength = 6 + (60 * slide);
        TurnRate = MathHelper.Lerp(TurnRate, target, 1 - MathF.Exp(-strength * elapsed));
    }

    /// <summary>
    /// Brakes single wheels, as the help of a modern car does, so that the car turns as the wheel asks and no more.
    /// Without it, the light back of a car that brakes hard goes on turning by itself.
    /// </summary>
    private void TurnAsSteered(float brake, float elapsed)
    {
        if (brake <= 0 || Speed < 4)
        {
            return;
        }

        var asked = Steering * Grip * CarSpec.Gravity / Speed * 0.6f;
        TurnRate = MathHelper.Lerp(asked, TurnRate, MathF.Exp(-BrakeHelp * brake * elapsed));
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

        var turn = Speed * MathF.Tan(WheelAngle) / CarSpec.Wheelbase;
        var blend = share * (1 - MathF.Exp(-25 * elapsed));
        TurnRate = MathHelper.Lerp(TurnRate, turn, blend);
        _side = MathHelper.Lerp(_side, turn * CarSpec.Wheelbase * Setup.FrontShare, blend);
    }

    /// <summary>
    /// Gets the push of the reverse gear. It is strong at first, to get away from a wall, and ends at the top speed.
    /// </summary>
    private float GetReverseForce(float weight)
    {
        return weight * 0.7f * MathHelper.Clamp((ReverseSpeed + Speed) / (ReverseSpeed * 0.6f), 0, 1);
    }

    private float GetEngineForce(float throttle)
    {
        return _shiftTime > 0 ? 0 : Setup.GetForce(Gear, MathF.Max(EngineSpeed, Setup.Redline * 0.42f * throttle)) * (EngineSpeed < Setup.Redline * 1.02f ? 1 : 0);
    }

    /// <param name="wheelSpeed">The speed of the wheels that the engine turns, which differs from the speed of the car when they spin.</param>
    private void Shift(float throttle, float elapsed, float wheelSpeed)
    {
        _shiftTime -= elapsed;
        var redline = Setup.Redline;
        var ratio = MathF.Abs(Speed) / Setup.GearSpeeds[Gear];
        // takes the next gear for wheels that spin in a slide, or the engine would reach its limit and end it
        var isSpinning = wheelSpeed > MathF.Abs(Speed) * 1.1f;
        // waits between two changes then, because each one cuts the power and slows the wheels
        if (isSpinning && _shiftTime < -SlideShiftTime && ratio > 0.55f)
        {
            ratio = wheelSpeed / Setup.GearSpeeds[Gear];
        }

        if (_shiftTime <= 0 && ratio > 0.965f && Gear < Setup.GearSpeeds.Count - 1 && throttle > 0)
        {
            Gear++;
            _shiftTime = ShiftTime;
        }
        else if (_shiftTime <= 0 && Gear > 0 && MathF.Abs(Speed) / Setup.GearSpeeds[Gear - 1] < (isSpinning ? 0.5f : throttle > 0.5f ? 0.8f : 0.62f))
        {
            Gear--;
            _shiftTime = ShiftTime / 2;
        }

        // lets the engine turn faster than the wheels at the start, as a clutch does
        var idle = redline * (0.13f + (0.29f * throttle * MathHelper.Clamp(1 - (Speed / 9), 0, 1)));
        var target = MathF.Max(idle, MathF.Min(wheelSpeed / Setup.GearSpeeds[Gear], 1.04f) * redline);
        EngineSpeed = MathHelper.Lerp(EngineSpeed, target, 1 - MathF.Exp(-22 * elapsed));
    }

    private static float MoveTo(float value, float target, float step)
    {
        return value + MathHelper.Clamp(target - value, -step, step);
    }
}
