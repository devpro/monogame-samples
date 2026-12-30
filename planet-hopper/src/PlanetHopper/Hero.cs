using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// The orders for one step. The move is a direction on the ground, not longer than 1.
/// </summary>
public readonly record struct Orders(
    Vector2 Move, bool IsJumpPressed, bool IsJumpHeld, bool IsSpinPressed = false, bool IsBubblePressed = false,
    bool IsDronePressed = false);

/// <summary>
/// The air or the water around the hero: the speed that lifts a glide, the speed that carries it aside, and the height of the surface of the water.
/// </summary>
public readonly record struct Air(float Lift, Vector3 Push = default, float? Surface = null)
{
    public static implicit operator Air(float lift)
    {
        return new Air(lift);
    }
}

/// <summary>
/// Moves the hero: runs, jumps twice, glides, swims and spins.
/// </summary>
public sealed class Hero(Vector3 position, float gravity = 1, float grip = 1)
{
    public const float HalfWidth = 0.35f;
    public const float Height = 1.5f;
    public const float Speed = 7.5f;
    public const float SpinTime = 0.55f;

    private const float RiseGravity = 30;
    private const float FallGravity = 42;
    private const float JumpSpeed = 11.8f;
    private const float SecondJumpSpeed = 10.6f;
    private const float GlideSpeed = 2.2f;
    private const float MaxFallSpeed = 24;
    private const float SwimShare = 0.85f;
    private const float RiseSpeed = 5.2f;
    private const float SinkSpeed = 2.4f;

    // is the part of the body that the water covers when the hero swims
    private const float SwimDepth = 0.9f;

    // accepts a jump a little after an edge and a little before the ground, which feels fair to the player
    private const float LateJumpTime = 0.11f;
    private const float EarlyJumpTime = 0.13f;

    private Vector3 _velocity;
    private float _airTime;
    private float _wishTime = float.MaxValue;
    private bool _hasSecondJump = true;
    private bool _isRising;
    private float _pushTime;

    /// <summary>
    /// Gets the middle of the feet.
    /// </summary>
    public Vector3 Position { get; private set; } = position;

    public Vector3 Velocity => _velocity;

    /// <summary>
    /// Gets the direction of the hero. Zero looks at -Z, and a positive angle turns left.
    /// </summary>
    public float Heading { get; private set; }

    public bool IsGrounded { get; private set; } = true;

    public bool IsGliding { get; private set; }

    public bool IsSwimming { get; private set; }

    public float SpinLeft { get; private set; }

    public bool IsSpinning => SpinLeft > 0;

    /// <summary>
    /// Tells if a jump has started in the last step.
    /// </summary>
    public bool HasJumped { get; private set; }

    /// <summary>
    /// Tells if this jump has started from the ground.
    /// </summary>
    public bool HasLeftGround { get; private set; }

    /// <summary>
    /// Gets the speed of the fall that ended in the last step, or zero.
    /// </summary>
    public float LandingSpeed { get; private set; }

    public BoundingBox Bounds => GetBounds(Position);

    public void Place(Vector3 position)
    {
        (Position, _velocity, IsGrounded, IsGliding, _hasSecondJump) = (position, Vector3.Zero, true, false, true);
    }

    /// <summary>
    /// Throws the hero, who cannot steer for a short time.
    /// </summary>
    public void Push(Vector3 velocity)
    {
        (_velocity, _pushTime, _isRising, IsGrounded) = (velocity, 0.25f, false, false);
    }

    /// <summary>
    /// Moves the hero aside, as far as the walls let it.
    /// </summary>
    public void Shift(Vector3 move, IReadOnlyList<BoundingBox> solids)
    {
        MoveAside(new Vector3(move.X, 0, 0), solids);
        MoveAside(new Vector3(0, 0, move.Z), solids);
    }

    /// <summary>
    /// Moves the hero with the ferry under its feet.
    /// </summary>
    public void Carry(Vector3 move, IReadOnlyList<BoundingBox> solids)
    {
        Shift(move, solids);
        Position += new Vector3(0, move.Y, 0);
    }

    /// <summary>
    /// Sends the hero up from a creature or a jellyfish, and gives the second jump back.
    /// </summary>
    public void Bounce(float speed = 11)
    {
        _velocity.Y = speed;
        (_hasSecondJump, _isRising, IsGrounded) = (true, false, false);
    }

    /// <summary>
    /// Moves the hero in the air or in the water around it.
    /// </summary>
    public void Update(Orders orders, IReadOnlyList<BoundingBox> solids, float elapsed, Air air = default)
    {
        (HasJumped, HasLeftGround, LandingSpeed) = (false, false, 0);
        IsSwimming = Position.Y + SwimDepth < air.Surface;
        SpinLeft = orders.IsSpinPressed && !IsSpinning ? SpinTime : MathF.Max(0, SpinLeft - elapsed);
        _airTime = IsGrounded ? 0 : _airTime + elapsed;
        _wishTime = orders.IsJumpPressed ? 0 : MathF.Min(_wishTime + elapsed, 1);
        _pushTime -= elapsed;
        if (_pushTime <= 0)
        {
            Run(orders.Move, elapsed);
        }

        if (IsSwimming)
        {
            Swim(orders, air, solids, elapsed);
            return;
        }

        Jump(orders);

        // averages the speed over the step, so that a jump is as high at any frame rate
        var before = _velocity.Y;
        // waits after a press, because the press may ask for a jump from the ground that is near
        IsGliding = orders.IsJumpHeld && !IsGrounded && !_hasSecondJump && (_velocity.Y < 0 || (IsGliding && air.Lift > 0)) && _wishTime > EarlyJumpTime;
        if (IsGliding && air.Lift > 0)
        {
            _velocity.Y = MathHelper.Lerp(_velocity.Y, air.Lift, 1 - MathF.Exp(-3 * elapsed));
        }
        else
        {
            var pull = (_velocity.Y > 0 ? RiseGravity : FallGravity) * gravity;
            _velocity.Y = MathF.Max(_velocity.Y - (pull * elapsed), IsGliding ? -GlideSpeed : -MaxFallSpeed);
        }

        if (IsGliding && air.Push != Vector3.Zero)
        {
            Shift(air.Push * elapsed, solids);
        }

        MoveAside(new Vector3(_velocity.X * elapsed, 0, 0), solids);
        MoveAside(new Vector3(0, 0, _velocity.Z * elapsed), solids);
        MoveUp((before + _velocity.Y) / 2 * elapsed, solids);
    }

    private static BoundingBox GetBounds(Vector3 position)
    {
        return new BoundingBox(position - new Vector3(HalfWidth, 0, HalfWidth), position + new Vector3(HalfWidth, Height, HalfWidth));
    }

    private static bool IsOver(BoundingBox a, BoundingBox b)
    {
        return a.Min.X < b.Max.X && a.Max.X > b.Min.X && a.Min.Z < b.Max.Z && a.Max.Z > b.Min.Z;
    }

    /// <summary>
    /// Rises while the jump is held and sinks slowly without it, so that one button is enough under the water.
    /// </summary>
    private void Swim(Orders orders, Air air, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        IsGliding = false;
        var before = _velocity.Y;
        _velocity.Y = MathHelper.Lerp(_velocity.Y, orders.IsJumpHeld ? RiseSpeed : -SinkSpeed, 1 - MathF.Exp(-4 * elapsed));
        if (orders.IsJumpPressed)
        {
            // answers at once to a press, as a jump does
            _velocity.Y = MathF.Max(_velocity.Y, RiseSpeed);
            HasJumped = true;
        }

        var move = (_velocity * SwimShare) + new Vector3(air.Push.X, 0, air.Push.Z);
        MoveAside(new Vector3(move.X * elapsed, 0, 0), solids);
        MoveAside(new Vector3(0, 0, move.Z * elapsed), solids);
        MoveUp((((before + _velocity.Y) / 2) + air.Push.Y) * elapsed, solids);
        // keeps a jump for the surface, which lets the hero leap out of the water
        (_hasSecondJump, _isRising) = (true, false);
    }

    private void Run(Vector2 move, float elapsed)
    {
        if (move.LengthSquared() > 1)
        {
            move.Normalize();
        }

        // answers fast on the ground and in a glide, which is long enough to steer, and keeps some of the run in a jump
        var answer = 1 - MathF.Exp(-(IsSwimming ? 5 : IsGliding ? 14 : IsGrounded ? 14 * grip : 6) * elapsed);
        _velocity.X = MathHelper.Lerp(_velocity.X, move.X * Speed, answer);
        _velocity.Z = MathHelper.Lerp(_velocity.Z, move.Y * Speed, answer);
        if (move.LengthSquared() > 0.01f)
        {
            var turn = MathHelper.WrapAngle(MathF.Atan2(-move.X, -move.Y) - Heading);
            Heading = MathHelper.WrapAngle(Heading + (turn * (1 - MathF.Exp(-14 * elapsed))));
        }
    }

    private void Jump(Orders orders)
    {
        var canJump = IsGrounded || (_airTime < LateJumpTime && !_isRising);
        if (canJump && _wishTime < EarlyJumpTime)
        {
            Leap(JumpSpeed);
            HasLeftGround = true;
        }
        else if (orders.IsJumpPressed && _hasSecondJump)
        {
            _hasSecondJump = false;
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
        _velocity.Y = speed;
        (_isRising, HasJumped, IsGrounded, _wishTime) = (true, true, false, float.MaxValue);
    }

    private void MoveAside(Vector3 move, IReadOnlyList<BoundingBox> solids)
    {
        var bounds = GetBounds(Position + move);
        foreach (var solid in solids)
        {
            // ignores the ground under the feet
            if (!IsOver(bounds, solid) || bounds.Min.Y >= solid.Max.Y - 0.05f || bounds.Max.Y <= solid.Min.Y)
            {
                continue;
            }

            // lets the hero out when a platform comes back around it
            if (IsOver(Bounds, solid))
            {
                continue;
            }

            if (move.X != 0)
            {
                _velocity.X = 0;
            }
            else
            {
                _velocity.Z = 0;
            }

            return;
        }

        Position += move;
    }

    private void MoveUp(float move, IReadOnlyList<BoundingBox> solids)
    {
        var wasGrounded = IsGrounded;
        var target = Position.Y + move;
        IsGrounded = false;
        foreach (var solid in solids.Where(solid => IsOver(Bounds, solid)))
        {
            // looks at the whole way down, because a fast fall could pass through a thin platform
            if (move <= 0 && Position.Y >= solid.Max.Y - 0.12f && target <= solid.Max.Y)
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

        Position = new Vector3(Position.X, target, Position.Z);
        if (IsGrounded)
        {
            LandingSpeed = wasGrounded ? 0 : -_velocity.Y;
            _velocity.Y = 0;
            (_hasSecondJump, _isRising, IsGliding) = (true, false, false);
        }
    }
}
