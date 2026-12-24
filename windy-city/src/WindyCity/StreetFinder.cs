using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Finds the street where a car is, and the place to which it can go back.
/// </summary>
public sealed class StreetFinder(IReadOnlyList<Street> streets)
{
    private readonly (Vector2 Place, Vector2 Way, Street Street)[] _spots =
    [
        .. streets.SelectMany(street =>
        {
            var points = Lines.Resample(street.Points, 5, false);
            return Enumerable.Range(0, Math.Max(0, points.Count - 1)).Select(i => (points[i], points[i + 1] - points[i], street)).Where(spot => spot.Item2.LengthSquared() > 0.01f);
        })
    ];

    /// <summary>
    /// Gets the name of the street under a place, or null beside the streets.
    /// </summary>
    public string? FindName(Vector2 position)
    {
        var (best, name) = (float.MaxValue, (string?)null);
        foreach (var (place, _, street) in _spots)
        {
            var distance = Vector2.DistanceSquared(place, position);
            if (distance < best && street.Name is not null && distance < MathF.Pow((street.Width / 2) + 5, 2))
            {
                (best, name) = (distance, street.Name);
            }
        }

        return name;
    }

    /// <summary>
    /// Finds the nearest place on a street where a car has room. It looks along the street, as near as possible to the last heading.
    /// </summary>
    public (Vector2 Place, float Heading) FindFreePlace(Vector2 position, float heading, Obstacles obstacles)
    {
        var (place, way, _) = _spots.OrderBy(spot => Vector2.DistanceSquared(spot.Place, position)).First(spot =>
        {
            var along = Vector2.Normalize(spot.Way) * Contact.CircleOffset;
            return new[] { along, Vector2.Zero, -along }.All(offset => obstacles.FindWayBack(spot.Place + offset, 1.4f) is null);
        });
        return (place, Car.GetHeading(Vector2.Dot(way, Car.GetForward(heading)) < 0 ? -way : way));
    }
}
