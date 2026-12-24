using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// The orders for one step. The move is a direction on the ground, not longer than 1, and the look is where the player aims.
/// With an eye, the player aims freely, at what is in the middle of the view from there.
/// </summary>
public readonly record struct Orders(
    Vector2 Move, bool IsJumpPressed = false, bool IsJumpHeld = false, bool IsDashPressed = false, bool IsStrikePressed = false,
    bool IsFiring = false, bool IsAiming = false, Vector3 Look = default, Vector3? Eye = null);

/// <summary>
/// Moves the hero: runs, jumps twice, glides, dashes, strikes and rides the rails.
/// </summary>
public sealed class Hero(Vector3 position)
{
    public const float HalfWidth = 0.4f;
    public const float Height = 1.6f;
    public const float Speed = 8.6f;
    public const float RailSpeed = 17;
    public const float DashTime = 0.2f;

    private const float RiseGravity = 30;
    private const float FallGravity = 42;
    private const float JumpSpeed = 11.8f;
    private const float SecondJumpSpeed = 10.6f;
    private const float GlideSpeed = 2.4f;
    private const float MaxFallSpeed = 26;
    private const float SlamSpeed = 30;
    private const float DashSpeed = 24;
    private const float DashPause = 0.55f;
    private const float RailReach = 1.8f;

    // leaves a short time to go on with a combo, and remembers a press that comes in the middle of a blow
    private const float ComboPause = 0.32f;
    private const float EarlyStrikeTime = 0.3f;

    // accepts a jump a little after an edge and a little before the ground, which feels fair to the player
    private const float LateJumpTime = 0.11f;
    private const float EarlyJumpTime = 0.13f;

    // is steeper than the dunes and less steep than the cliffs
    private const float SteepestSlope = 1.15f;

    private Vector3 _velocity;
    private Vector2 _dashWay;
    private float _airTime;
    private float _wishTime = float.MaxValue;
    private float _dashPause;
    private float _railPause;
    private float _pushTime;
    private float _sinceBlow = float.MaxValue;
    private float _strikeWish = float.MaxValue;
    private int _nextBlow;
    private int _airJumps = 1;
    private bool _isRising;

    /// <summary>
    /// Gets the middle of the feet.
    /// </summary>
    public Vector3 Position { get; private set; } = position;

    public Vector3 Center => Position + new Vector3(0, Height / 2, 0);

    public Vector3 Velocity => _velocity;

    /// <summary>
    /// Gets the direction of the hero. Zero looks at -Z, and a positive angle turns left.
    /// </summary>
    public float Heading { get; set; }

    public Vector3 Facing => new(-MathF.Sin(Heading), 0, -MathF.Cos(Heading));

    public bool IsGrounded { get; private set; } = true;

    public bool IsGliding { get; private set; }

    public float DashLeft { get; private set; }

    public float StrikeLeft { get; private set; }

    /// <summary>
    /// Gets the move of the hammer that plays now, or the last one.
    /// </summary>
    public Blow Blow { get; private set; } = Blow.All[0];

    /// <summary>
    /// Gets if a blow from the air waits for the ground.
    /// </summary>
    public bool IsSlamming { get; private set; }

    /// <summary>
    /// Gets if a blow from the air met the ground in the last step.
    /// </summary>
    public bool HasSlammed { get; private set; }

    public float StrikeAge => Blow.Length - StrikeLeft;

    /// <summary>
    /// Gets if another blow follows the one that plays now.
    /// </summary>
    public bool HasNextBlow => StrikeLeft > 0 && _strikeWish < EarlyStrikeTime;

    /// <summary>
    /// Gets or sets how fast a glide goes down.
    /// </summary>
    public float GlideFall { get; set; } = GlideSpeed;

    /// <summary>
    /// Gets or sets how strong the first jump is.
    /// </summary>
    public float JumpPower { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of jumps in the air.
    /// </summary>
    public int MostAirJumps
    {
        get;
        set => (field, _airJumps) = (value, value);
    } = 1;

    /// <summary>
    /// Gets if the hero left a spring in the last step.
    /// </summary>
    public bool HasSprung { get; private set; }

    public Rail? Rail { get; private set; }

    /// <summary>
    /// Gets the distance from the start of the rail that the hero rides.
    /// </summary>
    public float RailPlace { get; private set; }

    public bool HasJumped { get; private set; }

    public bool HasDashed { get; private set; }

    public bool HasStruck { get; private set; }

    /// <summary>
    /// Gets the speed of the fall that ended in the last step, or zero.
    /// </summary>
    public float LandingSpeed { get; private set; }

    public void Place(Vector3 position, float heading)
    {
        (Position, Heading, _velocity, IsGrounded, IsGliding, _airJumps) = (position, heading, Vector3.Zero, true, false, MostAirJumps);
        (Rail, DashLeft, StrikeLeft, _pushTime, IsSlamming) = (null, 0, 0, 0, false);
    }

    /// <summary>
    /// Throws the hero, who cannot steer for a short time.
    /// </summary>
    public void Push(Vector3 velocity)
    {
        (_velocity, _pushTime, _isRising, IsGrounded, Rail) = (velocity, 0.2f, false, false, null);
    }

    /// <summary>
    /// Moves the hero with the platform under the feet.
    /// </summary>
    public void Carry(Vector3 move)
    {
        Position += move;
    }

    public void Update(Orders orders, Zone zone, bool canRide, float elapsed)
    {
        (HasJumped, HasDashed, HasStruck, HasSlammed, HasSprung, LandingSpeed) = (false, false, false, false, false, 0);
        _wishTime = orders.IsJumpPressed ? 0 : MathF.Min(_wishTime + elapsed, 1);
        _dashPause -= elapsed;
        _railPause -= elapsed;
        _pushTime -= elapsed;
        StrikeLeft = MathF.Max(IsSlamming && !IsGrounded ? Blow.Length - Blow.Hold : 0, StrikeLeft - elapsed);
        if (IsSlamming && IsGrounded && StrikeAge >= Blow.Hold)
        {
            (HasSlammed, IsSlamming) = (true, false);
        }

        _strikeWish = orders.IsStrikePressed ? 0 : MathF.Min(_strikeWish + elapsed, 1);
        _sinceBlow = StrikeLeft > 0 ? 0 : MathF.Min(_sinceBlow + elapsed, 1);
        if (_strikeWish < EarlyStrikeTime && StrikeLeft <= 0)
        {
            StartBlow();
        }

        if (Rail is not null)
        {
            Ride(orders, elapsed);
            return;
        }

        _airTime = IsGrounded ? 0 : _airTime + elapsed;
        StartDash(orders);
        if (_pushTime <= 0)
        {
            Run(orders, zone, elapsed);
        }

        Jump(orders);

        // averages the speed over the step, so that a jump is as high at any frame rate
        var before = _velocity.Y;
        // waits after a press, because the press may ask for a jump from the ground that is near
        var wind = IsGrounded ? null : zone.GetWind(Position);
        IsGliding = orders.IsJumpHeld && !IsGrounded && _airJumps < MostAirJumps && (_velocity.Y < 0 || wind is not null) && _wishTime > EarlyJumpTime && !IsSlamming;
        if (IsGliding && wind is not null)
        {
            // changes the speed softly, so that the wind feels like air and not like a lift
            _velocity.Y = MathHelper.Lerp(_velocity.Y, wind.Speed, 1 - MathF.Exp(-3.5f * elapsed));
            _isRising = false;
        }
        else
        {
            _velocity.Y = MathF.Max(_velocity.Y - ((_velocity.Y > 0 ? RiseGravity : FallGravity) * zone.Gravity * elapsed), IsGliding ? -GlideFall : -MaxFallSpeed);
        }

        if (IsSlamming && !IsGrounded)
        {
            // hangs in the air while the body turns over, and then goes down like a stone
            _velocity.Y = StrikeAge < Blow.Hold ? MathF.Max(_velocity.Y, 0) : -SlamSpeed;
            before = _velocity.Y;
        }

        if (DashLeft > 0)
        {
            (_velocity.Y, before) = (0, 0);
        }

        DashLeft = MathF.Max(0, DashLeft - elapsed);
        MoveAside(new Vector3(_velocity.X * elapsed, 0, 0), zone);
        MoveAside(new Vector3(0, 0, _velocity.Z * elapsed), zone);
        MoveUp((before + _velocity.Y) / 2 * elapsed, zone);
        FindSpring(zone);
        if (canRide && _railPause <= 0 && !IsGrounded && _velocity.Y <= 2)
        {
            FindRail(zone);
        }
    }

    private static BoundingBox GetBounds(Vector3 position)
    {
        return new BoundingBox(position - new Vector3(HalfWidth, 0, HalfWidth), position + new Vector3(HalfWidth, Height, HalfWidth));
    }

    private static bool IsOver(BoundingBox a, BoundingBox b)
    {
        return a.Min.X < b.Max.X && a.Max.X > b.Min.X && a.Min.Z < b.Max.Z && a.Max.Z > b.Min.Z;
    }

    private void StartBlow()
    {
        var next = _sinceBlow < ComboPause ? _nextBlow : 0;
        // has a move of its own in the air, but not on a rail, which the hero would leave
        IsSlamming = !IsGrounded && Rail is null && _airTime > 0.05f;
        Blow = IsSlamming ? Blow.Air : Blow.All[Rail is null ? next : 1];
        (_nextBlow, StrikeLeft, HasStruck, _strikeWish) = ((next + 1) % Blow.All.Count, Blow.Length, true, float.MaxValue);
    }

    private void StartDash(Orders orders)
    {
        if (!orders.IsDashPressed || _dashPause > 0)
        {
            return;
        }

        StopSlam();
        _dashWay = orders.Move.LengthSquared() > 0.04f ? Vector2.Normalize(orders.Move) : new Vector2(Facing.X, Facing.Z);
        (DashLeft, _dashPause, HasDashed, _pushTime) = (DashTime, DashTime + DashPause, true, 0);
    }

    /// <summary>
    /// Lets a jump or a dash end a blow from the air, so that a slam over the void can be saved.
    /// </summary>
    private void StopSlam()
    {
        if (IsSlamming)
        {
            (IsSlamming, StrikeLeft) = (false, 0);
        }
    }

    private void FindSpring(Zone zone)
    {
        if (!IsGrounded || zone.Springs.Find(spring => Vector3.DistanceSquared(spring.Place, Position) < Spring.Reach * Spring.Reach) is not { } spring)
        {
            return;
        }

        StopSlam();
        (_airJumps, _isRising, IsGrounded, HasSprung, _airTime, _wishTime) = (MostAirJumps, false, false, true, LateJumpTime, float.MaxValue);
        (_velocity.Y, LandingSpeed, DashLeft) = (spring.Speed, 0, 0);
    }

    private void Run(Orders orders, Zone zone, float elapsed)
    {
        var move = orders.Move;
        if (move.LengthSquared() > 1)
        {
            move.Normalize();
        }

        if (DashLeft > 0)
        {
            (_velocity.X, _velocity.Z) = (_dashWay.X * DashSpeed, _dashWay.Y * DashSpeed);
        }
        else
        {
            var isIcy = IsGrounded && zone.Ice?.Invoke(Position.X, Position.Z) == true && Position.Y < zone.GetGround(Position.X, Position.Z) + 0.1f;
            var speed = Speed * (orders.IsAiming ? 0.72f : 1) * (isIcy ? 1.2f : 1);
            if (StrikeLeft > 0 && IsGrounded)
            {
                // steps forward with the start of a blow, and then stands on both feet
                speed *= StrikeAge < Blow.Impact ? 0.8f : 0.22f;
                // stops at an edge, because nobody looks at the feet in a blow
                if (zone.GetFloor(Position + new Vector3(move.X * 0.8f, 0, move.Y * 0.8f)) < Position.Y - 1.2f)
                {
                    speed = 0;
                    (_velocity.X, _velocity.Z) = (0, 0);
                }
            }

            var answer = 1 - MathF.Exp(-(isIcy ? 2.4f : IsGliding || IsGrounded ? 14 : 7) * elapsed);
            _velocity.X = MathHelper.Lerp(_velocity.X, move.X * speed, answer);
            _velocity.Z = MathHelper.Lerp(_velocity.Z, move.Y * speed, answer);
        }

        // looks where the shots go, so that the hero can run aside while it fires
        var isFacingLook = (orders.IsFiring || orders.IsAiming) && orders.Look != Vector3.Zero;
        var way = isFacingLook ? new Vector2(orders.Look.X, orders.Look.Z) : move;
        // keeps the side of a blow until it ends
        if (way.LengthSquared() > 0.01f && StrikeLeft <= 0)
        {
            Turn(way, isFacingLook ? 26 : 14, elapsed);
        }
    }

    private void Turn(Vector2 way, float speed, float elapsed)
    {
        var turn = MathHelper.WrapAngle(MathF.Atan2(-way.X, -way.Y) - Heading);
        Heading = MathHelper.WrapAngle(Heading + (turn * (1 - MathF.Exp(-speed * elapsed))));
    }

    private void Jump(Orders orders)
    {
        var canJump = IsGrounded || (_airTime < LateJumpTime && !_isRising);
        if (canJump && _wishTime < EarlyJumpTime)
        {
            Leap(JumpSpeed * JumpPower);
        }
        else if (orders.IsJumpPressed && _airJumps > 0)
        {
            _airJumps--;
            Leap(SecondJumpSpeed);
        }
        else if (_isRising && !orders.IsJumpHeld && _velocity.Y > 0)
        {
            // makes a short press a small jump
            _velocity.Y *= 0.45f;
            _isRising = false;
        }
    }

    private void Leap(float speed)
    {
        StopSlam();
        _velocity.Y = speed;
        (_isRising, HasJumped, IsGrounded, _wishTime, DashLeft) = (true, true, false, float.MaxValue, 0);
    }

    private void FindRail(Zone zone)
    {
        foreach (var rail in zone.Rails)
        {
            var (place, distance) = rail.FindNearest(Position);
            // does not catch the last meters, because the hero would leave them at once
            if (distance < RailReach && place < rail.Length - 3)
            {
                StopSlam();
                (Rail, RailPlace, _airJumps, IsGliding, DashLeft) = (rail, place, MostAirJumps, false, 0);
                LandingSpeed = 6;
                return;
            }
        }
    }

    private void Ride(Orders orders, float elapsed)
    {
        var rail = Rail!;
        RailPlace += RailSpeed * elapsed;
        var way = rail.GetWay(RailPlace);
        Position = rail.GetPoint(RailPlace);
        _velocity = way * RailSpeed;
        var look = (orders.IsFiring || orders.IsAiming) && orders.Look != Vector3.Zero ? new Vector2(orders.Look.X, orders.Look.Z) : new Vector2(way.X, way.Z);
        Turn(look, 16, elapsed);
        var isOver = RailPlace >= rail.Length;
        if (!orders.IsJumpPressed && !isOver)
        {
            return;
        }

        (Rail, _railPause, IsGrounded, _isRising, _airTime) = (null, 0.45f, false, true, LateJumpTime);
        _velocity = new Vector3(way.X * Speed * 1.3f, isOver ? 7 : JumpSpeed, way.Z * Speed * 1.3f);
        HasJumped = !isOver;
        // keeps the speed of the rail for the way through the air
        _pushTime = isOver ? 0.35f : 0;
        _wishTime = float.MaxValue;
    }

    private void MoveAside(Vector3 move, Zone zone)
    {
        var bounds = GetBounds(Position + move);
        foreach (var solid in zone.Solids)
        {
            // ignores the ground under the feet, and the small steps
            if (!IsOver(bounds, solid) || bounds.Min.Y >= solid.Max.Y - 0.35f || bounds.Max.Y <= solid.Min.Y || IsOver(GetBounds(Position), solid))
            {
                continue;
            }

            Stop(move);
            return;
        }

        if (move != Vector3.Zero && zone.IsTooSteep(Position, Vector3.Normalize(move), SteepestSlope))
        {
            Stop(move);
            return;
        }

        Position += move;
    }

    private void Stop(Vector3 move)
    {
        if (move.X != 0)
        {
            _velocity.X = 0;
        }
        else
        {
            _velocity.Z = 0;
        }
    }

    private void MoveUp(float move, Zone zone)
    {
        var wasGrounded = IsGrounded;
        var target = Position.Y + move;
        IsGrounded = false;
        var bounds = GetBounds(Position);
        foreach (var solid in zone.Solids)
        {
            if (!IsOver(bounds, solid))
            {
                continue;
            }

            // looks at the whole way down, because a fast fall could pass through a thin platform
            if (move <= 0 && Position.Y >= solid.Max.Y - 0.36f && target <= solid.Max.Y)
            {
                target = solid.Max.Y;
                IsGrounded = true;
            }
            else if (move > 0 && Position.Y + Height <= solid.Min.Y + 0.05f && target + Height > solid.Min.Y)
            {
                target = MathF.Max(Position.Y, solid.Min.Y - Height);
                _velocity.Y = 0;
            }
        }

        // holds the feet on a slope that goes down, instead of a small fall at each step
        var ground = zone.GetGround(Position.X, Position.Z);
        if (target <= ground || (wasGrounded && !IsGrounded && move <= 0 && target - ground < 0.3f))
        {
            (target, IsGrounded) = (ground, true);
        }

        Position = new Vector3(Position.X, target, Position.Z);
        if (IsGrounded)
        {
            LandingSpeed = wasGrounded ? 0 : MathF.Max(0, -_velocity.Y);
            _velocity.Y = 0;
            (_airJumps, _isRising, IsGliding) = (MostAirJumps, false, false);
        }
    }
}
