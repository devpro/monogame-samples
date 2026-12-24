using Microsoft.Xna.Framework;

namespace WindyCity;

public enum LightColor
{
    Green,
    Yellow,
    Red
}

/// <summary>
/// Switches the traffic lights. The two streets of a crossing take turns, with a moment of red for both.
/// </summary>
public static class TrafficLights
{
    public const float Cycle = 30;

    private const float Green = 11.5f;
    private const float Yellow = 2;

    public static LightColor Get(Junction junction, Vector2 direction, float time)
    {
        // starts later from one crossing to the next, so that the whole city never changes at once
        var delay = ((junction.Center.X + junction.Center.Y) / 11) + (MathF.Abs(direction.X) > MathF.Abs(direction.Y) ? Cycle / 2 : 0);
        var moment = (((time + delay) % Cycle) + Cycle) % Cycle;
        return moment < Green ? LightColor.Green : moment < Green + Yellow ? LightColor.Yellow : LightColor.Red;
    }
}
