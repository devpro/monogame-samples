using Microsoft.Xna.Framework;

namespace Rogue3D;

/// <summary>
/// Places torches on the walls that face the camera, and computes the light they give.
/// </summary>
public sealed class Torches
{
    private const int Spacing = 4;
    private const float Reach = 5.5f;

    private static readonly Vector3 s_ambient = new(0.4f, 0.4f, 0.52f);
    private static readonly Vector3 s_flame = new(1.1f, 0.65f, 0.3f);
    private static readonly Vector3 s_sky = Vector3.Normalize(new Vector3(0.3f, 1, 0.5f));

    private readonly List<Point> _tiles = [];
    private readonly Dictionary<Point, int[,]> _distances = [];

    public Torches(Dungeon dungeon)
    {
        for (var y = 0; y < Dungeon.Height; y++)
        {
            for (var x = 0; x < Dungeon.Width; x++)
            {
                var tile = new Point(x, y);
                var isUnderWall = dungeon[tile] == Tile.Floor && dungeon[tile + Directions.Up] == Tile.Wall;
                if (isUnderWall && _tiles.TrueForAll(other => Math.Abs(other.X - x) + Math.Abs(other.Y - y) >= Spacing))
                {
                    _tiles.Add(tile);
                    _distances[tile] = dungeon.MeasureDistances(tile);
                }
            }
        }
    }

    /// <summary>
    /// Gets the floor tiles that have a torch on the wall behind them.
    /// </summary>
    public IReadOnlyList<Point> Tiles => _tiles;

    public static Vector3 GetFlame(Point tile)
    {
        return new Vector3(tile.X, 1.15f, tile.Y - 0.3f);
    }

    public Vector3 GetLight(Vector3 position, Vector3 normal, IReadOnlyList<Point> torches)
    {
        var light = s_ambient * (0.55f + (0.45f * MathF.Max(0, Vector3.Dot(normal, s_sky))));
        foreach (var torch in torches)
        {
            var offset = GetFlame(torch) - position;
            var distance = offset.Length();
            if (distance < Reach)
            {
                var strength = 1 - (distance / Reach);
                var facing = 0.35f + (0.65f * MathF.Max(0, Vector3.Dot(normal, offset / MathF.Max(distance, 0.01f))));
                light += s_flame * strength * strength * facing;
            }
        }

        return light;
    }

    /// <summary>
    /// Finds the torches that light a tile. The light turns around a corner, but does not go through a wall.
    /// </summary>
    public IReadOnlyList<Point> FindAround(Point tile)
    {
        return [.. _tiles.Where(torch => IsLit(tile, torch))];
    }

    private bool IsLit(Point tile, Point torch)
    {
        var offset = tile - torch;
        var path = _distances[torch][tile.X, tile.Y];
        return offset.ToVector2().Length() < Reach + 1 && path >= 0 && path <= Math.Abs(offset.X) + Math.Abs(offset.Y) + 2;
    }
}
