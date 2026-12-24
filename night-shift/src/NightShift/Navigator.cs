using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// Finds the shortest way through the streets to one place, from everywhere at once.
/// </summary>
public sealed class Navigator
{
    // joins two roads that cross, whose points are up to half a step away from the crossing on each one
    private const float JoinDistance = 4.6f;

    private static readonly Vector2[] s_points = [.. Streets.All.SelectMany(road => road.Points)];
    private static readonly List<int>[] s_neighbors = FindNeighbors();

    private readonly int[] _next = new int[s_points.Length];

    public Navigator(Vector2 target)
    {
        Target = target;
        var distances = new float[s_points.Length];
        Array.Fill(distances, float.PositiveInfinity);
        Array.Fill(_next, -1);
        var goal = FindNearest(target);
        distances[goal] = 0;
        var queue = new PriorityQueue<int, float>();
        queue.Enqueue(goal, 0);
        while (queue.TryDequeue(out var point, out var distance))
        {
            if (distance > distances[point])
            {
                continue;
            }

            foreach (var neighbor in s_neighbors[point])
            {
                var length = distance + Vector2.Distance(s_points[point], s_points[neighbor]) + 0.01f;
                if (length < distances[neighbor])
                {
                    distances[neighbor] = length;
                    _next[neighbor] = point;
                    queue.Enqueue(neighbor, length);
                }
            }
        }
    }

    public Vector2 Target { get; }

    public IEnumerable<Vector2> GetWay(Vector2 position)
    {
        for (var point = FindNearest(position); point >= 0; point = _next[point])
        {
            yield return s_points[point];
        }
    }

    private static int FindNearest(Vector2 position)
    {
        var (best, least) = (0, float.PositiveInfinity);
        for (var i = 0; i < s_points.Length; i++)
        {
            var distance = Vector2.DistanceSquared(s_points[i], position);
            (best, least) = distance < least ? (i, distance) : (best, least);
        }

        return best;
    }

    private static List<int>[] FindNeighbors()
    {
        var neighbors = Enumerable.Range(0, s_points.Length).Select(_ => new List<int>()).ToArray();
        var first = 0;
        foreach (var road in Streets.All)
        {
            for (var i = road.IsClosed ? 0 : 1; i < road.Points.Count; i++)
            {
                Join(first + i, first + ((i + road.Points.Count - 1) % road.Points.Count));
            }

            for (var i = first; i < first + road.Points.Count; i++)
            {
                for (var other = first + road.Points.Count; other < s_points.Length; other++)
                {
                    if (Vector2.DistanceSquared(s_points[i], s_points[other]) < JoinDistance * JoinDistance)
                    {
                        Join(i, other);
                    }
                }
            }

            first += road.Points.Count;
        }

        return neighbors;

        void Join(int one, int other)
        {
            neighbors[one].Add(other);
            neighbors[other].Add(one);
        }
    }
}
