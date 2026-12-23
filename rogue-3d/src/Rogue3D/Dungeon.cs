using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum Tile
{
    Wall,
    Floor,
    Stairs
}

/// <summary>
/// A round of shallow water in a room. The radius is not the same in both directions.
/// </summary>
public readonly record struct Pool(Vector2 Center, Vector2 Radius)
{
    public bool Contains(Vector2 position)
    {
        return ((position - Center) / Radius).LengthSquared() < 1;
    }
}

/// <summary>
/// One level: rooms that do not touch, each joined to the previous one by a corridor.
/// </summary>
public sealed class Dungeon
{
    public const int Width = 40;
    public const int Height = 30;

    private const int RoomAttempts = 60;
    private const int MinRooms = 5;

    private const int ArenaWidth = 10;
    private const int ArenaHeight = 8;

    private readonly List<Pool> _pools = [];
    private readonly Tile[,] _tiles = new Tile[Width, Height];

    private Dungeon(List<Rectangle> rooms)
    {
        Rooms = rooms;
    }

    public IReadOnlyList<Rectangle> Rooms { get; }

    public IReadOnlyList<Pool> Pools => _pools;

    public Point Start => Rooms[0].Center;

    public Point End => Rooms[^1].Center;

    public Tile this[Point position] => Contains(position) ? _tiles[position.X, position.Y] : Tile.Wall;

    public static bool Contains(Point position)
    {
        return position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height;
    }

    /// <summary>
    /// Generates a level. The arena is a last room that is large enough for a boss.
    /// </summary>
    public static Dungeon Generate(Random random, bool hasArena = false, bool isFlooded = false)
    {
        var rooms = new List<Rectangle>();
        while (rooms.Count < MinRooms)
        {
            rooms = PlaceRooms(random, hasArena);
        }

        var dungeon = new Dungeon(rooms);
        foreach (var room in rooms)
        {
            dungeon.Dig(room);
        }

        for (var i = 1; i < rooms.Count; i++)
        {
            var (from, to) = (rooms[i - 1].Center, rooms[i].Center);
            var corner = random.Next(2) == 0 ? new Point(to.X, from.Y) : new Point(from.X, to.Y);
            dungeon.DigLine(from, corner);
            dungeon.DigLine(corner, to);
        }

        if (isFlooded)
        {
            dungeon.Flood(random);
        }

        dungeon._tiles[dungeon.End.X, dungeon.End.Y] = Tile.Stairs;
        return dungeon;
    }

    /// <summary>
    /// Tells if nothing blocks the view between two tiles. A wall itself can be seen.
    /// </summary>
    public bool HasLineOfSight(Point from, Point to)
    {
        var steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
        for (var i = 1; i < steps; i++)
        {
            var point = Vector2.Lerp(from.ToVector2(), to.ToVector2(), i / (float)steps);
            if (this[new Point((int)MathF.Round(point.X), (int)MathF.Round(point.Y))] == Tile.Wall)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Counts the steps from a tile to every tile it can reach. The others get -1.
    /// </summary>
    public int[,] MeasureDistances(Point origin)
    {
        var distances = new int[Width, Height];
        for (var x = 0; x < Width; x++)
        {
            for (var y = 0; y < Height; y++)
            {
                distances[x, y] = -1;
            }
        }

        distances[origin.X, origin.Y] = 0;
        var queue = new Queue<Point>([origin]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var direction in Directions.All)
            {
                var next = current + direction;
                if (this[next] != Tile.Wall && distances[next.X, next.Y] < 0)
                {
                    distances[next.X, next.Y] = distances[current.X, current.Y] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        return distances;
    }

    private static List<Rectangle> PlaceRooms(Random random, bool hasArena)
    {
        var rooms = new List<Rectangle>();
        if (hasArena)
        {
            rooms.Add(new Rectangle(random.Next(1, Width - ArenaWidth), random.Next(1, Height - ArenaHeight), ArenaWidth, ArenaHeight));
        }

        for (var i = 0; i < RoomAttempts; i++)
        {
            var width = random.Next(4, 9);
            var height = random.Next(4, 8);
            var room = new Rectangle(random.Next(1, Width - width), random.Next(1, Height - height), width, height);
            var margin = room;
            margin.Inflate(1, 1);
            if (!rooms.Any(margin.Intersects))
            {
                rooms.Add(room);
            }
        }

        // puts the arena at the end, because the last room holds the stairs
        return hasArena ? [.. rooms.Skip(1), rooms[0]] : rooms;
    }

    private void Flood(Random random)
    {
        // leaves the first room dry for the start, and the last one for the stairs
        foreach (var room in Rooms.Skip(1).SkipLast(1).Where(room => room is { Width: >= 5, Height: >= 5 }))
        {
            // keeps a dry way along the walls
            var radius = new Vector2(room.Width - 2 - random.NextSingle(), room.Height - 2 - random.NextSingle()) / 2;
            var center = new Vector2(room.X + ((room.Width - 1) / 2f), room.Y + ((room.Height - 1) / 2f));
            _pools.Add(new Pool(center, radius));
        }
    }

    private void Dig(Rectangle area)
    {
        for (var x = area.Left; x < area.Right; x++)
        {
            for (var y = area.Top; y < area.Bottom; y++)
            {
                _tiles[x, y] = Tile.Floor;
            }
        }
    }

    private void DigLine(Point from, Point to)
    {
        var left = Math.Min(from.X, to.X);
        var top = Math.Min(from.Y, to.Y);
        Dig(new Rectangle(left, top, Math.Abs(to.X - from.X) + 1, Math.Abs(to.Y - from.Y) + 1));
    }
}
