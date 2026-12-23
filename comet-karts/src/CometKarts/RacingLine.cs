using Microsoft.Xna.Framework;

namespace CometKarts;

/// <summary>
/// Finds the path of a fast driver: close to the inside of each corner, at the highest speed a kart can hold there.
/// </summary>
public sealed class RacingLine
{
    private const int SmoothingPasses = 60;
    private const float Margin = 2.2f;
    private const float Braking = 34;

    private readonly Vector2[] _points;
    private readonly float[] _speeds;

    public RacingLine(Track track)
    {
        _points = FindPath(track);
        _speeds = FindSpeeds();
    }

    public Vector2 GetPoint(int index)
    {
        return _points[Wrap(index)];
    }

    public float GetSpeed(int index)
    {
        return _speeds[Wrap(index)];
    }

    /// <summary>
    /// Shortens the center line like a rope, and keeps it on the road.
    /// </summary>
    private static Vector2[] FindPath(Track track)
    {
        var points = Enumerable.Range(0, track.Count).Select(i => track[i]).ToArray();
        var limit = Track.HalfWidth - Margin;
        for (var pass = 0; pass < SmoothingPasses; pass++)
        {
            for (var i = 0; i < points.Length; i++)
            {
                var middle = (points[(i + points.Length - 3) % points.Length] + points[(i + 3) % points.Length]) / 2;
                var side = MathHelper.Clamp(Vector2.Dot(middle - track[i], track.GetRight(i)), -limit, limit);
                points[i] = Vector2.Lerp(points[i], track[i] + (track.GetRight(i) * side), 0.5f);
            }
        }

        return points;
    }

    private float[] FindSpeeds()
    {
        var speeds = new float[_points.Length];
        for (var i = 0; i < speeds.Length; i++)
        {
            var (before, here, after) = (GetPoint(i - 4), GetPoint(i), GetPoint(i + 4));
            var turn = MathHelper.WrapAngle(Kart.GetHeading(after - here) - Kart.GetHeading(here - before));
            var curve = MathF.Abs(turn) * 2 / ((after - here).Length() + (here - before).Length());
            speeds[i] = MathF.Min(Kart.TopSpeed, Kart.GetCornerSpeed(curve));
        }

        // goes around twice, because the braking for the first corner starts at the end of the lap
        for (var i = (speeds.Length * 2) - 1; i >= 0; i--)
        {
            var next = speeds[Wrap(i + 1)];
            var distance = (GetPoint(i + 1) - GetPoint(i)).Length();
            speeds[Wrap(i)] = MathF.Min(speeds[Wrap(i)], MathF.Sqrt((next * next) + (2 * Braking * distance)));
        }

        return speeds;
    }

    private int Wrap(int index)
    {
        return ((index % _points.Length) + _points.Length) % _points.Length;
    }
}
