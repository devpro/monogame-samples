using Microsoft.Xna.Framework;

namespace WarOfRealms;

public enum Ground
{
    Sea,
    Plain,
    Forest,
    Hill,
    Mountain
}

/// <summary>
/// A named part of the map, with one place where the armies stand.
/// </summary>
public sealed record Region(int Index, string Name, RealmKind Home, Point Center, Ground Ground, bool IsCapital = false);

/// <summary>
/// The map: hexagons, grouped into regions. The odd rows are moved by half a hexagon to the right.
/// </summary>
public sealed class Board
{
    public const int Width = 25;
    public const int Height = 16;

    /// <summary>
    /// Is the distance between two rows. A hexagon is two units wide.
    /// </summary>
    public const float RowStep = 1.7320508f;

    private const float Coast = 5.4f;

    private readonly int[,] _regions = new int[Width, Height];
    private readonly Ground[,] _grounds = new Ground[Width, Height];
    private readonly List<int>[] _neighbors;

    public Board()
    {
        Regions = CreateRegions();
        // keeps the same land in each game, so that a player can learn it
        var random = new Random(7);
        foreach (var hex in GetHexes())
        {
            var nearest = Regions.MinBy(region => Vector2.Distance(GetPosition(region.Center), GetPosition(hex)))!;
            var distance = Vector2.Distance(GetPosition(nearest.Center), GetPosition(hex));
            var isLand = distance < Coast - (random.NextSingle() * 1.2f);
            _regions[hex.X, hex.Y] = isLand ? nearest.Index : -1;
            _grounds[hex.X, hex.Y] = !isLand ? Ground.Sea : hex == nearest.Center ? Ground.Plain : PickGround(nearest.Ground, random);
        }

        _neighbors = [.. Regions.Select(region => FindNeighbors(region.Index))];
        RaiseMountains();
    }

    public IReadOnlyList<Region> Regions { get; }

    /// <summary>
    /// Gets the region where the company must bring the star.
    /// </summary>
    public Region StarWell => Regions.Single(region => region.Name == "Star Well");

    /// <summary>
    /// Gets the regions where the company finds the shards of the star, which make it cross the whole front.
    /// </summary>
    public IEnumerable<Region> ShardPlaces => Regions.Where(region => region.Name is "Thornwood" or "Kingsrest" or "Redhill");

    public static IEnumerable<Point> GetHexes()
    {
        return Enumerable.Range(0, Height).SelectMany(y => Enumerable.Range(0, Width).Select(x => new Point(x, y)));
    }

    public static Vector2 GetPosition(Point hex)
    {
        return new Vector2((hex.X * 2) + (hex.Y % 2), hex.Y * RowStep);
    }

    /// <summary>
    /// Gets the hexagon on a side, from 0 at the right, then clockwise on the screen.
    /// </summary>
    public static Point GetNeighbor(Point hex, int side)
    {
        var isOdd = hex.Y % 2;
        return side switch
        {
            0 => hex + new Point(1, 0),
            1 => hex + new Point(isOdd, 1),
            2 => hex + new Point(isOdd - 1, 1),
            3 => hex + new Point(-1, 0),
            4 => hex + new Point(isOdd - 1, -1),
            _ => hex + new Point(isOdd, -1)
        };
    }

    /// <summary>
    /// Gets the index of the region of a hexagon, or -1 at sea.
    /// </summary>
    public int GetRegion(Point hex)
    {
        return hex.X >= 0 && hex.Y >= 0 && hex.X < Width && hex.Y < Height ? _regions[hex.X, hex.Y] : -1;
    }

    public Ground GetGround(Point hex)
    {
        return GetRegion(hex) < 0 ? Ground.Sea : _grounds[hex.X, hex.Y];
    }

    /// <summary>
    /// Gets the regions that an army can reach in one move.
    /// </summary>
    public IReadOnlyList<int> GetNeighbors(int region)
    {
        return _neighbors[region];
    }

    /// <summary>
    /// Counts the moves from a region to each other one.
    /// </summary>
    public int[] MeasureDistances(int from, Func<int, bool>? isOpen = null)
    {
        var distances = Enumerable.Repeat(-1, Regions.Count).ToArray();
        distances[from] = 0;
        var queue = new Queue<int>([from]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in _neighbors[current].Where(next => distances[next] < 0))
            {
                distances[next] = distances[current] + 1;
                if (isOpen?.Invoke(next) != false)
                {
                    queue.Enqueue(next);
                }
            }
        }

        return distances;
    }

    /// <summary>
    /// Finds the region that a player means with a direction, or stays when there is none on this side.
    /// </summary>
    public int FindRegion(int from, Vector2 direction)
    {
        var origin = GetPosition(Regions[from].Center);
        direction.Normalize();
        return Regions.Where(region => region.Index != from)
            .Select(region => (region.Index, Way: GetPosition(region.Center) - origin))
            .Select(item => (item.Index, Along: Vector2.Dot(item.Way, direction), Length: item.Way.Length()))
            .Where(item => item.Along > item.Length * 0.6f)
            // prefers a near region, but not one that is far to the side
            .OrderBy(item => item.Length + (2 * (item.Length - item.Along)))
            .Select(item => item.Index).FirstOrDefault(from);
    }

    private static Region[] CreateRegions()
    {
        (string Name, RealmKind Home, int X, int Y, Ground Ground, bool IsCapital)[] entries =
        [
            ("Westmere", RealmKind.Aldermark, 2, 8, Ground.Plain, false), ("Highgate", RealmKind.Aldermark, 5, 7, Ground.Plain, true),
            ("Oakfield", RealmKind.Aldermark, 8, 6, Ground.Forest, false), ("Millbrook", RealmKind.Aldermark, 8, 9, Ground.Plain, false),
            ("Icewick", RealmKind.Skarholm, 2, 3, Ground.Forest, false), ("Stonehall", RealmKind.Skarholm, 6, 3, Ground.Hill, true),
            ("Wolfden", RealmKind.Skarholm, 9, 1, Ground.Forest, false), ("Greycliff", RealmKind.Skarholm, 11, 4, Ground.Hill, false),
            ("Saltbay", RealmKind.Solmere, 2, 12, Ground.Plain, false), ("Suncourt", RealmKind.Solmere, 6, 12, Ground.Plain, true),
            ("Amberfield", RealmKind.Solmere, 9, 14, Ground.Plain, false), ("Rosewater", RealmKind.Solmere, 11, 11, Ground.Forest, false),
            ("Crossing", RealmKind.Free, 12, 8, Ground.Plain, false), ("Thornwood", RealmKind.Free, 14, 2, Ground.Forest, false),
            ("Kingsrest", RealmKind.Free, 15, 6, Ground.Hill, false), ("Lakeside", RealmKind.Free, 15, 9, Ground.Plain, false),
            ("Redhill", RealmKind.Free, 14, 13, Ground.Hill, false),
            ("Bonemoor", RealmKind.Hollow, 18, 3, Ground.Hill, false), ("Ashgate", RealmKind.Hollow, 18, 7, Ground.Hill, false),
            ("Gloomfen", RealmKind.Hollow, 18, 11, Ground.Forest, false), ("Nightwood", RealmKind.Hollow, 22, 5, Ground.Forest, false),
            ("Hollow Keep", RealmKind.Hollow, 21, 8, Ground.Mountain, true), ("Dimshore", RealmKind.Hollow, 21, 12, Ground.Plain, false),
            ("Star Well", RealmKind.Hollow, 23, 10, Ground.Plain, false)
        ];
        return [.. entries.Select((entry, i) => new Region(i, entry.Name, entry.Home, new Point(entry.X, entry.Y), entry.Ground, entry.IsCapital))];
    }

    private static Ground PickGround(Ground main, Random random)
    {
        var roll = random.NextSingle();
        return roll < 0.45f ? main : roll < 0.75f ? Ground.Plain : roll < 0.92f ? Ground.Forest : Ground.Hill;
    }

    private List<int> FindNeighbors(int region)
    {
        return
        [
            .. GetHexes().Where(hex => GetRegion(hex) == region)
                .SelectMany(hex => Enumerable.Range(0, 6).Select(side => GetRegion(GetNeighbor(hex, side))))
                .Where(other => other >= 0 && other != region)
                // forgets the regions that only touch at a corner, because nobody sees that way on the map
                .GroupBy(other => other).Where(group => group.Count() > 2 && !IsClosed(region, group.Key)).Select(group => group.Key).Order()
        ];
    }

    /// <summary>
    /// Tells if mountains close the way between two regions, which makes the gates to the east worth a fight.
    /// </summary>
    private bool IsClosed(int region, int other)
    {
        (string, string)[] walls =
            [("Kingsrest", "Bonemoor"), ("Thornwood", "Kingsrest"), ("Lakeside", "Gloomfen"), ("Ashgate", "Bonemoor"), ("Ashgate", "Nightwood"),
             ("Ashgate", "Gloomfen"), ("Stonehall", "Oakfield"), ("Greycliff", "Kingsrest"), ("Gloomfen", "Hollow Keep"), ("Nightwood", "Star Well")];
        var (first, second) = (Regions[region].Name, Regions[other].Name);
        return walls.Contains((first, second)) || walls.Contains((second, first));
    }

    private void RaiseMountains()
    {
        foreach (var hex in GetHexes().Where(hex => GetRegion(hex) >= 0 && Regions[GetRegion(hex)].Center != hex))
        {
            var region = GetRegion(hex);
            var others = Enumerable.Range(0, 6).Select(side => GetRegion(GetNeighbor(hex, side))).Where(other => other >= 0).ToList();
            if (others.Exists(other => IsClosed(region, other)))
            {
                _grounds[hex.X, hex.Y] = Ground.Mountain;
            }
            else if (_grounds[hex.X, hex.Y] == Ground.Mountain && others.Exists(other => _neighbors[region].Contains(other)))
            {
                // leaves the open ways without mountains, so that the map tells the truth
                _grounds[hex.X, hex.Y] = Ground.Hill;
            }
        }
    }
}
