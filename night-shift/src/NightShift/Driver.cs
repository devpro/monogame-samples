using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// Drives a car on its own: follows the fast line, brakes in time, and goes around the others.
/// </summary>
public sealed class Driver(Route route, CarSetup setup, float skill)
{
    private const float LookTime = 0.42f;

    private readonly SpeedPlan _plan = new(route, setup, skill);
    private float _side;

    /// <summary>
    /// Gets or sets how hard the driver pushes, where 1 is the best that the driver can do.
    /// </summary>
    public float Pace { get; set; } = 1;

    public Pedals Drive(Car car, float progress, IEnumerable<Car> others, float elapsed)
    {
        _side = MathHelper.Lerp(_side, FindFreeSide(car, progress, others), 1 - MathF.Exp(-2.5f * elapsed));
        var look = 5 + (MathF.Abs(car.Speed) * LookTime);
        var target = GetTarget(progress + (look / Route.Spacing));
        var offset = target - car.Position;
        var ahead = Vector2.Dot(offset, car.Forward);
        var right = Vector2.Dot(offset, car.Right);
        // finds the circle that leads to the target
        var curve = 2 * right / MathF.Max(offset.LengthSquared(), 1);
        var angle = MathF.Atan(CarSetup.Wheelbase * curve) + (curve * car.Speed * car.Speed * 0.0014f);
        var steering = ahead < 0 ? MathF.Sign(right) : MathHelper.Clamp(angle / car.GetSteeringLimit() * 1.25f, -1, 1);

        var wished = _plan.GetSpeed((int)MathF.Round(progress + (car.Speed * 0.1f / Route.Spacing))) * Pace;
        var error = wished - car.Speed;
        return error < -0.6f ? new Pedals(0, MathHelper.Clamp(-error / 3, 0.15f, 1), steering)
            : new Pedals(MathHelper.Clamp(0.25f + (error / 2), 0, (0.35f + (0.65f * skill)) * Pace), 0, steering);
    }

    private Vector2 GetTarget(float progress)
    {
        var index = (int)MathF.Floor(progress);
        // goes straight on after the end of an open way
        if (!route.IsClosed && index >= route.Count - 1)
        {
            return route.GetAny(index);
        }

        var point = Vector2.Lerp(route.GetLine(index), route.GetLine(index + 1), progress - index);
        var side = MathHelper.Clamp(Vector2.Dot(point - route.GetCenter(index), route.GetRight(index)) + _side, -Route.HalfWidth + 1.5f, Route.HalfWidth - 1.5f);
        return route.GetCenter(index) + (route.GetRight(index) * side) + (route.GetForward(index) * (progress - index) * Route.Spacing);
    }

    /// <summary>
    /// Chooses the wider side of a slower car ahead.
    /// </summary>
    private float FindFreeSide(Car car, float progress, IEnumerable<Car> others)
    {
        foreach (var other in others)
        {
            var offset = other.Position - car.Position;
            var ahead = Vector2.Dot(offset, car.Forward);
            var right = Vector2.Dot(offset, car.Right);
            if (ahead is > 0 and < 22 && MathF.Abs(right) < 2.6f && other.Speed < car.Speed + 1.5f)
            {
                var index = (int)progress;
                var place = Vector2.Dot(other.Position - route.GetCenter(index), route.GetRight(index));
                return place > 0 ? -3.6f : 3.6f;
            }
        }

        return 0;
    }
}
