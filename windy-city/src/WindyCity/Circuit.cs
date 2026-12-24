using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// One place where the circuit changes its direction or its width, in meters. X goes east and Y goes south.
/// </summary>
/// <param name="Place">The middle of the track.</param>
/// <param name="HalfWidth">The distance from the middle to each wall.</param>
/// <param name="Street">The street that starts here.</param>
/// <param name="Radius">How wide the corner is, in the middle of the track. A corner between two houses must be tight.</param>
public sealed record Bend(Vector2 Place, float HalfWidth, string Street, float Radius = 26);

/// <summary>
/// A race track on the streets, with the line of a fast driver on it.
/// </summary>
public sealed class Circuit
{
    public const float Spacing = 3;

    // keeps the wheels of a car away from the walls
    private const float Margin = 1.7f;

    private readonly Vector2[] _center;
    private readonly float[] _halfWidths;
    private readonly string[] _streets;
    private readonly Vector2[] _line;
    private readonly CarSpec _spec;
    private float[] _speeds;

    public Circuit(IReadOnlyList<Bend> bends, CarSpec spec)
    {
        _center = FindCenter(bends);
        // finds the last bend before each point, going forward only, because two streets can be close to each other
        _streets = new string[Count];
        _halfWidths = new float[Count];
        var last = 0;
        for (var i = 0; i < Count; i++)
        {
            if (last + 1 < bends.Count && Vector2.Dot(_center[i] - bends[last + 1].Place, GetForward(i)) > -1 && Vector2.Distance(_center[i], bends[last + 1].Place) < 20)
            {
                last++;
            }

            (_streets[i], _halfWidths[i]) = (bends[last].Street, bends[last].HalfWidth);
        }

        // changes the width over fifty meters, so that no wall stands across the road
        for (var pass = 0; pass < 60; pass++)
        {
            _halfWidths = [.. Enumerable.Range(0, Count).Select(i => (_halfWidths[Wrap(i - 1)] + (2 * _halfWidths[i]) + _halfWidths[Wrap(i + 1)]) / 4)];
        }

        _spec = spec;
        _line = FindLine();
        _speeds = FindSpeeds();
    }

    /// <summary>
    /// Takes the same track for another car. Only the speeds are new, because the line takes long to find.
    /// </summary>
    public Circuit(Circuit other, CarSpec spec)
    {
        (_center, _halfWidths, _streets, _line, _spec) = (other._center, other._halfWidths, other._streets, other._line, spec);
        _speeds = FindSpeeds();
    }

    /// <summary>
    /// Gets or sets the part of the grip that the weather leaves. It changes the speed of the fast line, where the drivers brake.
    /// </summary>
    public float RoadGrip
    {
        get;
        set
        {
            field = value;
            _speeds = FindSpeeds();
        }
    } = 1;

    public int Count => _center.Length;

    public float Length => Count * Spacing;

    /// <summary>
    /// Finds the middle of a track every three meters, without the fast line, which takes much longer.
    /// </summary>
    public static Vector2[] FindCenter(IReadOnlyList<Bend> bends)
    {
        return Smooth([.. Lines.Resample(Lines.Round([.. bends.Select(bend => bend.Place)], i => bends[i].Radius, true), Spacing, true)]);
    }

    public Vector2 GetCenter(int index)
    {
        return _center[Wrap(index)];
    }

    public float GetHalfWidth(int index)
    {
        return _halfWidths[Wrap(index)];
    }

    public string GetStreet(int index)
    {
        return _streets[Wrap(index)];
    }

    public Vector2 GetLine(int index)
    {
        return _line[Wrap(index)];
    }

    /// <summary>
    /// Gets the speed that the car can have here and still brake for the next corner.
    /// </summary>
    public float GetSpeed(int index)
    {
        return _speeds[Wrap(index)];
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
    /// Finds the place of a car near the last known one, so that a street that passes close by never counts. It goes on after each lap.
    /// </summary>
    public float FindProgress(Vector2 position, float last)
    {
        var best = Enumerable.Range((int)MathF.Round(last) - 14, 29).MinBy(i => Vector2.DistanceSquared(GetCenter(i), position));
        return best + MathHelper.Clamp(Vector2.Dot(position - GetCenter(best), GetForward(best)) / Spacing, -0.5f, 0.5f);
    }

    /// <summary>
    /// Gets how far a place is from the middle of the track. It is positive on the right.
    /// </summary>
    public float GetSide(Vector2 position, float progress)
    {
        var index = (int)MathF.Floor(progress);
        var share = progress - index;
        var center = Vector2.Lerp(GetCenter(index), GetCenter(index + 1), share);
        return Vector2.Dot(position - center, Vector2.Normalize(Vector2.Lerp(GetRight(index), GetRight(index + 1), share)));
    }

    /// <summary>
    /// Finds the way out of a wall for a circle, or nothing when it does not touch one.
    /// </summary>
    public Vector2? FindWayBack(Vector2 position, float radius, float progress)
    {
        var place = FindProgress(position, progress);
        var side = GetSide(position, place);
        var excess = MathF.Abs(side) + radius - GetHalfWidth((int)MathF.Round(place));
        return excess > 0 ? -GetRight((int)MathF.Round(place)) * MathF.Sign(side) * excess : null;
    }

    /// <summary>
    /// Gets the distance from a place to the nearest wall of the track, which is negative on the track.
    /// </summary>
    public float GetExcess(Vector2 position)
    {
        return Enumerable.Range(0, Count).Min(i => Vector2.Distance(_center[i], position) - _halfWidths[i]);
    }

    /// <summary>
    /// Rounds what is left of the angles between the points of the map.
    /// </summary>
    private static Vector2[] Smooth(Vector2[] points)
    {
        for (var pass = 0; pass < 24; pass++)
        {
            var count = points.Length;
            var last = points;
            points = [.. Enumerable.Range(0, count).Select(i => (last[(i + count - 1) % count] + (last[i] * 2) + last[(i + 1) % count]) / 4)];
        }

        return points;
    }

    /// <summary>
    /// Bends the line as little as possible between the two walls: out, in, and out again.
    /// </summary>
    private Vector2[] FindLine()
    {
        var points = _center.ToArray();
        foreach (var stride in new[] { 8, 5, 3, 2, 1 })
        {
            for (var pass = 0; pass < 160; pass++)
            {
                for (var i = 0; i < points.Length; i++)
                {
                    var near = points[Wrap(i - stride)] + points[Wrap(i + stride)];
                    var far = points[Wrap(i - (2 * stride))] + points[Wrap(i + (2 * stride))];
                    var limit = _halfWidths[i] - Margin;
                    var side = MathHelper.Clamp(Vector2.Dot((((near * 4) - far) / 6) - _center[i], GetRight(i)), -limit, limit);
                    points[i] = Vector2.Lerp(points[i], _center[i] + (GetRight(i) * side), 0.6f);
                }
            }
        }

        return points;
    }

    private float[] FindSpeeds()
    {
        var (grip, braking) = (_spec.Grip * RoadGrip, MathF.Min(_spec.BrakeForce, _spec.Grip * RoadGrip) * CarSpec.Gravity);
        var speeds = new float[Count];
        for (var i = 0; i < Count; i++)
        {
            var (before, here, after) = (GetLine(i - 3), GetLine(i), GetLine(i + 3));
            var length = (Vector2.Distance(before, here) + Vector2.Distance(here, after)) / 2;
            var turn = MathF.Abs(MathHelper.WrapAngle(Car.GetHeading(after - here) - Car.GetHeading(here - before)));
            speeds[i] = MathF.Min(_spec.TopSpeed, MathF.Sqrt(grip * 0.86f * CarSpec.Gravity / MathF.Max(turn / length, 0.0005f)));
        }

        // goes around twice, because the braking for the first corner starts at the end of the lap
        for (var i = (Count * 2) - 2; i >= 0; i--)
        {
            var next = speeds[(i + 1) % Count];
            speeds[i % Count] = MathF.Min(speeds[i % Count], MathF.Sqrt((next * next) + (2 * braking * 0.7f * Spacing)));
        }

        return speeds;
    }

    private int Wrap(int index)
    {
        return ((index % Count) + Count) % Count;
    }
}
