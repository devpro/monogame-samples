using Microsoft.Xna.Framework;

namespace TinyCivilization;

public enum Terrain
{
    Ocean,
    Grass,
    Plains,
    Forest,
    Hills,
    Mountain
}

public readonly record struct Yield(int Food, int Production);

/// <summary>
/// The world: one main land with a start position for each nation.
/// </summary>
public sealed class Map
{
    public const int Width = 26;
    public const int Height = 18;

    private const int MinLand = 130;

    private readonly Terrain[,] _terrain = new Terrain[Width, Height];

    private Map()
    {
    }

    public Point[] Starts { get; private set; } = [];

    public Terrain this[Point position] => Contains(position) ? _terrain[position.X, position.Y] : Terrain.Ocean;

    public static IEnumerable<Point> Positions =>
        Enumerable.Range(0, Width).SelectMany(x => Enumerable.Range(0, Height).Select(y => new Point(x, y)));

    public static bool Contains(Point position)
    {
        return position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height;
    }

    public static Map Generate(Random random)
    {
        while (true)
        {
            var map = new Map();
            map.Fill(random);
            var land = map.FindMainLand();
            if (land.Count < MinLand)
            {
                continue;
            }

            // needs open land around, so that a settler is never locked in by the warrior next to it
            var sites = land.Where(position => map[position] is Terrain.Grass or Terrain.Plains && GetAround(position).Count(map.IsPassable) >= 7)
                .OrderBy(position => position.X).ToList();
            if (sites.Count < 2)
            {
                continue;
            }

            map.Starts = [sites[0], sites[^1]];
            return map;
        }
    }

    /// <summary>
    /// Creates a map with a single terrain, for the tests.
    /// </summary>
    public static Map CreateFlat(Terrain terrain)
    {
        var map = new Map { Starts = [new Point(2, 9), new Point(Width - 3, 9)] };
        foreach (var position in Positions)
        {
            map._terrain[position.X, position.Y] = terrain;
        }

        return map;
    }

    public static IEnumerable<Point> GetSides(Point position)
    {
        return new[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) }
            .Select(side => position + side).Where(Contains);
    }

    public static IEnumerable<Point> GetAround(Point position)
    {
        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                var around = position + new Point(x, y);
                if (around != position && Contains(around))
                {
                    yield return around;
                }
            }
        }
    }

    public static int GetDistance(Point a, Point b)
    {
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    public bool IsPassable(Point position)
    {
        return this[position] is not (Terrain.Ocean or Terrain.Mountain);
    }

    public Yield GetYield(Point position)
    {
        return this[position] switch
        {
            Terrain.Grass => new Yield(3, 0),
            Terrain.Plains => new Yield(2, 1),
            Terrain.Forest => new Yield(1, 2),
            Terrain.Hills => new Yield(0, 3),
            Terrain.Mountain => new Yield(0, 1),
            _ => new Yield(2, 0)
        };
    }

    private static float[,] CreateNoise(Random random)
    {
        var noise = new float[Width, Height];
        foreach (var (x, y) in Positions)
        {
            noise[x, y] = random.NextSingle();
        }

        for (var pass = 0; pass < 2; pass++)
        {
            var smooth = new float[Width, Height];
            foreach (var position in Positions)
            {
                smooth[position.X, position.Y] = GetAround(position).Append(position).Average(around => noise[around.X, around.Y]);
            }

            noise = smooth;
        }

        return noise;
    }

    private void Fill(Random random)
    {
        var height = CreateNoise(random);
        var humidity = CreateNoise(random);
        foreach (var (x, y) in Positions)
        {
            // lowers the borders, so that the ocean surrounds the land
            var border = Math.Min(Math.Min(x, Width - 1 - x), Math.Min(y, Height - 1 - y));
            var level = height[x, y] - (border < 3 ? (3 - border) * 0.06f : 0);
            _terrain[x, y] = level < 0.44f ? Terrain.Ocean
                : level > 0.6f ? Terrain.Mountain
                : level > 0.56f ? Terrain.Hills
                : random.Next(5) == 0 ? Terrain.Forest
                : humidity[x, y] > 0.5f ? Terrain.Grass : Terrain.Plains;
        }
    }

    private HashSet<Point> FindMainLand()
    {
        var main = new HashSet<Point>();
        var seen = new HashSet<Point>();
        foreach (var origin in Positions.Where(IsPassable))
        {
            if (!seen.Add(origin))
            {
                continue;
            }

            var land = new HashSet<Point> { origin };
            var queue = new Queue<Point>([origin]);
            while (queue.TryDequeue(out var current))
            {
                foreach (var side in GetSides(current).Where(side => IsPassable(side) && seen.Add(side)))
                {
                    land.Add(side);
                    queue.Enqueue(side);
                }
            }

            main = land.Count > main.Count ? land : main;
        }

        return main;
    }
}
