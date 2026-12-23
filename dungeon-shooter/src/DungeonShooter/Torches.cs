using Microsoft.Xna.Framework;

namespace DungeonShooter;

/// <summary>
/// A torch on a wall. The side points from the wall to the room.
/// </summary>
public sealed record Torch(Point Tile, Point Side)
{
    public Vector3 Foot { get; } = GetPosition(Tile, Side, 1.05f, 2);

    public Vector3 Flame { get; } = GetPosition(Tile, Side, 0.6f, 2.75f);

    private static Vector3 GetPosition(Point tile, Point side, float back, float height)
    {
        var position = Level.GetCenter(tile) - (side.ToVector2() * back);
        return new Vector3(position.X, height, position.Y);
    }
}

/// <summary>
/// Places the torches of a level, and computes the light they give.
/// </summary>
public sealed class Torches
{
    private const int Spacing = 5;
    private const float Reach = 11;

    // stays under full white, which is hard on the eyes in a dark place
    private const float Brightest = 1.15f;

    private static readonly Vector3 s_ambient = new(0.3f, 0.3f, 0.4f);
    private static readonly Vector3 s_flame = new(1.05f, 0.62f, 0.3f);

    private readonly List<Torch> _torches = [];
    private readonly Dictionary<Torch, int[,]> _distances = [];

    public Torches(Level level)
    {
        // lights both sides of the door, so that it is easy to find
        var along = level.Door.Second - level.Door.First;
        Add(level, new Torch(level.Door.First - along + level.Door.Side, level.Door.Side));
        Add(level, new Torch(level.Door.Second + along + level.Door.Side, level.Door.Side));
        for (var y = 0; y < Level.Size; y++)
        {
            for (var x = 0; x < Level.Size; x++)
            {
                var tile = new Point(x, y);
                if (!level.IsFree(tile) || Vector2.Distance(Level.GetCenter(tile), level.Door.Position) < 3)
                {
                    continue;
                }

                var side = Level.Sides.FirstOrDefault(side => level.IsWall(tile - side));
                if (side != Point.Zero
                    && _torches.TrueForAll(torch => Math.Abs(torch.Tile.X - x) + Math.Abs(torch.Tile.Y - y) >= Spacing))
                {
                    Add(level, new Torch(tile, side));
                }
            }
        }
    }

    public IReadOnlyList<Torch> All => _torches;

    /// <summary>
    /// Finds the torches that light a tile. The light turns around a corner, but does not go through a wall.
    /// </summary>
    public IReadOnlyList<Torch> FindAround(Point tile)
    {
        return !Level.Contains(tile) ? [] : [.. _torches.Where(torch => IsLit(tile, torch))];
    }

    public static Vector3 GetLight(Vector3 position, Vector3 normal, IReadOnlyList<Torch> torches)
    {
        var light = s_ambient * (0.75f + (0.25f * normal.Y));
        foreach (var torch in torches)
        {
            var offset = torch.Flame - position;
            var distance = offset.Length();
            if (distance < Reach)
            {
                var strength = 1 - (distance / Reach);
                var facing = 0.4f + (0.6f * MathF.Max(0, Vector3.Dot(normal, offset / MathF.Max(distance, 0.01f))));
                light += s_flame * strength * strength * facing;
            }
        }

        return Vector3.Min(light, new Vector3(Brightest));
    }

    private void Add(Level level, Torch torch)
    {
        _torches.Add(torch);
        _distances[torch] = level.MeasureDistances(torch.Tile, true);
    }

    private bool IsLit(Point tile, Torch torch)
    {
        var offset = tile - torch.Tile;
        var path = _distances[torch][tile.X, tile.Y];
        return offset.ToVector2().Length() * Level.TileSize < Reach + 2 && path >= 0 && path <= Math.Abs(offset.X) + Math.Abs(offset.Y) + 3;
    }
}
