using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Finds where people can walk: beside the streets, away from the houses, the posts, the water and the race.
/// </summary>
public sealed class Pavements
{
    public const float Spacing = 1.5f;

    private const float CellSize = 60;

    // is the middle of the pavement, measured from the kerb: the lamps stand nearer to the road
    private const float Middle = 2.6f;
    private const float Room = 1;
    private const int Shortest = 12;

    private readonly Dictionary<Point, List<Vector2[]>> _rings = [];

    /// <param name="circuit">The track to leave free, or null.</param>
    public Pavements(CityMap map, CityBuilder city, Circuit? circuit)
    {
        foreach (var ring in map.Buildings.Where(building => building.Base < 3).Select(building => building.Outline).Concat(city.Water))
        {
            var (low, high) = (GetKey(ring.Aggregate(Vector2.Min)), GetKey(ring.Aggregate(Vector2.Max)));
            for (var x = low.X; x <= high.X; x++)
            {
                for (var y = low.Y; y <= high.Y; y++)
                {
                    if (!_rings.TryGetValue(new Point(x, y), out var found))
                    {
                        _rings[new Point(x, y)] = found = [];
                    }

                    found.Add(ring);
                }
            }
        }

        Walks =
        [
            .. map.Streets.Where(street => street.Width > 5 && !street.IsBridge).AsParallel().AsOrdered().SelectMany(street => new[] { -1, 1 }.SelectMany(side => FindWalks(street, side)))
        ];
        if (circuit is null)
        {
            return;
        }

        Stands =
        [
            .. Enumerable.Range(0, circuit.Count).SelectMany(i => new[] { -1, 1 }.Select(side => (Place: circuit.GetCenter(i) + (circuit.GetRight(i) * side * (circuit.GetHalfWidth(i) + 2.3f)), Look: circuit.GetRight(i) * -side)))
                .Where(stand => IsFree(stand.Place, 0.7f))
        ];

        IEnumerable<Vector2[]> FindWalks(Street street, int side)
        {
            var points = Lines.Resample(street.Points, Spacing, false);
            var walk = new List<Vector2>();
            for (var i = 0; i < points.Count - 1; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                var place = points[i] + (new Vector2(-way.Y, way.X) * side * ((street.Width / 2) + Middle));
                // starts another walk after a sharp bend, where the line would jump
                if (IsFree(place, Room) && (walk.Count == 0 || Vector2.Distance(walk[^1], place) < Spacing * 2.5f))
                {
                    walk.Add(place);
                    continue;
                }

                if (walk.Count >= Shortest)
                {
                    yield return [.. walk];
                }

                walk.Clear();
            }

            if (walk.Count >= Shortest)
            {
                yield return [.. walk];
            }
        }

        bool IsFree(Vector2 place, float room)
        {
            return city.Obstacles.FindWayBack(place, room) is null && !new[] { new Vector2(room, 0), new(-room, 0), new(0, room), new(0, -room) }.Any(offset => city.Pavement.IsRoad(place + offset))
                && (circuit is null || circuit.GetExcess(place) > 1.4f)
                && !(_rings.TryGetValue(GetKey(place), out var rings) && rings.Exists(ring => Polygon.Contains(ring, place)));
        }
    }

    /// <summary>
    /// Gets the lines on which people walk up and down.
    /// </summary>
    public IReadOnlyList<Vector2[]> Walks { get; }

    /// <summary>
    /// Gets the places behind the walls from which one sees the race.
    /// </summary>
    public IReadOnlyList<(Vector2 Place, Vector2 Look)> Stands { get; } = [];

    private static Point GetKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / CellSize), (int)MathF.Floor(place.Y / CellSize));
    }
}
