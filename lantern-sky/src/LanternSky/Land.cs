using Microsoft.Xna.Framework;

namespace LanternSky;

/// <summary>
/// The ground of a region, as a height for each place.
/// </summary>
public sealed class Land
{
    /// <summary>
    /// The distance from the middle at which the ship is turned back.
    /// </summary>
    public const float Border = 2300;

    // makes room for a tower, because it would hang in the air on a slope
    private const float YardRadius = 46;

    private readonly (Vector2 Place, float Height)[] _yards;

    public Land(Region region)
    {
        Region = region;
        _yards = [.. region.Lanterns.Select(lantern => (lantern.Place, GetYardHeight(lantern.Place)))];
    }

    public Region Region { get; }

    /// <summary>
    /// Gets the height of the water or of the clouds, over which the ship always stays.
    /// </summary>
    public float Surface => Region.Kind is RegionKind.Snow ? -200 : 0;

    public float GetHeight(Vector2 place)
    {
        var height = GetWild(place);
        foreach (var (yard, level) in _yards)
        {
            var distance = Vector2.Distance(yard, place);
            if (distance < YardRadius * 4)
            {
                height = MathHelper.Lerp(level, height, Noise.Smooth((distance - YardRadius) / (YardRadius * 3)));
            }
        }

        return height;
    }

    /// <summary>
    /// Gets the lowest height over which something can fly.
    /// </summary>
    public float GetFloor(Vector2 place)
    {
        return MathF.Max(Surface, GetHeight(place));
    }

    private float GetYardHeight(Vector2 place)
    {
        return Region.Kind switch
        {
            RegionKind.Sea => 16,
            RegionKind.Rain or RegionKind.Night => 14,
            RegionKind.Clouds => 34,
            _ => GetWild(place)
        };
    }

    private float GetWild(Vector2 place)
    {
        return Region.Kind switch
        {
            RegionKind.Sea => GetIslands(place),
            RegionKind.Canyon => GetCanyon(place),
            RegionKind.Snow => GetMountains(place),
            RegionKind.Rain => GetPillars(place),
            RegionKind.Blossom => GetTerraces(place),
            RegionKind.Night => GetFen(place),
            RegionKind.Ember => GetVolcanoes(place),
            _ => GetNeedles(place)
        };
    }

    private static float GetIslands(Vector2 place)
    {
        var shape = Noise.Sum((place / 620) + new Vector2(3.4f, 8.1f), 6);
        // rises softly from the water, then steeply, so that each island has a beach and a cliff
        var rise = MathF.Max(0, shape - 0.52f);
        var height = (rise * 130) + (900 * rise * rise) + (2600 * rise * rise * rise);
        height += Noise.Crests(place / 240, 5) * 95 * Noise.Smooth((rise - 0.04f) / 0.13f);
        return shape < 0.52f ? (shape - 0.52f) * 260 : height;
    }

    private static float GetCanyon(Vector2 place)
    {
        // bends the river, because a straight one has no surprise
        var bend = new Vector2(Noise.Sum(place / 700, 3) - 0.5f, Noise.Sum((place / 700) + new Vector2(9, 4), 3) - 0.5f) * 520;
        var river = MathF.Abs((Noise.Get((place.X + bend.X) / 820, (place.Y + bend.Y) / 820) * 2) - 1);
        var wall = Noise.Smooth((river - 0.12f) / 0.3f);
        var height = wall * (215 + (Noise.Sum(place / 480, 4) * 120));
        // cuts the walls into steps, as layers of hard and soft stone do
        const float step = 46;
        var layer = MathF.Floor(height / step);
        var part = (height / step) - layer;
        height = (layer + Noise.Smooth((part - 0.52f) / 0.42f)) * step;
        return height + (Noise.Sum(place / 90, 4) * 14) - 12;
    }

    private static float GetMountains(Vector2 place)
    {
        var crests = Noise.Crests((place / 1050) + new Vector2(2.2f, 5.3f), 7);
        return 30 + (crests * 760) + (Noise.Sum(place / 260, 4) * 46);
    }

    private static float GetPillars(Vector2 place)
    {
        const float cell = 230;
        var plain = (Noise.Sum(place / 330, 4) - 0.47f) * 95;
        var height = MathF.Min(plain, 16 + (plain * 0.2f));
        var (column, row) = ((int)MathF.Floor(place.X / cell), (int)MathF.Floor(place.Y / cell));
        // bends the walls, because a round tower does not look like a rock
        var bent = place + (new Vector2(Noise.Sum(place / 58, 3) - 0.5f, Noise.Sum((place / 58) + new Vector2(7, 3), 3) - 0.5f) * 58);
        for (var i = 0; i < 9; i++)
        {
            var (x, y) = (column + (i % 3) - 1, row + (i / 3) - 1);
            if (Noise.Pick(x, y) < 0.42f)
            {
                continue;
            }

            var middle = new Vector2(x + 0.2f + (Noise.Pick(x + 71, y) * 0.6f), y + 0.2f + (Noise.Pick(x, y + 53) * 0.6f)) * cell;
            var radius = 44 + (Noise.Pick(x + 19, y + 37) * 48);
            var part = 1 - (Vector2.Distance(bent, middle) / radius);
            if (part > 0)
            {
                var top = 110 + (Noise.Pick(x + 5, y + 91) * 250);
                height = MathF.Max(height, (top * Noise.Smooth(part * 2.5f) * (0.8f + (0.2f * part))) + ((Noise.Sum(place / 26, 3) - 0.5f) * 16) - 4);
            }
        }

        return height;
    }

    private static float GetTerraces(Vector2 place)
    {
        var bend = new Vector2(Noise.Sum(place / 600, 3) - 0.5f, Noise.Sum((place / 600) + new Vector2(4, 9), 3) - 0.5f) * 420;
        var river = MathF.Abs((Noise.Get(((place.X + bend.X) / 1300) + 2.6f, ((place.Y + bend.Y) / 1300) + 0.4f) * 2) - 1);
        var height = Noise.Smooth((river - 0.05f) / 0.5f) * (60 + (Noise.Sum(place / 560, 5) * 330));
        // makes the steps of old fields, which are flat with a short slope between them
        const float step = 15;
        var layer = MathF.Floor(height / step);
        var stepped = (layer + Noise.Smooth(((height / step) - layer - 0.6f) / 0.36f)) * step;
        return MathHelper.Lerp(stepped, height, Noise.Smooth((height - 130) / 70)) + ((Noise.Sum(place / 80, 3) - 0.5f) * 5) - 7;
    }

    private static float GetFen(Vector2 place)
    {
        var shape = Noise.Sum((place / 400) + new Vector2(5.1f, 2.7f), 5) - 0.49f;
        var height = shape < 0 ? shape * 150 : (shape * 70) + (900 * shape * shape);
        // puts a few dark hills behind the water, which give the fen a border
        return height + (MathF.Pow(Noise.Crests((place / 1250) + new Vector2(1.3f, 6.2f), 5), 3) * 300 * Noise.Smooth(shape * 12));
    }

    private static float GetVolcanoes(Vector2 place)
    {
        const float cell = 1050;
        var bend = new Vector2(Noise.Sum(place / 380, 3) - 0.5f, Noise.Sum((place / 380) + new Vector2(3, 8), 3) - 0.5f) * 300;
        var river = MathF.Abs((Noise.Get((place.X + bend.X) / 700, (place.Y + bend.Y) / 700) * 2) - 1);
        var height = (Noise.Smooth((river - 0.24f) / 0.34f) * (30 + (Noise.Crests(place / 430, 5) * 165))) + (Noise.Sum(place / 70, 3) * 14) - 19;
        var (column, row) = ((int)MathF.Floor(place.X / cell), (int)MathF.Floor(place.Y / cell));
        for (var i = 0; i < 9; i++)
        {
            var (x, y) = (column + (i % 3) - 1, row + (i / 3) - 1);
            if (Noise.Pick(x + 3, y + 11) < 0.4f)
            {
                continue;
            }

            var middle = new Vector2(x + 0.3f + (Noise.Pick(x + 7, y) * 0.4f), y + 0.3f + (Noise.Pick(x, y + 5) * 0.4f)) * cell;
            var distance = Vector2.Distance(place + (bend * 0.16f), middle);
            var top = 330 + (Noise.Pick(x + 23, y + 29) * 230);
            var part = MathF.Max(0, 1 - (distance / (top * 1.05f)));
            var cone = top * MathF.Pow(part, 1.5f) * (0.93f + (0.14f * Noise.Sum(place / 60, 3)));
            // cuts a crater into the top
            height += distance < 64 ? MathF.Min(cone, (top * 0.62f) + (distance * distance * 0.028f)) : cone;
        }

        return height;
    }

    private static float GetNeedles(Vector2 place)
    {
        var shape = Noise.Crests((place / 700) + new Vector2(7.7f, 1.9f), 5);
        return -190 + (MathF.Pow(shape, 2.1f) * 760);
    }
}
