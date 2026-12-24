using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// A piece of street between two crossings, in the direction in which its cars drive.
/// </summary>
public sealed class Way(Street street, Vector2[] points, int from, int to)
{
    public const float LaneWidth = 3.4f;

    private readonly float[] _lengths = MeasureLengths(points);

    public Street Street { get; } = street;

    public IReadOnlyList<Vector2> Points { get; } = points;

    /// <summary>
    /// Gets the crossing where the way starts.
    /// </summary>
    public int From { get; } = from;

    public int To { get; } = to;

    public float Length => _lengths[^1];

    /// <summary>
    /// Gets the number of lanes in this direction.
    /// </summary>
    public int Lanes { get; } = CountLanes(street);

    /// <summary>
    /// Gets the lanes where nothing stands, from left to right.
    /// </summary>
    public IReadOnlyList<int> OpenLanes { get; private set; } = [.. Enumerable.Range(0, CountLanes(street))];

    public Vector2 StartDirection => Vector2.Normalize(Points[1] - Points[0]);

    public Vector2 EndDirection => Vector2.Normalize(Points[^1] - Points[^2]);

    /// <summary>
    /// Gets how far a lane is to the right of the middle of the street. Lane 0 is the left one.
    /// </summary>
    public float GetOffset(int lane)
    {
        return (Street.IsOneWay ? lane - ((Lanes - 1) / 2f) : lane + 0.5f) * LaneWidth;
    }

    public Vector2 GetPlace(float along, float offset)
    {
        along = MathHelper.Clamp(along, 0, Length);
        var i = 1;
        while (i < _lengths.Length - 1 && _lengths[i] < along)
        {
            i++;
        }

        var direction = Vector2.Normalize(Points[i] - Points[i - 1]);
        var place = Points[i - 1] + (direction * (along - _lengths[i - 1]));
        return place + (new Vector2(-direction.Y, direction.X) * offset);
    }

    /// <summary>
    /// Finds the open lane that is nearest to another one.
    /// </summary>
    public int FindLane(int lane)
    {
        return OpenLanes.MinBy(open => Math.Abs(open - lane));
    }

    /// <summary>
    /// Closes the lanes that go through something, such as a pillar of the railway.
    /// </summary>
    public void CloseLanes(Func<Vector2, bool> isOpen)
    {
        OpenLanes = [.. OpenLanes.Where(lane => Enumerable.Range(0, (int)(Length / 2) + 1).All(i => isOpen(GetPlace(i * 2, GetOffset(lane)))))];
    }

    public static int CountLanes(Street street)
    {
        var lanes = (int)MathF.Round((street.Width - 1) / LaneWidth);
        return Math.Max(1, street.IsOneWay ? lanes : lanes / 2);
    }

    private static float[] MeasureLengths(Vector2[] points)
    {
        var lengths = new float[points.Length];
        for (var i = 1; i < points.Length; i++)
        {
            lengths[i] = lengths[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        }

        return lengths;
    }
}

/// <summary>
/// A crossing with traffic lights. It holds every corner of two streets, also when the map draws each direction as its own street.
/// </summary>
public sealed record Junction(Vector2 Center, float Radius);

/// <summary>
/// Joins the streets of the map into a network that cars can follow.
/// </summary>
public sealed class StreetGraph
{
    // joins the crossings of two streets with separate directions
    private const float JunctionSize = 24;

    private readonly Junction?[] _junctions;
    private readonly ILookup<int, Way> _starts;

    /// <param name="isOpen">Tells if cars may drive through a place.</param>
    public StreetGraph(IReadOnlyList<Street> streets, Func<Vector2, bool> isOpen)
    {
        var uses = streets.SelectMany(street => street.Points.Distinct()).GroupBy(point => point).ToDictionary(group => group.Key, group => group.Count());
        var nodes = new Dictionary<Vector2, int>();
        var ways = new List<Way>();
        foreach (var street in streets)
        {
            Vector2[] points = [.. street.Points.Where((point, i) => i == 0 || point != street.Points[i - 1])];
            var start = 0;
            for (var i = 1; i < points.Length; i++)
            {
                if (i < points.Length - 1 && uses[points[i]] < 2)
                {
                    continue;
                }

                var piece = points[start..(i + 1)];
                var (from, to) = (GetNode(piece[0]), GetNode(piece[^1]));
                ways.Add(new Way(street, piece, from, to));
                if (!street.IsOneWay)
                {
                    ways.Add(new Way(street, [.. piece.Reverse()], to, from));
                }

                start = i;
            }
        }

        _junctions = FindJunctions(ways, [.. nodes.OrderBy(node => node.Value).Select(node => node.Key)]);
        ways.ForEach(way => way.CloseLanes(isOpen));
        ways.RemoveAll(way => way.OpenLanes.Count == 0);
        // takes away each way that leads nowhere, until every car can always go on
        while (true)
        {
            var starts = ways.ToLookup(way => way.From);
            if (ways.RemoveAll(way => !starts[way.To].Any(next => CanFollow(way, next))) == 0)
            {
                break;
            }
        }

        (Ways, _starts) = (ways, ways.ToLookup(way => way.From));

        int GetNode(Vector2 point)
        {
            if (!nodes.TryGetValue(point, out var node))
            {
                nodes[point] = node = nodes.Count;
            }

            return node;
        }
    }

    public IReadOnlyList<Way> Ways { get; }

    public IEnumerable<Junction> Junctions => _junctions.OfType<Junction>().Distinct();

    /// <summary>
    /// Gets the crossing with lights at the end of a way, or null.
    /// </summary>
    public Junction? FindJunction(Way way)
    {
        // needs no light between two corners of the same crossing
        return _junctions[way.To] is { } junction && junction != _junctions[way.From] ? junction : null;
    }

    public IEnumerable<Way> FindNext(Way way)
    {
        return _starts[way.To].Where(next => CanFollow(way, next));
    }

    /// <summary>
    /// Gets how much a car turns to the right from one way to the next, in radians.
    /// </summary>
    public static float GetTurn(Way way, Way next)
    {
        var (a, b) = (way.EndDirection, next.StartDirection);
        return MathF.Atan2((a.X * b.Y) - (a.Y * b.X), Vector2.Dot(a, b));
    }

    private static bool CanFollow(Way way, Way next)
    {
        return next.To != way.From && MathF.Abs(GetTurn(way, next)) < 2.2f;
    }

    private static Junction?[] FindJunctions(IReadOnlyList<Way> ways, Vector2[] places)
    {
        var directions = ways.SelectMany(way => new[] { (Node: way.From, Way: way.StartDirection, way.Street), (Node: way.To, Way: way.EndDirection, way.Street) }).ToLookup(end => end.Node);
        int[] crossings =
        [
            .. Enumerable.Range(0, places.Length).Where(node => directions[node].Any(one => directions[node].Any(two =>
                one.Street.Width > 7 && two.Street.Width > 7 && one.Street.Name != two.Street.Name && MathF.Abs(Vector2.Dot(one.Way, two.Way)) < 0.6f)))
        ];
        var junctions = new Junction?[places.Length];
        var left = crossings.ToHashSet();
        foreach (var first in crossings)
        {
            if (!left.Remove(first))
            {
                continue;
            }

            var group = new List<int> { first };
            for (var i = 0; i < group.Count; i++)
            {
                foreach (var near in left.Where(node => Vector2.Distance(places[node], places[group[i]]) < JunctionSize).ToArray())
                {
                    left.Remove(near);
                    group.Add(near);
                }
            }

            var center = group.Aggregate(Vector2.Zero, (sum, node) => sum + places[node]) / group.Count;
            var radius = group.Max(node => Vector2.Distance(places[node], center) + directions[node].Max(end => end.Street.Width / 2));
            foreach (var node in group)
            {
                junctions[node] = new Junction(center, radius);
            }
        }

        return junctions;
    }
}
