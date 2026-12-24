using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Keeps a car out of the walls, the posts and the other cars.
/// </summary>
public static class Contact
{
    public const float Radius = 1.0f;

    // is half of the real width, because two cars that race pass each other closely
    private const float CarRadius = 0.93f;

    // puts two circles in the car, because one alone is too wide or too short
    public const float CircleOffset = 1.25f;

    // adds a small circle in each corner, which would sink into a wall without it. The first number is the end of the car: 1 for the nose, and -1 for the tail
    private static readonly (float End, float Right, float Radius)[] s_circles =
    [
        (1, 0, Radius), (-1, 0, Radius), (1, 0.43f, 0.5f), (1, -0.43f, 0.5f), (-1, 0.43f, 0.5f), (-1, -0.43f, 0.5f)
    ];

    public static void Move(Car car, Pedals pedals, Circuit circuit, float progress, float elapsed)
    {
        Move(car, pedals, (place, radius) => circuit.FindWayBack(place, radius, progress), elapsed);
    }

    /// <summary>
    /// Moves the car in the open city.
    /// </summary>
    public static void Move(Car car, Pedals pedals, Obstacles obstacles, float elapsed, Pavement? pavement = null)
    {
        // goes less than the smallest circle at once, because a fast car would jump over a thin wall
        var steps = Math.Max(1, (int)MathF.Ceiling(car.Velocity.Length() * elapsed / 0.4f));
        for (var i = 0; i < steps; i++)
        {
            Move(car, pedals, obstacles.FindWayBack, elapsed / steps);
            if (pavement is not null)
            {
                car.Follow(pavement);
            }
        }
    }

    /// <summary>
    /// Pushes two cars apart, and shares their speed as two real masses do.
    /// </summary>
    /// <param name="longReach">How far the last circle of the second car is from its middle, which is more for a bus. The length of the car gives it otherwise.</param>
    public static void Collide(Car one, Car two, float? longReach = null)
    {
        var (own, reach) = (one.Setup.HalfLength - Radius, longReach ?? two.Setup.HalfLength - Radius);
        if (Vector2.DistanceSquared(one.Position, two.Position) > MathF.Pow(reach + 3.75f, 2))
        {
            return;
        }

        var share = two.Setup.Mass / (one.Setup.Mass + two.Setup.Mass);
        // puts the circles close enough, so that no car goes through the middle of a long one
        var count = Math.Max(2, (int)MathF.Ceiling(2 * reach / (2 * CircleOffset)) + 1);
        for (var i = 0; i < 2 * count; i++)
        {
            var (first, second) = (i < count ? own : -own, reach - (2 * reach * (i % count) / (count - 1)));
            var gap = two.Position + (two.Forward * second) - one.Position - (one.Forward * first);
            var distance = gap.Length();
            if (distance is >= 2 * CarRadius or 0)
            {
                continue;
            }

            var normal = gap / distance;
            var push = (2 * CarRadius) - distance;
            one.Position -= normal * push * share;
            two.Position += normal * push * (1 - share);
            var closing = Vector2.Dot(one.Velocity - two.Velocity, normal);
            if (closing <= 0)
            {
                continue;
            }

            one.Velocity -= normal * closing * 1.2f * share;
            two.Velocity += normal * closing * 1.2f * (1 - share);
            (one.LastHit, two.LastHit) = (MathF.Max(one.LastHit, closing), MathF.Max(two.LastHit, closing));
            var turn = MathF.Min(0.5f, closing * 0.06f);
            one.Spin(-Vector2.Dot(normal, one.Right) * MathF.Sign(first) * turn);
            two.Spin(Vector2.Dot(normal, two.Right) * MathF.Sign(second) * turn);
        }
    }

    private static void Move(Car car, Pedals pedals, Func<Vector2, float, Vector2?> findWayBack, float elapsed)
    {
        car.Update(pedals, elapsed);
        foreach (var (end, right, radius) in s_circles)
        {
            var ahead = end * (car.Setup.HalfLength - radius);
            if (findWayBack(car.Position + (car.Forward * ahead) + (car.Right * right), radius) is { } way)
            {
                Hit(car, way, ahead);
            }
        }
    }

    /// <summary>
    /// Pushes the car out of a wall. It keeps the speed along the wall, so that a light touch is not the end of a lap.
    /// </summary>
    private static void Hit(Car car, Vector2 way, float offset)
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
}
