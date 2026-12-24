namespace WindyCity;

/// <summary>
/// Gives the force of the two tyres of an axle. Braking, power and turning share one grip, so that a wheel that locks or spins no longer steers.
/// </summary>
public static class Tyre
{
    /// <summary>
    /// Is the part of its speed by which a wheel turns too slowly or too fast at the best grip.
    /// </summary>
    public const float BestSpin = 0.1f;

    /// <summary>
    /// Is the best angle between the wheel and its way, in radians.
    /// </summary>
    public const float BestAngle = 0.13f;

    // leaves 85 % of the grip in a full slide, so that a slide can be held and caught
    private const float Shape = 1.354f;
    private const float Stiffness = 2.3f;

    // keeps the numbers calm when the car hardly moves
    private const float SlowSpeed = 3;

    /// <param name="along">The speed of the road along the wheel, in meters per second.</param>
    /// <param name="across">The speed of the axle to its right.</param>
    /// <param name="spin">The speed of the tread of the wheel.</param>
    /// <param name="grip">The largest force.</param>
    /// <returns>The force ahead and to the right, and how much the tyre slides, where 1 is the best grip.</returns>
    public static (float Ahead, float Right, float Slide) GetForce(float along, float across, float spin, float grip)
    {
        var pace = MathF.Max(SlowSpeed, MathF.Max(MathF.Abs(along), MathF.Abs(spin)));
        var (push, turn) = ((spin - along) / pace, -across / pace);
        var slide = MathF.Sqrt(MathF.Pow(push / BestSpin, 2) + MathF.Pow(turn / BestAngle, 2));
        if (slide < 0.0001f)
        {
            return (0, 0, 0);
        }

        var force = grip * MathF.Sin(Shape * MathF.Atan(Stiffness * slide));
        // follows the shape of the tyre under the limit, and simply rubs against the way of the slide far over it
        var (x, y) = (push / BestSpin / slide, turn / BestAngle / slide);
        var length = MathF.Sqrt((push * push) + (turn * turn));
        var share = Math.Clamp((slide - 1) / 3, 0, 1);
        (x, y) = (x + (((push / length) - x) * share), y + (((turn / length) - y) * share));
        var unit = MathF.Sqrt((x * x) + (y * y));
        return (force * x / unit, force * y / unit, slide);
    }
}
