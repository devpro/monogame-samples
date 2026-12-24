using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Follows the fast line and brakes in time, for the rivals and the tests.
/// </summary>
public static class Driver
{
    private const float LookTime = 0.4f;

    /// <param name="pace">The part of the speed of the fast line that the driver dares.</param>
    /// <param name="aside">The distance to the right of the fast line, to pass another car.</param>
    public static Pedals Drive(Car car, Circuit circuit, float progress, float pace = 0.94f, float aside = 0)
    {
        var look = progress + ((6 + (car.Speed * LookTime)) / Circuit.Spacing);
        var index = (int)MathF.Floor(look);
        var line = Vector2.Lerp(circuit.GetLine(index), circuit.GetLine(index + 1), look - index);
        var (side, limit) = (circuit.GetSide(line, look), circuit.GetHalfWidth(index) - 1.7f);
        var offset = line + (circuit.GetRight(index) * (MathHelper.Clamp(side + aside, -limit, limit) - side)) - car.Position;
        // finds the circle that leads to the target
        var curve = 2 * Vector2.Dot(offset, car.Right) / MathF.Max(offset.LengthSquared(), 1);
        var angle = MathF.Atan(CarSpec.Wheelbase * curve) + (curve * car.Speed * car.Speed * 0.0014f);
        var steering = MathHelper.Clamp(angle / car.GetSteeringLimit() * 1.25f, -1, 1);
        var error = (circuit.GetSpeed((int)MathF.Round(progress + (car.Speed * 0.1f / Circuit.Spacing))) * pace) - car.Speed;
        return error < -0.6f ? new Pedals(0, MathHelper.Clamp(-error / 3, 0.15f, 1), steering) : new Pedals(MathHelper.Clamp(0.25f + (error / 2), 0, 1), 0, steering);
    }
}
