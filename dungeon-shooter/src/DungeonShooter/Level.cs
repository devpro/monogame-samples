using Microsoft.Xna.Framework;

namespace DungeonShooter;

/// <summary>
/// A crate or a pillar that blocks the way.
/// </summary>
public sealed record Obstacle(string Model, Vector2 Position, float Radius, float Height);

/// <summary>
/// The way out: two wall tiles side by side. The side points from the wall to the room.
/// </summary>
public sealed record Door(Point First, Point Second, Point Side)
{
    /// <summary>
    /// Gets the middle of the door, on the line between the wall and the room.
    /// </summary>
    public Vector2 Position => ((Level.GetCenter(First) + Level.GetCenter(Second)) / 2) + (Side.ToVector2() * Level.TileSize / 2);
}

/// <summary>
/// One floor of the dungeon: rooms joined by wide corridors. Positions are in meters, and a tile is two meters wide.
/// </summary>
public sealed class Level
{
    public const int Size = 38;
    public const float TileSize = 2;
    public const float Height = 4;

    private const int MinRooms = 7;
    private const int RoomAttempts = 90;

    private static readonly Point[] s_sides = [new(0, -1), new(0, 1), new(-1, 0), new(1, 0)];

    private readonly bool[,] _isFloor = new bool[Size, Size];
    private readonly bool[,] _isBlocked = new bool[Size, Size];
    private readonly List<Obstacle> _obstacles = [];

    private Level(List<Rectangle> rooms)
    {
        Rooms = rooms;
        foreach (var room in rooms)
        {
            Dig(room);
        }
    }

    public static IReadOnlyList<Point> Sides => s_sides;

    /// <summary>
    /// Gets the rooms, from the start to the end of the corridors that join them.
    /// </summary>
    public IReadOnlyList<Rectangle> Rooms { get; }

    public IReadOnlyList<Obstacle> Obstacles => _obstacles;

    public Vector2 Start => GetCenter(Rooms[0].Center);

    public Rectangle KeyRoom { get; private set; }

    public Door Door { get; private set; } = null!;

    public static Level Generate(Random random)
    {
        while (true)
        {
            var rooms = PlaceRooms(random);
            if (rooms.Count < MinRooms)
            {
                continue;
            }

            var level = new Level(rooms);
            for (var i = 1; i < rooms.Count; i++)
            {
                level.Join(rooms[i - 1].Center, rooms[i].Center, random);
            }

            if (level.PlaceGoals())
            {
                level.PlaceObstacles(random);
                return level;
            }
        }
    }

    public static Vector2 GetCenter(Point tile)
    {
        return tile.ToVector2() * TileSize;
    }

    public static Point GetTile(Vector2 position)
    {
        return new Point((int)MathF.Round(position.X / TileSize), (int)MathF.Round(position.Y / TileSize));
    }

    public static bool Contains(Point tile)
    {
        return tile is { X: >= 0 and < Size, Y: >= 0 and < Size };
    }

    public bool IsWall(Point tile)
    {
        return !Contains(tile) || !_isFloor[tile.X, tile.Y];
    }

    /// <summary>
    /// Moves a round body out of the walls and the obstacles, so that it slides along them.
    /// </summary>
    public Vector2 KeepOut(Vector2 position, float radius)
    {
        var tile = GetTile(position);
        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                var wall = tile + new Point(x, y);
                if (!IsWall(wall))
                {
                    continue;
                }

                var half = new Vector2(TileSize / 2);
                var nearest = Vector2.Clamp(position, GetCenter(wall) - half, GetCenter(wall) + half);
                position = PushAway(position, nearest, radius);
            }
        }

        foreach (var obstacle in _obstacles)
        {
            position = PushAway(position, obstacle.Position, radius + obstacle.Radius);
        }

        return position;
    }

    public static Vector2 PushAway(Vector2 position, Vector2 from, float distance)
    {
        var offset = position - from;
        var length = offset.Length();
        return length >= distance || length < 0.0001f ? position : from + (offset / length * distance);
    }

    /// <summary>
    /// Measures how far a line goes before it meets a wall.
    /// </summary>
    public float CastRay(Vector2 origin, Vector2 direction, float range)
    {
        if (direction.LengthSquared() < 0.000001f)
        {
            return range;
        }

        var tile = GetTile(origin);
        var step = new Point(Math.Sign(direction.X), Math.Sign(direction.Y));
        var next = new Vector2(GetCrossing(origin.X, direction.X, tile.X), GetCrossing(origin.Y, direction.Y, tile.Y));
        var width = new Vector2(TileSize / MathF.Abs(direction.X), TileSize / MathF.Abs(direction.Y));
        while (true)
        {
            var distance = MathF.Min(next.X, next.Y);
            if (distance >= range)
            {
                return range;
            }

            if (next.X < next.Y)
            {
                tile.X += step.X;
                next.X += width.X;
            }
            else
            {
                tile.Y += step.Y;
                next.Y += width.Y;
            }

            if (IsWall(tile))
            {
                return distance;
            }
        }
    }

    /// <summary>
    /// Tells if nothing hides a point from another. An obstacle hides what is behind it when it is higher than the eyes.
    /// </summary>
    public bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        return IsOpen(from, to)
            && _obstacles.TrueForAll(obstacle => obstacle.Height < Player.EyeHeight || !IsBetween(obstacle, from, to, 0));
    }

    /// <summary>
    /// Tells if a round body can go straight from a point to another.
    /// </summary>
    public bool CanWalk(Vector2 from, Vector2 to, float radius)
    {
        var offset = to - from;
        var side = new Vector2(-offset.Y, offset.X) / MathF.Max(offset.Length(), 0.01f) * radius;
        return IsOpen(from + side, to + side) && IsOpen(from - side, to - side)
            && _obstacles.TrueForAll(obstacle => !IsBetween(obstacle, from, to, radius));
    }

    /// <summary>
    /// Counts the tiles to walk from an origin to every tile. The ones that cannot be reached get -1.
    /// The light crosses the obstacles, but a body does not.
    /// </summary>
    public int[,] MeasureDistances(Point origin, bool crossesObstacles = false)
    {
        var distances = new int[Size, Size];
        for (var x = 0; x < Size; x++)
        {
            for (var y = 0; y < Size; y++)
            {
                distances[x, y] = -1;
            }
        }

        distances[origin.X, origin.Y] = 0;
        var queue = new Queue<Point>([origin]);
        while (queue.TryDequeue(out var tile))
        {
            foreach (var side in s_sides)
            {
                var next = tile + side;
                if (!IsWall(next) && (crossesObstacles || !_isBlocked[next.X, next.Y]) && distances[next.X, next.Y] < 0)
                {
                    distances[next.X, next.Y] = distances[tile.X, tile.Y] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        return distances;
    }

    /// <summary>
    /// Finds the farthest point of the way to the second room that is seen from the start.
    /// </summary>
    public Vector2 FindWayOut()
    {
        var distances = MeasureDistances(Rooms[1].Center);
        var (tile, seen) = (Rooms[0].Center, Rooms[0].Center);
        while (distances[tile.X, tile.Y] > 0)
        {
            tile = s_sides.Select(side => tile + side)
                .First(next => IsFree(next) && distances[next.X, next.Y] == distances[tile.X, tile.Y] - 1);
            seen = HasLineOfSight(Start, GetCenter(tile)) ? tile : seen;
        }

        return GetCenter(seen);
    }

    public bool IsFree(Point tile)
    {
        return !IsWall(tile) && !_isBlocked[tile.X, tile.Y];
    }

    private static bool IsBetween(Obstacle obstacle, Vector2 from, Vector2 to, float radius)
    {
        var offset = to - from;
        var along = MathHelper.Clamp(Vector2.Dot(obstacle.Position - from, offset) / MathF.Max(offset.LengthSquared(), 0.0001f), 0, 1);
        return Vector2.Distance(from + (offset * along), obstacle.Position) < obstacle.Radius + radius;
    }

    private bool IsOpen(Vector2 from, Vector2 to)
    {
        var offset = to - from;
        var distance = offset.Length();
        return distance < 0.01f || CastRay(from, offset / distance, distance) >= distance;
    }

    private static float GetCrossing(float origin, float direction, int tile)
    {
        return direction == 0
            ? float.PositiveInfinity
            : ((tile * TileSize) + (MathF.Sign(direction) * TileSize / 2) - origin) / direction;
    }

    private static List<Rectangle> PlaceRooms(Random random)
    {
        var rooms = new List<Rectangle>();
        for (var i = 0; i < RoomAttempts; i++)
        {
            var (width, height) = (random.Next(5, 10), random.Next(5, 10));
            var room = new Rectangle(random.Next(1, Size - width), random.Next(1, Size - height), width, height);
            var margin = room;
            margin.Inflate(2, 2);
            if (!rooms.Any(margin.Intersects))
            {
                rooms.Add(room);
            }
        }

        // visits the nearest room next, because long corridors cross the whole level
        for (var i = 1; i < rooms.Count; i++)
        {
            var from = rooms[i - 1].Center.ToVector2();
            var nearest = Enumerable.Range(i, rooms.Count - i).MinBy(j => Vector2.Distance(from, rooms[j].Center.ToVector2()));
            (rooms[i], rooms[nearest]) = (rooms[nearest], rooms[i]);
        }

        return rooms;
    }

    private void Join(Point from, Point to, Random random)
    {
        var corner = random.Next(2) == 0 ? new Point(to.X, from.Y) : new Point(from.X, to.Y);
        DigLine(from, corner);
        DigLine(corner, to);
    }

    private void DigLine(Point from, Point to)
    {
        // digs two tiles wide, so that the player can step aside in a corridor
        Dig(new Rectangle(
            Math.Min(from.X, to.X), Math.Min(from.Y, to.Y), Math.Abs(to.X - from.X) + 2, Math.Abs(to.Y - from.Y) + 2));
    }

    private void Dig(Rectangle area)
    {
        for (var x = area.Left; x < Math.Min(area.Right, Size - 1); x++)
        {
            for (var y = area.Top; y < Math.Min(area.Bottom, Size - 1); y++)
            {
                _isFloor[x, y] = true;
            }
        }
    }

    /// <summary>
    /// Puts the key far from the start, and the door far from the key.
    /// </summary>
    private bool PlaceGoals()
    {
        var fromStart = MeasureDistances(Rooms[0].Center);
        KeyRoom = Rooms.Skip(1).MaxBy(room => fromStart[room.Center.X, room.Center.Y]);
        var fromKey = MeasureDistances(KeyRoom.Center);
        var doors = Rooms.Skip(1).Where(room => room != KeyRoom)
            .OrderByDescending(room => fromKey[room.Center.X, room.Center.Y])
            .Select(FindDoor);
        Door = doors.FirstOrDefault(door => door is not null)!;
        return Door is not null;
    }

    private Door? FindDoor(Rectangle room)
    {
        foreach (var side in s_sides)
        {
            var along = new Point(Math.Abs(side.Y), Math.Abs(side.X));
            var length = side.X == 0 ? room.Width : room.Height;
            var origin = new Point(side.X < 0 ? room.Right : room.Left - side.X, side.Y < 0 ? room.Bottom : room.Top - side.Y);
            // starts in the middle of the wall, where the door is easy to see
            foreach (var i in Enumerable.Range(1, length - 3).OrderBy(i => Math.Abs(i - (length / 2) + 1)))
            {
                var first = origin + new Point(along.X * i, along.Y * i);
                var tiles = Enumerable.Range(-1, 4).Select(j => first + new Point(along.X * j, along.Y * j)).ToList();
                if (tiles.TrueForAll(tile => IsWall(tile) && IsWall(tile - side) && !IsWall(tile + side)))
                {
                    return new Door(first, first + along, side);
                }
            }
        }

        return null;
    }

    private void PlaceObstacles(Random random)
    {
        foreach (var room in Rooms.Skip(1))
        {
            for (var i = 0; i < 3; i++)
            {
                var tile = new Point(random.Next(room.Left, room.Right), random.Next(room.Top, room.Bottom));
                var isInTheWay = tile == room.Center || !IsFree(tile)
                    || Vector2.Distance(GetCenter(tile), Door.Position) < TileSize * 2;
                if (isInTheWay)
                {
                    continue;
                }

                _isBlocked[tile.X, tile.Y] = true;
                if (!IsConnected())
                {
                    _isBlocked[tile.X, tile.Y] = false;
                    continue;
                }

                var (model, radius, height) = random.Next(3) switch
                {
                    0 => ("crates_stacked", 1.05f, 2.1f),
                    1 => ("box_large", 0.85f, 1.5f),
                    _ => ("pillar", 0.75f, Height)
                };
                _obstacles.Add(new Obstacle(model, GetCenter(tile), radius, height));
            }
        }
    }

    private bool IsConnected()
    {
        var distances = MeasureDistances(Rooms[0].Center);
        return Enumerable.Range(0, Size * Size).Select(i => new Point(i % Size, i / Size))
            .All(tile => !IsFree(tile) || distances[tile.X, tile.Y] >= 0);
    }
}
