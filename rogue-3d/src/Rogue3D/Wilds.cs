using Microsoft.Xna.Framework;

namespace Rogue3D;

/// <summary>
/// One model that stands outside, with its height in tiles.
/// </summary>
public readonly record struct Piece(string Model, Matrix World, float Height);

/// <summary>
/// Decides what grows and stands on a level outside, and shapes its ground. The walls of the rules become trees, rocks and graves.
/// </summary>
public sealed class Wilds
{
    /// <summary>
    /// Gets how far the land goes on around the level, so that the camera never sees its end.
    /// </summary>
    public const int Margin = 10;

    private const float TreeScale = 0.5f;

    // gives the height that does not hide the hero, for each step to the south of a floor
    private static readonly float[] s_heightLimits = [0.8f, 1.9f, 2.8f];

    private static readonly Plant[] s_woodTrees =
    [
        new("halloween/tree_pine_orange_large", TreeScale, 3.5f), new("halloween/tree_pine_yellow_large", TreeScale, 3.5f),
        new("halloween/tree_pine_orange_medium", TreeScale, 2.7f), new("halloween/tree_pine_yellow_medium", TreeScale, 2.7f),
        new("halloween/tree_pine_orange_small", TreeScale, 1.8f), new("halloween/tree_pine_yellow_small", TreeScale, 1.8f)
    ];

    private static readonly Plant[] s_woodStones =
        [new("medieval/rock_single_E", 3, 0.7f), new("medieval/rock_single_C", 2.8f, 0.6f), new("medieval/rock_single_E", 2.2f, 0.5f)];

    private static readonly Plant[] s_deadTrees =
    [
        new("halloween/tree_dead_large", TreeScale, 2.4f), new("halloween/tree_dead_large", 0.62f, 3), new("halloween/tree_dead_medium", 0.46f, 1.8f),
        new("halloween/tree_dead_small", 0.55f, 1.5f)
    ];

    private static readonly Plant[] s_graves =
    [
        new("halloween/gravestone", 0.46f, 0.75f), new("halloween/gravemarker_A", 0.55f, 0.66f), new("halloween/gravemarker_B", 0.55f, 0.66f),
        new("halloween/grave_A", 0.36f, 0.76f), new("halloween/pumpkin_orange", 0.6f, 0.45f)
    ];

    private readonly Dungeon _dungeon;
    private readonly Place _place;
    private readonly bool _isExitDown;
    private readonly HashSet<Point> _lanterns;
    private readonly float[,] _depths = new float[Dungeon.Width + (2 * Margin), Dungeon.Height + (2 * Margin)];

    /// <param name="dungeon">The level.</param>
    /// <param name="place">Its look.</param>
    /// <param name="lanterns">The floors that have a lantern behind them.</param>
    /// <param name="isExitDown">Tells if the way out goes under the ground.</param>
    public Wilds(Dungeon dungeon, Place place, IEnumerable<Point> lanterns, bool isExitDown)
    {
        _dungeon = dungeon;
        _place = place;
        _lanterns = [.. lanterns];
        _isExitDown = isExitDown;
        MeasureDepths();
    }

    public static IEnumerable<Point> Tiles =>
        Enumerable.Range(-Margin, Dungeon.Width + (2 * Margin))
            .SelectMany(x => Enumerable.Range(-Margin, Dungeon.Height + (2 * Margin)).Select(y => new Point(x, y)));

    /// <summary>
    /// Tells if the ground is open, for the stairs.
    /// </summary>
    public bool IsHole(Point tile)
    {
        return _isExitDown && tile == _dungeon.End;
    }

    /// <summary>
    /// Gets how high something may stand on a tile. What is in front of a floor must stay low, because the camera looks from the south.
    /// </summary>
    public float GetHeightLimit(Point tile)
    {
        for (var i = 0; i < s_heightLimits.Length; i++)
        {
            // is wider further away, where the crown of a tree reaches the next tiles
            var side = i == 0 ? 0 : 1;
            if (Enumerable.Range(-side, (2 * side) + 1).Any(x => _dungeon[tile + new Point(x, -i - 1)] != Tile.Wall))
            {
                return s_heightLimits[i];
            }
        }

        return float.PositiveInfinity;
    }

    public IEnumerable<Piece> GetPieces(Point tile)
    {
        if (tile == _dungeon.End)
        {
            return GetExit(tile);
        }

        if (tile == _dungeon.Start)
        {
            return GetEntrance(tile);
        }

        if (_lanterns.Contains(tile))
        {
            return [Create("halloween/post_lantern", 0.42f, 1.4f, new Vector2(tile.X, tile.Y - 0.8f), 0)];
        }

        var isUnderLantern = _lanterns.Contains(tile + Directions.Down);
        return _dungeon[tile] != Tile.Wall || isUnderLantern || IsBuilding(tile) ? [] : GetPlants(tile);
    }

    /// <summary>
    /// Gets the height of the ground, which is flat where the hero walks and rises behind the trees.
    /// </summary>
    public float GetHeight(Vector2 position)
    {
        var rise = MathHelper.Clamp((GetDepth(position) - 1) / 4, 0, 1);
        return rise * rise * (0.4f + (1.5f * GetNoise(position / 5)));
    }

    public Vector3 GetColor(Vector2 position)
    {
        var (first, second, trail) = _place.Ground switch
        {
            Ground.Wood => (new Vector3(0.33f, 0.36f, 0.16f), new Vector3(0.47f, 0.34f, 0.15f), new Vector3(0.45f, 0.35f, 0.24f)),
            Ground.Graveyard => (new Vector3(0.26f, 0.32f, 0.25f), new Vector3(0.33f, 0.31f, 0.28f), new Vector3(0.43f, 0.39f, 0.34f)),
            _ => (new Vector3(0.72f, 0.76f, 0.84f), new Vector3(0.62f, 0.68f, 0.79f), new Vector3(0.55f, 0.55f, 0.6f))
        };
        var noise = GetNoise(position / 2.3f);
        var color = Vector3.Lerp(first, second, MathHelper.SmoothStep(0, 1, MathHelper.Clamp((noise * 1.8f) - 0.4f, 0, 1)));
        // bends the border of the trail with the same noise, because a straight one looks like a road
        var away = _dungeon.Trail.Min(place => Vector2.DistanceSquared(place, position));
        color = Vector3.Lerp(trail, color, MathHelper.Clamp((MathF.Sqrt(away) - 0.35f - (noise * 0.5f)) / 0.6f, 0, 1));
        // darkens the ground under the trees
        return color * MathHelper.Lerp(1, 0.62f, MathHelper.Clamp(GetDepth(position) / 1.6f, 0, 1));
    }

    /// <summary>
    /// Gets a smooth number between 0 and 1 that only depends on the position.
    /// </summary>
    public static float GetNoise(Vector2 position)
    {
        var (x, y) = ((int)MathF.Floor(position.X), (int)MathF.Floor(position.Y));
        var (partX, partY) = (MathHelper.SmoothStep(0, 1, position.X - x), MathHelper.SmoothStep(0, 1, position.Y - y));
        return MathHelper.Lerp(
            MathHelper.Lerp(GetHash(x, y), GetHash(x + 1, y), partX), MathHelper.Lerp(GetHash(x, y + 1), GetHash(x + 1, y + 1), partX), partY);
    }

    private static float GetHash(int x, int y)
    {
        var hash = unchecked((uint)((x * 374761393) + (y * 668265263)));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
        return (hash ^ (hash >> 16)) / (float)uint.MaxValue;
    }

    /// <summary>
    /// Measures how many tiles are between each place and the nearest floor.
    /// </summary>
    private void MeasureDepths()
    {
        var floors = Tiles.Where(tile => _dungeon[tile] != Tile.Wall || _dungeon.Obstacles.Contains(tile)).Select(tile => tile.ToVector2()).ToArray();
        foreach (var tile in Tiles)
        {
            _depths[tile.X + Margin, tile.Y + Margin] = MathF.Sqrt(floors.Min(floor => Vector2.DistanceSquared(floor, tile.ToVector2())));
        }
    }

    private float GetDepth(Vector2 position)
    {
        var x = MathHelper.Clamp(position.X + Margin, 0, _depths.GetLength(0) - 1.001f);
        var y = MathHelper.Clamp(position.Y + Margin, 0, _depths.GetLength(1) - 1.001f);
        var (left, top) = ((int)x, (int)y);
        return MathHelper.Lerp(
            MathHelper.Lerp(_depths[left, top], _depths[left + 1, top], x - left),
            MathHelper.Lerp(_depths[left, top + 1], _depths[left + 1, top + 1], x - left), y - top);
    }

    private IEnumerable<Piece> GetPlants(Point tile)
    {
        // varies the plants from the position, so that a level always looks the same
        var random = new Random(unchecked((tile.X * 7919) + (tile.Y * 104729)));
        var depth = _depths[tile.X + Margin, tile.Y + Margin];
        var limit = GetHeightLimit(tile);
        var isBorder = depth < 1.5f;
        // fills the border, which must look closed, and leaves some air behind it
        if (!isBorder && random.NextSingle() > 0.62f)
        {
            yield break;
        }

        var (trees, stones) = _place.Ground switch
        {
            Ground.Wood => (s_woodTrees, s_woodStones),
            Ground.Graveyard => (depth > 2 && random.Next(3) == 0 ? s_woodTrees : s_deadTrees, s_graves),
            _ => (random.Next(5) == 0 ? s_deadTrees : s_woodTrees, s_woodStones)
        };
        var isObstacle = _dungeon.Obstacles.Contains(tile);
        var fitting = trees.Where(tree => tree.Height <= limit).ToArray();
        var isTree = !isObstacle && fitting.Length > 0 && (!isBorder || random.Next(5) != 0);
        var plants = isTree ? fitting : [.. stones.Where(stone => stone.Height <= limit)];
        var plant = plants[random.Next(plants.Length)];
        // keeps an obstacle in the middle of the tile that it blocks
        var shift = isObstacle ? Vector2.Zero : new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 0.5f;
        // lets the graves look at the camera
        var yaw = stones == s_graves && !isTree ? (random.NextSingle() - 0.5f) * 0.6f : random.NextSingle() * MathHelper.TwoPi;
        yield return Create(plant.Model, plant.Scale * (0.9f + (0.1f * random.NextSingle())), plant.Height, tile.ToVector2() + shift, yaw);
    }

    private IEnumerable<Piece> GetExit(Point tile)
    {
        var place = tile.ToVector2();
        yield return Create("halloween/arch", 0.5f, 2.2f, place + new Vector2(0, _isExitDown ? -1.1f : -0.3f), 0);
        if (_isExitDown)
        {
            // sinks the stairs under the ground, with the steps toward the camera
            yield return new Piece("dungeon/stairs", Matrix.CreateScale(0.2f, 0.25f, 0.25f) * Matrix.CreateTranslation(tile.X, -1.275f, tile.Y - 0.5f), 0);
            foreach (var x in Enumerable.Range(-1, 3))
            {
                foreach (var y in Enumerable.Range(-1, 3).Where(y => x != 0 || y != 0))
                {
                    yield return new Piece("dungeon/floor_tile_small", Matrix.CreateScale(0.5f) * Matrix.CreateTranslation(tile.X + x, 0.03f, tile.Y + y), 0);
                }
            }
        }
    }

    private IEnumerable<Piece> GetEntrance(Point tile)
    {
        var place = tile.ToVector2();
        yield return _place.Ground switch
        {
            Ground.Wood => Create("halloween/post_lantern", 0.42f, 1.4f, place + new Vector2(-1.1f, -0.9f), 0),
            Ground.Graveyard => Create("halloween/crypt", 0.44f, 3.5f, place + new Vector2(0, -3.1f), 0),
            _ => Create("halloween/arch", 0.5f, 2.2f, place + new Vector2(0, -0.9f), 0)
        };
    }

    private bool IsBuilding(Point tile)
    {
        var offset = tile - _dungeon.Start;
        return _place.Ground == Ground.Graveyard && Math.Abs(offset.X) <= 1 && offset.Y is >= -5 and <= -2;
    }

    private Piece Create(string model, float scale, float height, Vector2 position, float yaw)
    {
        var world = Matrix.CreateScale(scale) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(position.X, GetHeight(position), position.Y);
        return new Piece(model, world, height);
    }

    private sealed record Plant(string Model, float Scale, float Height);
}
