using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Works on lines made of points.
/// </summary>
public static class Lines
{
    /// <summary>
    /// Puts the points of a line at the same distance from each other.
    /// </summary>
    public static List<Vector2> Resample(IReadOnlyList<Vector2> points, float spacing, bool isClosed)
    {
        var count = isClosed ? points.Count : points.Count - 1;
        var length = Enumerable.Range(0, count).Sum(i => Vector2.Distance(points[i], points[(i + 1) % points.Count]));
        var parts = Math.Max(2, (int)MathF.Round(length / spacing));
        var step = length / parts;
        var result = new List<Vector2> { points[0] };
        var walked = 0f;
        for (var i = 0; i < count; i++)
        {
            var (from, to) = (points[i], points[(i + 1) % points.Count]);
            var side = Vector2.Distance(from, to);
            while (result.Count < parts && result.Count * step <= walked + side)
            {
                result.Add(Vector2.Lerp(from, to, ((result.Count * step) - walked) / side));
            }

            walked += side;
        }

        if (!isClosed)
        {
            result.Add(points[^1]);
        }

        return result;
    }

    /// <summary>
    /// Rounds the sharp corners of a line, as a car takes them.
    /// </summary>
    public static List<Vector2> Round(IReadOnlyList<Vector2> points, Func<int, float> getRadius, bool isClosed)
    {
        var result = new List<Vector2>();
        for (var i = 0; i < points.Count; i++)
        {
            if (!isClosed && (i == 0 || i == points.Count - 1))
            {
                result.Add(points[i]);
                continue;
            }

            var (before, corner, after) = (points[(i + points.Count - 1) % points.Count], points[i], points[(i + 1) % points.Count]);
            var (first, second) = (before - corner, after - corner);
            if (Vector2.Dot(Vector2.Normalize(first), Vector2.Normalize(second)) < -0.94f)
            {
                result.Add(corner);
                continue;
            }

            var radius = getRadius(i);
            var from = corner + (Vector2.Normalize(first) * MathF.Min(radius, first.Length() * 0.45f));
            var to = corner + (Vector2.Normalize(second) * MathF.Min(radius, second.Length() * 0.45f));
            result.AddRange(Enumerable.Range(0, 9).Select(j => Vector2.Lerp(Vector2.Lerp(from, corner, j / 8f), Vector2.Lerp(corner, to, j / 8f), j / 8f)));
        }

        return result;
    }
}
