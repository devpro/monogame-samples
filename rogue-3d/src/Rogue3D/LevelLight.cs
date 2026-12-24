using Microsoft.Xna.Framework;

namespace Rogue3D;

/// <summary>
/// Lights the tiles that the hero knows, from the distance only.
/// The line of sight changes at each step, so a light that depends on it would flicker.
/// </summary>
public sealed class LevelLight
{
    private const float NearLight = 1.9f;
    private const float SightLight = 1.2f;
    private const float FarLight = 0.5f;
    public const float SightDistance = 7;
    private const float FadeDistance = 5;
    private const float OutsideLight = 1.35f;
    private const float FarOutsideLight = 1.05f;
    private const float OutsideDistance = 14;

    private readonly float[,] _brightness = new float[Dungeon.Width, Dungeon.Height];
    private readonly bool[,] _isRock = new bool[Dungeon.Width, Dungeon.Height];

    private readonly bool _isOutside;

    public LevelLight(Dungeon dungeon, bool isOutside = false)
    {
        _isOutside = isOutside;
        foreach (var tile in GetTiles())
        {
            _isRock[tile.X, tile.Y] = GetAround(tile).All(other => dungeon[other] == Tile.Wall);
        }
    }

    public float this[Point tile] => _brightness[tile.X, tile.Y];

    public void Update(RogueWorld world, float elapsed)
    {
        var blend = 1 - MathF.Exp(-5 * elapsed);
        // shows everything outside, because the sky does not need a torch
        foreach (var tile in GetTiles().Where(tile => _isOutside || world.IsExplored(tile)))
        {
            var distance = Vector2.Distance(tile.ToVector2(), world.Hero.Position);
            var target = _isOutside ? MathHelper.Lerp(OutsideLight, FarOutsideLight, MathHelper.Clamp(distance / OutsideDistance, 0, 1))
                : distance < SightDistance
                ? MathHelper.Lerp(NearLight, SightLight, distance / SightDistance)
                : MathHelper.Lerp(SightLight, FarLight, MathHelper.Clamp((distance - SightDistance) / FadeDistance, 0, 1));
            _brightness[tile.X, tile.Y] = MathHelper.Lerp(_brightness[tile.X, tile.Y], target, blend);
        }
    }

    /// <summary>
    /// Gets the light to draw. The rock behind the walls takes the light around it, because its darkness would spread over them.
    /// </summary>
    public float GetShown(Point tile)
    {
        return _isRock[tile.X, tile.Y] ? GetAround(tile).Max(other => this[other]) : this[tile];
    }

    /// <summary>
    /// Gets how strong the light is for a thing on a tile, from 0 to 1.
    /// </summary>
    public float GetStrength(Point tile)
    {
        return MathHelper.Clamp(this[tile] / SightLight, 0, 1);
    }

    private static IEnumerable<Point> GetTiles()
    {
        return Enumerable.Range(0, Dungeon.Width).SelectMany(x => Enumerable.Range(0, Dungeon.Height).Select(y => new Point(x, y)));
    }

    private static IEnumerable<Point> GetAround(Point tile)
    {
        return Enumerable.Range(-1, 3).SelectMany(x => Enumerable.Range(-1, 3).Select(y => tile + new Point(x, y))).Where(Dungeon.Contains);
    }
}
