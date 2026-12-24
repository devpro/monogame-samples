using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// Moves the cars between the walls of the city, and keeps them out of each other.
/// </summary>
public static class Contact
{
    private const float Radius = 0.95f;

    // puts two circles in each car, because one alone is too wide or too short
    private const float CircleOffset = 1.15f;

    public static void Move(Car car, Pedals pedals, float elapsed)
    {
        car.Surface = Streets.GetExcess(car.Position) > -0.5f ? Surface.Pavement : Surface.Road;
        car.Update(pedals, elapsed);
        foreach (var offset in new[] { CircleOffset, -CircleOffset })
        {
            if (Streets.FindWayBack(car.Position + (car.Forward * offset), Radius) is { } way)
            {
                Hit(car, way, offset);
            }
        }
    }

    /// <summary>
    /// Pushes a car out of a wall. It keeps the speed along the wall, so that a light touch is not the end of a race.
    /// </summary>
    public static void Hit(Car car, Vector2 way, float offset = 0)
    {
        var normal = Vector2.Normalize(way);
        car.Position += way;
        var into = Vector2.Dot(car.Velocity, normal);
        if (into < 0)
        {
            car.LastHit = MathF.Max(car.LastHit, -into);
            var along = car.Velocity - (normal * into);
            car.Velocity = (along * (1 - MathF.Min(0.3f, -into * 0.012f))) - (normal * into * 0.15f);
            // turns the nose along the wall
            car.Spin(Vector2.Dot(normal, car.Right) * MathF.Sign(offset) * MathF.Min(1.2f, -into * 0.12f));
        }
    }

    public static void Separate(IReadOnlyList<Car> cars)
    {
        for (var i = 0; i < cars.Count; i++)
        {
            for (var j = i + 1; j < cars.Count; j++)
            {
                if (Vector2.DistanceSquared(cars[i].Position, cars[j].Position) < 36)
                {
                    Separate(cars[i], cars[j]);
                }
            }
        }
    }

    private static void Separate(Car first, Car second)
    {
        foreach (var one in new[] { CircleOffset, -CircleOffset })
        {
            foreach (var other in new[] { CircleOffset, -CircleOffset })
            {
                var offset = second.Position + (second.Forward * other) - first.Position - (first.Forward * one);
                var overlap = (2 * Radius) - offset.Length();
                if (overlap <= 0 || offset == Vector2.Zero)
                {
                    continue;
                }

                var normal = Vector2.Normalize(offset);
                var share = second.Setup.Mass / (first.Setup.Mass + second.Setup.Mass);
                first.Position -= normal * overlap * share;
                second.Position += normal * overlap * (1 - share);
                var closing = Vector2.Dot(first.Velocity - second.Velocity, normal);
                if (closing > 0)
                {
                    first.Velocity -= normal * closing * share * 1.15f;
                    second.Velocity += normal * closing * (1 - share) * 1.15f;
                    first.LastHit = MathF.Max(first.LastHit, closing);
                    second.LastHit = MathF.Max(second.LastHit, closing);
                }
            }
        }
    }
}
