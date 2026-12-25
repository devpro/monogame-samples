using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Follows the knight from behind, a little late, and stays out of the walls and of the ground.
/// </summary>
public sealed class FollowCamera(float heading)
{
    private const float Distance = 4.6f;
    private const float Height = 1.55f;

    // stands back and looks over the shoulder in a fight, or the knight would hide his foe
    private const float WatchDistance = 5.9f;
    private const float WatchHeight = 1.95f;
    private const float WatchSide = 0.75f;
    private const float WatchPitch = 0.27f;

    // looks more level at a foe far away, who would else stand at the top of the picture
    private const float FarPitch = 0.09f;

    // comes closer and to the side during a stab
    private const float StabDistance = 3.4f;
    private const float StabSide = 0.95f;

    private Vector3? _focus;
    private float _distance = Distance;
    private float _watch;
    private float _close;
    private bool _isWatching;

    /// <summary>
    /// Gets the direction of the look on the ground, with the same zero as the knight.
    /// </summary>
    public float Heading { get; private set; } = heading;

    /// <summary>
    /// Gets how far the camera looks down, in radians.
    /// </summary>
    public float Pitch { get; private set; } = 0.1f;

    public Vector3 Eye { get; private set; }

    /// <summary>
    /// Tells if the camera is so close that it would look through the armour.
    /// </summary>
    public bool IsInsideKnight => _distance < 0.75f;

    public Vector3 Focus => _focus ?? Vector3.Zero;

    public Vector3 Forward => new(MathF.Sin(Heading) * MathF.Cos(Pitch), -MathF.Sin(Pitch), MathF.Cos(Heading) * MathF.Cos(Pitch));

    public void Turn(float across, float down)
    {
        Heading = MathHelper.WrapAngle(Heading + across);
        Pitch = MathHelper.Clamp(Pitch + down, -0.55f, 1.1f);
    }

    /// <summary>
    /// Turns slowly to a direction, for example to the back of the knight.
    /// </summary>
    public void TurnTo(float goal, float most)
    {
        Heading = MathHelper.WrapAngle(Heading + MathHelper.Clamp(MathHelper.WrapAngle(goal - Heading), -most, most));
    }

    /// <summary>
    /// Keeps a foe in view, softly.
    /// </summary>
    public void Watch(Vector3 foe, float elapsed)
    {
        var way = foe - Focus;
        var share = 1 - MathF.Exp(-elapsed * 6);
        Heading = MathHelper.WrapAngle(Heading + (MathHelper.WrapAngle(MathF.Atan2(way.X, way.Z) - Heading) * share));
        var distance = MathF.Max(1, new Vector2(way.X, way.Z).Length());
        // follows the height of a foe on a hill, but less when he is close
        var pitch = MathHelper.Lerp(WatchPitch, FarPitch - MathF.Atan2(way.Y + Height, distance), Land.Ease(5, 20, distance));
        Pitch = MathHelper.Lerp(Pitch, MathHelper.Clamp(pitch, -0.4f, 0.6f), share);
        _isWatching = true;
    }

    public void Step(float elapsed, Vector3 knight, Obstacles obstacles, bool isLow = false, bool isClose = false)
    {
        _close = MathHelper.Lerp(_close, isClose ? 1 : 0, 1 - MathF.Exp(-elapsed * 3.5f));
        _watch = MathHelper.Lerp(_watch, _isWatching ? 1 : 0, 1 - MathF.Exp(-elapsed * 4));
        _isWatching = false;
        var goal = knight + new Vector3(0, MathHelper.Lerp(Height, WatchHeight, _watch) - (isLow ? 0.35f : 0), 0);
        var side = new Vector3(-MathF.Cos(Heading), 0, MathF.Sin(Heading)) * MathHelper.Lerp(WatchSide * _watch, StabSide, _close);
        if (!obstacles.Contains(new Vector2(goal.X + side.X, goal.Z + side.Z), 0.3f))
        {
            goal += side;
        }
        _focus = _focus is { } focus ? Vector3.Lerp(focus, goal, 1 - MathF.Exp(-elapsed * 11)) : goal;

        var most = MathHelper.Lerp(MathHelper.Lerp(Distance, WatchDistance, _watch), StabDistance, _close);
        var free = most;
        for (var length = 0.2f; length <= most; length += 0.1f)
        {
            var place = Focus - (Forward * length);
            if (obstacles.Contains(new Vector2(place.X, place.Z), 0.25f) || place.Y < Land.GetFloor(place.X, place.Z) + 0.3f
                || (Depths.Contains(place.X) && place.Y > Depths.GetCeiling(place.X, place.Z) - 0.25f))
            {
                free = length - 0.1f;
                break;
            }
        }

        // comes close at once, but goes back slowly, so that a thin post does not make the picture jump twice
        _distance = free < _distance ? free : MathF.Min(free, _distance + (elapsed * 3));
        var eye = Focus - (Forward * _distance);
        Eye = eye with { Y = MathF.Max(eye.Y, Land.GetFloor(eye.X, eye.Z) + 0.3f) };
    }
}
