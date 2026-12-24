using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// A rail that the hero rides on its boots. It is a smooth line through a few points.
/// </summary>
public sealed class Rail
{
    private const float Step = 0.5f;

    private readonly List<Vector3> _points = [];

    public Rail(params Vector3[] knots)
    {
        const int pieces = 200;
        var last = knots[0];
        var left = 0f;
        _points.Add(last);
        for (var i = 0; i < knots.Length - 1; i++)
        {
            for (var j = 1; j <= pieces; j++)
            {
                var point = Vector3.CatmullRom(
                    knots[Math.Max(0, i - 1)], knots[i], knots[i + 1], knots[Math.Min(knots.Length - 1, i + 2)], j / (float)pieces);
                left += Vector3.Distance(last, point);
                last = point;
                // keeps points at the same distance from each other, so that the ride has one speed
                if (left >= Step)
                {
                    _points.Add(point);
                    left -= Step;
                }
            }
        }
    }

    public IReadOnlyList<Vector3> Points => _points;

    public float Length => (_points.Count - 1) * Step;

    public Vector3 GetPoint(float place)
    {
        var index = MathHelper.Clamp(place / Step, 0, _points.Count - 1.001f);
        return Vector3.Lerp(_points[(int)index], _points[(int)index + 1], index % 1);
    }

    public Vector3 GetWay(float place)
    {
        return Vector3.Normalize(GetPoint(MathF.Min(place + Step, Length)) - GetPoint(MathF.Min(place, Length - Step) - Step));
    }

    public (float Place, float Distance) FindNearest(Vector3 position)
    {
        var (best, distance) = (0, float.MaxValue);
        for (var i = 0; i < _points.Count; i++)
        {
            var length = Vector3.DistanceSquared(_points[i], position);
            if (length < distance)
            {
                (best, distance) = (i, length);
            }
        }

        return (best * Step, MathF.Sqrt(distance));
    }
}
