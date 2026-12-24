using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// A thing that stands in the city. A yaw of zero turns its front to +Z.
/// </summary>
public readonly record struct Prop(string Model, Vector2 Position, float Yaw, float Scale);

/// <summary>
/// Puts the houses, the lamps and the trees along the streets, always at the same places.
/// </summary>
public sealed class Scenery
{
    public const float HouseScale = 10;
    public const float LampStep = 34;
    public const float CoastLine = 215;

    private const float HouseSize = HouseScale * 2;
    private const float Verge = Streets.Pavement + 0.3f;

    private readonly List<Prop> _houses = [];
    private readonly List<Prop> _small = [];
    private readonly List<Prop> _lamps = [];
    private readonly List<(Vector2 Position, float Size)> _trees = [];
    private readonly Random _random = new(11);

    public Scenery()
    {
        foreach (var road in Streets.All)
        {
            foreach (var side in new[] { 1, -1 })
            {
                AddHouses(road, side);
            }
        }

        foreach (var road in Streets.All)
        {
            AddLamps(road);
            AddTrees(road);
        }
    }

    public IReadOnlyList<Prop> Houses => _houses;

    public IReadOnlyList<Prop> Small => _small;

    public IReadOnlyList<Prop> Lamps => _lamps;

    public IReadOnlyList<(Vector2 Position, float Size)> Trees => _trees;

    /// <summary>
    /// Tells if a side of the road looks at the sea.
    /// </summary>
    public static bool IsCoast(Road road, Vector2 point, int side)
    {
        return road.IsClosed && side > 0 && point.Y > CoastLine;
    }

    private void AddHouses(Road road, int side)
    {
        var length = road.Points.Count * Streets.Spacing;
        for (var walked = 0f; walked < length; walked += 1)
        {
            var index = (int)(walked / Streets.Spacing);
            var forward = road.GetForward(index);
            var right = road.GetRight(index) * side;
            var front = road.Points[index] + (forward * (walked % Streets.Spacing));
            var center = front + (right * (road.HalfWidth + Verge + (HouseSize / 2)));
            if (front.Y < Streets.ParkLine || IsCoast(road, front, side) || !IsFree(center, forward, right))
            {
                continue;
            }

            // keeps the high houses in the middle of the town
            var isHigh = _random.NextSingle() < 1.1f - (center.Length() / 380);
            var name = isHigh ? "CDGH"[_random.Next(4)] : "ABEF"[_random.Next(4)];
            _houses.Add(new Prop($"building_{name}", center, MathF.Atan2(-right.X, -right.Y), HouseScale));
            if (_random.Next(3) == 0)
            {
                var place = front + (right * (road.HalfWidth + Streets.Pavement - 0.2f)) + (forward * 4);
                _small.Add(new Prop(_random.Next(3) switch { 0 => "bench", 1 => "firehydrant", _ => "bush" }, place, MathF.Atan2(-right.X, -right.Y), 6));
            }
        }
    }

    private bool IsFree(Vector2 center, Vector2 forward, Vector2 right)
    {
        var half = HouseSize / 2;
        var corners = new[] { forward + right, forward - right, -forward + right, -forward - right, forward, -forward, right, -right };
        if (corners.Any(corner => Streets.GetExcess(center + (corner * half)) < Streets.Pavement + 0.1f))
        {
            return false;
        }

        return _houses.All(house =>
        {
            var offset = house.Position - center;
            var isStraight = MathF.Abs(forward.X * forward.Y) < 0.01f && MathF.Abs(MathF.Sin(house.Yaw * 2)) < 0.02f;
            // two straight houses touch by a side, and turned ones need the room of their corners
            return isStraight ? MathF.Max(MathF.Abs(offset.X), MathF.Abs(offset.Y)) >= HouseSize : offset.Length() >= HouseSize * 1.16f;
        });
    }

    private void AddLamps(Road road)
    {
        var step = (int)(LampStep / Streets.Spacing);
        for (var i = step / 2; i < road.Points.Count; i += step)
        {
            var side = i / step % 2 == 0 ? 1 : -1;
            var right = road.GetRight(i) * side;
            var place = road.Points[i] + (right * (road.HalfWidth + Verge));
            if (Streets.GetExcess(place) > Streets.Pavement)
            {
                // turns the arm, which points to -X, over the road
                _lamps.Add(new Prop("streetlight", place, MathF.Atan2(-right.Y, right.X), 7));
            }
        }
    }

    private void AddTrees(Road road)
    {
        for (var i = 0; i < road.Points.Count; i++)
        {
            var isPark = road.Points[i].Y < Streets.ParkLine;
            foreach (var side in new[] { 1, -1 })
            {
                if (IsCoast(road, road.Points[i], side))
                {
                    continue;
                }

                for (var row = 0; row < (isPark ? 3 : 1); row++)
                {
                    var distance = road.HalfWidth + Verge + 2.5f + (row * 13) + (_random.NextSingle() * 9);
                    var place = road.Points[i] + (road.GetRight(i) * side * distance) + (road.GetForward(i) * (_random.NextSingle() * 4));
                    var size = 0.8f + (_random.NextSingle() * 0.7f);
                    if (_random.NextSingle() < (isPark ? 0.55f : 0.4f) && Streets.GetExcess(place) > Streets.Pavement + 2
                        && _houses.All(house => Vector2.Distance(house.Position, place) > HouseSize * 0.8f)
                        && _lamps.All(lamp => Vector2.Distance(lamp.Position, place) > 4)
                        && _trees.All(tree => Vector2.Distance(tree.Position, place) > 5))
                    {
                        _trees.Add((place, size));
                    }
                }
            }
        }
    }
}
