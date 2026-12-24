using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Sails a few low boats up and down the river, which are small enough for its bridges.
/// </summary>
public sealed class Boats
{
    private const float Speed = 2.6f;
    private const float Spacing = 10;

    // is where the river meets the lake and where it splits, and a place in the middle of it
    private const float East = 640;
    private const float West = -560;
    private static readonly Vector2 s_middle = new(215, -1098);

    private readonly Vector2[] _way;
    private float _time;

    public Boats(IReadOnlyList<Vector2[]> water)
    {
        // follows the middle between the two banks, to both sides of a place that is known
        var east = Follow(water, Spacing, East);
        var west = Follow(water, -Spacing, West);
        west.Reverse();
        _way = [.. Lines.Resample([.. west, .. east.Skip(1)], Spacing, false)];
    }

    public IEnumerable<(Vector2 Position, float Heading)> All => _way.Length < 8 ? [] : Enumerable.Range(0, 5).Select(Get);

    public void Update(float elapsed)
    {
        _time += elapsed;
    }

    private static List<Vector2> Follow(IReadOnlyList<Vector2[]> water, float step, float end)
    {
        var points = new List<Vector2> { s_middle };
        for (var x = s_middle.X + step; step > 0 ? x < end : x > end; x += step)
        {
            var before = points[^1].Y;
            var (north, south) = (FindBank(-1), FindBank(1));
            if (south - north is < 25 or > 140)
            {
                break;
            }

            points.Add(new Vector2(x, MathHelper.Lerp(before, (north + south) / 2, 0.5f)));

            float FindBank(int side)
            {
                var y = before;
                while (MathF.Abs(y - before) < 150 && water.Any(ring => Polygon.Contains(ring, new Vector2(x, y))))
                {
                    y += side * 2;
                }

                return y;
            }
        }

        return points;
    }

    private (Vector2 Position, float Heading) Get(int number)
    {
        // goes to one end and back, on the right side of the river
        var length = (_way.Length - 3) * Spacing;
        var walked = ((_time * Speed) + (number * length * 0.43f)) % (length * 2);
        var isBack = walked > length;
        var along = (isBack ? (length * 2) - walked : walked) / Spacing;
        var index = (int)along;
        var place = Vector2.Lerp(_way[index], _way[index + 1], along - index);
        // turns the direction little by little, or a boat beside the middle would jump at each bend
        var way = Vector2.Lerp(GetDirection(index), GetDirection(index + 1), along - index);
        // turns around slowly at both ends
        var turn = MathHelper.SmoothStep(0, 1, MathHelper.Clamp(MathF.Min(walked % length, length - (walked % length)) / 40, 0, 1));
        var forward = Vector2.Normalize(way) * (isBack ? -1 : 1);
        return (place + (new Vector2(-forward.Y, forward.X) * 9 * turn), Car.GetHeading(forward) - ((1 - turn) * MathHelper.PiOver2 * (walked % length < 40 ? -1 : 1)));

        Vector2 GetDirection(int at)
        {
            return _way[Math.Min(at + 2, _way.Length - 1)] - _way[Math.Max(at - 2, 0)];
        }
    }
}
