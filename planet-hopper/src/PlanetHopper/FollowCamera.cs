using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// Follows the hero from behind. The player turns it, and it comes back behind the hero by itself, slowly.
/// </summary>
public sealed class FollowCamera
{
    private const float Distance = 8.5f;
    private const float MinPitch = -0.15f;
    private const float MaxPitch = 1.2f;
    private const float RestPitch = 0.36f;
    private const float FreeTime = 1.2f;

    private Vector3 _focus;
    private float _pitch = RestPitch;
    private float _lift;
    private float _distance = Distance;
    private float _sinceTurn = FreeTime;

    public FollowCamera(Vector3 hero)
    {
        Reset(hero);
    }

    /// <summary>
    /// Gets the direction of the view on the ground. Zero looks at -Z.
    /// </summary>
    public float Yaw { get; private set; }

    /// <summary>
    /// Gets the angle of the view to the ground, with the help that passes over a giant.
    /// </summary>
    public float Pitch => _pitch + _lift;

    public Vector3 Focus => _focus;

    public Vector3 Position => _focus - (GetForward() * _distance);

    public void Reset(Vector3 hero)
    {
        _focus = hero + new Vector3(0, 1.3f, 0);
    }

    /// <summary>
    /// Turns a direction of the stick or the keys into a direction on the ground, as the player sees it.
    /// </summary>
    public Vector2 ToGround(Vector2 move)
    {
        var forward = new Vector2(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        return (forward * move.Y) + (new Vector2(-forward.Y, forward.X) * move.X);
    }

    public void Update(Hero hero, Vector2 turn, IReadOnlyList<BoundingBox> solids, float elapsed, BoundingBox? giant = null)
    {
        Yaw = MathHelper.WrapAngle(Yaw + turn.X);
        _pitch = MathHelper.Clamp(_pitch - turn.Y, MinPitch, MaxPitch);
        _sinceTurn = turn.LengthSquared() > 0.0000001f ? 0 : _sinceTurn + elapsed;

        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length() / Hero.Speed;
        if (_sinceTurn > FreeTime && speed > 0.2f)
        {
            // does not turn when the hero runs to the camera, because the view would spin
            var side = MathF.Sin(MathHelper.WrapAngle(hero.Heading - Yaw));
            Yaw = MathHelper.WrapAngle(Yaw + (side * speed * 0.9f * elapsed));
            _pitch = MathHelper.Lerp(_pitch, RestPitch, 1 - MathF.Exp(-0.8f * elapsed));
        }

        // follows a jump softly, because a view that goes up and down each time is tiring
        var target = hero.Position + new Vector3(0, 1.3f, 0);
        var isFar = target.Y < _focus.Y - 1.5f || target.Y > _focus.Y + 3;
        var rise = hero.IsGrounded || hero.IsSwimming || isFar ? 7 : 1.6f;
        _focus = new Vector3(
            MathHelper.Lerp(_focus.X, target.X, 1 - MathF.Exp(-14 * elapsed)),
            MathHelper.Lerp(_focus.Y, target.Y, 1 - MathF.Exp(-rise * elapsed)),
            MathHelper.Lerp(_focus.Z, target.Z, 1 - MathF.Exp(-14 * elapsed)));

        // looks from above when a giant hides the hero, because a camera between them would be too near
        var isHidden = giant is { } body && new Ray(_focus, -GetForward(_pitch)).Intersects(body) < Distance;
        _lift = MathHelper.Lerp(_lift, isHidden ? MaxPitch - _pitch : 0, 1 - MathF.Exp(-4 * elapsed));

        // comes nearer at once when something is in the way, and goes back slowly
        var free = MeasureView(solids);
        _distance = free < _distance ? free : MathHelper.Lerp(_distance, free, 1 - MathF.Exp(-3 * elapsed));
    }

    private Vector3 GetForward()
    {
        return GetForward(Pitch);
    }

    private Vector3 GetForward(float pitch)
    {
        return new Vector3(-MathF.Sin(Yaw) * MathF.Cos(pitch), -MathF.Sin(pitch), -MathF.Cos(Yaw) * MathF.Cos(pitch));
    }

    private float MeasureView(IReadOnlyList<BoundingBox> solids)
    {
        const float margin = 0.3f;
        var ray = new Ray(_focus, -GetForward());
        var distance = Distance;
        foreach (var solid in solids)
        {
            var wide = new BoundingBox(solid.Min - new Vector3(margin), solid.Max + new Vector3(margin));
            // ignores what is around the hero, which cannot hide it
            if (wide.Contains(_focus) == ContainmentType.Disjoint && ray.Intersects(wide) is { } hit)
            {
                distance = MathF.Min(distance, hit);
            }
        }

        return MathF.Max(1, distance);
    }
}
