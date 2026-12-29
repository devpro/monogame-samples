using Microsoft.Xna.Framework;

namespace LanternSky;

/// <summary>
/// What the pilot asks for. The turn goes from -1 on the left to 1 on the right, and the climb from -1 down to 1 up.
/// </summary>
public readonly record struct Controls(float Turn, float Climb, bool IsFast, bool IsSlow, bool IsFiring, bool IsRolling = false, Sight? Sight = null);

/// <summary>
/// The line from the eye of the pilot through the sight, for a pilot who aims without the help of the ship.
/// </summary>
public readonly record struct Sight(Vector3 Eye, Vector3 Way);

/// <summary>
/// Moves the ship. It always flies ahead and finds its level by itself, so that nobody has to hold it in the air.
/// </summary>
public sealed class Flight
{
    public const float Cruise = 78;
    public const float Fast = 175;
    public const float Slow = 42;

    /// <summary>The least height over the ground.</summary>
    public const float Clearance = 5;

    /// <summary>The height where the ship turns down. It is over the highest mountain.</summary>
    public const float Ceiling = 860;

    private const float TurnRate = 0.95f;
    private const float ClimbRate = 1.15f;
    private const float SteepestClimb = 0.95f;
    private const float RollLimit = 1.12f;

    // starts to lift the nose at this height, so that a low flight is safe and still feels fast
    private const float Cushion = 13;

    // is how steep the ground must come up to hurt the ship
    private const float HardHit = 62;

    private const float RollTime = 0.62f;
    private const float RollPause = 0.75f;
    private const float RollWidth = 26;

    private float _rollTime;
    private float _rollWait;
    private int _rollSide = 1;
    private float _turn;
    private float _climb;
    private bool _isEmpty;

    public Flight(Vector3 position, float yaw)
    {
        (Position, Yaw) = (position, yaw);
    }

    public Vector3 Position { get; private set; }

    public float Yaw { get; private set; }

    public float Pitch { get; private set; }

    /// <summary>
    /// Gets how far the ship leans, which is positive to the right.
    /// </summary>
    public float Roll { get; private set; }

    public float Speed { get; private set; } = Cruise;

    /// <summary>
    /// Gets what is left for the fast flight, from 0 to 1.
    /// </summary>
    public float Boost { get; private set; } = 1;

    public bool IsBoosting { get; private set; }

    /// <summary>
    /// Gets if the ship turns around itself, when nothing can hit it.
    /// </summary>
    public bool IsRolling => _rollTime > 0;

    public Vector3 Forward => GetForward(Yaw, Pitch);

    public Matrix World => Matrix.CreateRotationZ(-Roll - GetSpin()) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(Yaw) * Matrix.CreateTranslation(Position);

    public static Vector3 GetForward(float yaw, float pitch)
    {
        return new Vector3(-MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));
    }

    /// <summary>
    /// Flies on. Tells if the ship hit the ground hard.
    /// </summary>
    public bool Step(Controls controls, Land land, float elapsed)
    {
        var turn = MathHelper.Clamp(controls.Turn, -1, 1);
        var climb = MathHelper.Clamp(controls.Climb, -1, 1);
        (turn, climb) = StayInside(turn, climb);
        _turn = MathHelper.Lerp(_turn, turn, 1 - MathF.Exp(-5 * elapsed));
        _climb = MathHelper.Lerp(_climb, climb, 1 - MathF.Exp(-6 * elapsed));

        ChooseSpeed(controls, elapsed);
        // turns more slowly at a high speed, but not as much as a real wing would
        var agility = MathHelper.Lerp(1.15f, 0.8f, MathHelper.Clamp((Speed - Slow) / (Fast - Slow), 0, 1));
        Yaw = MathHelper.WrapAngle(Yaw - (_turn * TurnRate * agility * elapsed));
        // goes back to a level flight when the pilot lets go
        var level = MathF.Abs(climb) < 0.05f ? -Pitch * 0.9f : 0;
        Pitch = MathHelper.Clamp(Pitch + (((_climb * ClimbRate * agility) + level) * elapsed), -SteepestClimb, SteepestClimb);
        Roll = MathHelper.Lerp(Roll, _turn * RollLimit, 1 - MathF.Exp(-4.5f * elapsed));
        Position += Forward * Speed * elapsed;
        _rollWait = MathF.Max(0, _rollWait - elapsed);
        if (IsRolling)
        {
            var time = MathF.Min(elapsed, _rollTime);
            Position += new Vector3(MathF.Cos(Yaw), 0, -MathF.Sin(Yaw)) * (_rollSide * RollWidth * time / RollTime);
            _rollTime -= time;
        }

        return MeetGround(land, elapsed);
    }

    /// <summary>
    /// Starts a roll to the side of the turn, and tells if the ship is ready for it.
    /// </summary>
    public bool StartRoll(float turn)
    {
        if (IsRolling || _rollWait > 0)
        {
            return false;
        }

        _rollSide = turn < 0 ? -1 : 1;
        (_rollTime, _rollWait) = (RollTime, RollTime + RollPause);
        return true;
    }

    private float GetSpin()
    {
        return IsRolling ? _rollSide * MathHelper.TwoPi * Noise.Smooth(1 - (_rollTime / RollTime)) : 0;
    }

    /// <summary>
    /// Moves the ship out of a thing.
    /// </summary>
    public void Push(Vector3 position)
    {
        Position = position;
    }

    public void Refill(float share)
    {
        Boost = MathF.Min(1, Boost + share);
    }

    private (float Turn, float Climb) StayInside(float turn, float climb)
    {
        var place = new Vector2(Position.X, Position.Z);
        if (place.Length() > Land.Border)
        {
            // turns the ship back to the middle by the shorter way
            var home = MathF.Atan2(Position.X, Position.Z);
            var away = MathHelper.WrapAngle(home - Yaw);
            turn = MathF.Abs(away) < 0.5f ? turn : -MathF.Sign(away);
        }

        // bends the nose down under the ceiling, before the ship reaches it
        var room = (Ceiling - Position.Y) / 180;
        return (turn, room < 1 && Pitch > room * 0.5f ? -1 : climb);
    }

    private void ChooseSpeed(Controls controls, float elapsed)
    {
        // waits for a part of the energy after the end of it, or the engine would stutter
        _isEmpty = Boost <= 0 || (_isEmpty && Boost < 0.25f);
        IsBoosting = controls.IsFast && !_isEmpty;
        Boost = MathHelper.Clamp(Boost + ((IsBoosting ? -0.2f : 0.16f) * elapsed), 0, 1);
        var wished = IsBoosting ? Fast : controls.IsSlow ? Slow : Cruise;
        Speed = MathHelper.Lerp(Speed, wished, 1 - MathF.Exp((wished > Speed ? -1.8f : -1.1f) * elapsed));
    }

    private bool MeetGround(Land land, float elapsed)
    {
        var place = new Vector2(Position.X, Position.Z);
        var floor = land.GetFloor(place) + Clearance;
        // looks a moment ahead, because the ground can rise faster than the nose
        var ahead = place + (new Vector2(Forward.X, Forward.Z) * Speed * 0.55f);
        var rise = land.GetFloor(ahead) + Clearance - Position.Y;
        var low = MathF.Max(rise, floor + Cushion - Position.Y);
        if (low > 0)
        {
            Pitch = MathF.Min(SteepestClimb, Pitch + (MathF.Min(2.4f, low * 0.14f) * elapsed));
        }

        if (Position.Y >= floor)
        {
            return false;
        }

        var isHard = floor - Position.Y > HardHit * elapsed;
        Position = new Vector3(Position.X, floor, Position.Z);
        Pitch = MathF.Max(Pitch, isHard ? 0.55f : 0.02f);
        if (isHard)
        {
            Speed *= 0.75f;
        }

        return isHard;
    }
}
