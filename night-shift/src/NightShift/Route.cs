using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// The way of an event through the city, with the line of a fast driver on it.
/// </summary>
public sealed class Route
{
    public const float Spacing = 3;
    public const float HalfWidth = 7;

    private const float CornerRadius = 17;

    // keeps the wheels of a car on the asphalt
    private const float Margin = 1.9f;

    private readonly List<Vector2> _center;
    private readonly Vector2[] _line;
    private readonly float[] _curves;

    public Route(IEnumerable<Vector2> corners, bool isClosed)
    {
        IsClosed = isClosed;
        _center = Lines.Resample(Lines.Round([.. corners], CornerRadius, isClosed), Spacing, isClosed);
        _line = FindLine();
        _curves = [.. Enumerable.Range(0, Count).Select(FindCurve)];
    }

    public bool IsClosed { get; }

    public int Count => _center.Count;

    public float Length => Count * Spacing;

    public Vector2 GetCenter(int index)
    {
        return _center[Wrap(index)];
    }

    public Vector2 GetLine(int index)
    {
        return _line[Wrap(index)];
    }

    /// <summary>
    /// Gets how much the fast line turns, as the inverse of its radius. A positive curve turns right.
    /// </summary>
    public float GetCurve(int index)
    {
        return _curves[Wrap(index)];
    }

    public Vector2 GetForward(int index)
    {
        return Vector2.Normalize(GetCenter(index + 1) - GetCenter(index - 1));
    }

    public Vector2 GetRight(int index)
    {
        var forward = GetForward(index);
        return new Vector2(-forward.Y, forward.X);
    }

    /// <summary>
    /// Finds the place of a car near the last known one, so that a road that passes close by never counts.
    /// </summary>
    public float FindProgress(Vector2 position, float last)
    {
        var center = (int)MathF.Round(last);
        var best = Enumerable.Range(center - 14, 29).MinBy(i => Vector2.DistanceSquared(GetAny(i), position));
        return best + MathHelper.Clamp(Vector2.Dot(position - GetAny(best), GetAnyForward(best)) / Spacing, -0.5f, 0.5f);
    }

    /// <summary>
    /// Gets a point of the way, which goes straight on before the start and after the end of an open one.
    /// </summary>
    public Vector2 GetAny(int index)
    {
        return IsClosed || (index >= 0 && index < Count) ? GetCenter(index)
            : index < 0 ? _center[0] + (GetForward(0) * index * Spacing) : _center[^1] + (GetForward(Count - 1) * (index - Count + 1) * Spacing);
    }

    public Vector2 GetAnyForward(int index)
    {
        return GetForward(IsClosed ? index : Math.Clamp(index, 0, Count - 1));
    }

    /// <summary>
    /// Bends the line as little as possible between the two sides of the road: out, in, and out again.
    /// </summary>
    private Vector2[] FindLine()
    {
        var points = _center.ToArray();
        const float limit = HalfWidth - Margin;
        foreach (var stride in new[] { 8, 5, 3, 2, 1 })
        {
            for (var pass = 0; pass < 160; pass++)
            {
                for (var i = 0; i < points.Length; i++)
                {
                    var near = points[Wrap(i - stride)] + points[Wrap(i + stride)];
                    var far = points[Wrap(i - (2 * stride))] + points[Wrap(i + (2 * stride))];
                    var target = ((near * 4) - far) / 6;
                    var side = MathHelper.Clamp(Vector2.Dot(target - _center[i], GetRight(i)), -limit, limit);
                    points[i] = Vector2.Lerp(points[i], _center[i] + (GetRight(i) * side), 0.6f);
                }
            }
        }

        return points;
    }

    private float FindCurve(int index)
    {
        var (before, here, after) = (GetLine(index - 3), GetLine(index), GetLine(index + 3));
        var length = (Vector2.Distance(before, here) + Vector2.Distance(here, after)) / 2;
        return length < 0.1f ? 0 : -MathHelper.WrapAngle(Car.GetHeading(after - here) - Car.GetHeading(here - before)) / length;
    }

    private int Wrap(int index)
    {
        return IsClosed ? ((index % Count) + Count) % Count : Math.Clamp(index, 0, Count - 1);
    }
}

/// <summary>
/// The speed that a car can have at each place of a way, so that it can still brake for the next corner.
/// </summary>
public sealed class SpeedPlan
{
    private readonly float[] _speeds;
    private readonly bool _isClosed;

    /// <param name="route">The way.</param>
    /// <param name="setup">The car.</param>
    /// <param name="skill">The part of the grip that the driver uses.</param>
    public SpeedPlan(Route route, CarSetup setup, float skill)
    {
        _isClosed = route.IsClosed;
        _speeds = new float[route.Count];
        for (var i = 0; i < _speeds.Length; i++)
        {
            var curve = MathF.Max(MathF.Abs(route.GetCurve(i)), 0.0005f);
            _speeds[i] = MathF.Min(setup.TopSpeed * 1.1f, MathF.Sqrt(setup.Grip * 0.93f * skill * CarSetup.Gravity / curve));
        }

        // goes around twice, because the braking for the first corner starts at the end of the lap
        var braking = setup.Braking * 0.8f * skill;
        for (var i = (_speeds.Length * (route.IsClosed ? 2 : 1)) - 2; i >= 0; i--)
        {
            var next = _speeds[(i + 1) % _speeds.Length];
            var index = i % _speeds.Length;
            _speeds[index] = MathF.Min(_speeds[index], MathF.Sqrt((next * next) + (2 * braking * Route.Spacing)));
        }
    }

    public float GetSpeed(int index)
    {
        var count = _speeds.Length;
        return _speeds[_isClosed ? ((index % count) + count) % count : Math.Clamp(index, 0, count - 1)];
    }
}
