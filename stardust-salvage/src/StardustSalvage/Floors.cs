using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Computes the pictures of the floors, as shades that repeat without a border. A half leaves the color under it as it is.
/// </summary>
public static class Floors
{
    public static float[] GetGrain(Floor floor, int size)
    {
        var shades = Fill(size, (x, y) => floor switch
        {
            Floor.Sand => 0.5f + (0.045f * MathF.Sin(MathHelper.TwoPi * ((y * 9) + (0.9f * (Cloud(x, y, 3, 1) - 0.5f) * 3)))) + (0.1f * (Cloud(x, y, 90, 2) - 0.5f))
                + (0.1f * (Cloud(x, y, 6, 3) - 0.5f)),
            Floor.Snow => 0.5f + (0.09f * (Cloud(x, y, 5, 1) - 0.5f)) + (0.05f * (Cloud(x, y, 60, 2) - 0.5f)),
            Floor.Plates => GetPlate(x, y),
            _ => 0.49f + (0.2f * (Cloud(x, y, 7, 1) - 0.5f)) + (0.16f * (Cloud(x, y, 28, 2) - 0.5f)) + (0.15f * (Cloud(x, y, 110, 3) - 0.5f))
        });
        if (floor is Floor.Earth or Floor.Sand)
        {
            AddStones(shades, size, floor == Floor.Earth ? 230 : 70);
        }

        return shades;
    }

    /// <summary>
    /// Gets large soft stains, which are never lighter than the color under them.
    /// </summary>
    public static float[] GetStains(int size, float strength)
    {
        return Fill(size, (x, y) => 1 - (strength * MathHelper.SmoothStep(0, 1, MathHelper.Clamp((Cloud(x, y, 5, 8) - 0.35f) * 2.6f, 0, 1))) - (strength * 0.5f
            * Cloud(x, y, 17, 9)));
    }

    private static float[] Fill(int size, Func<float, float, float> get)
    {
        var shades = new float[size * size];
        Parallel.For(0, size, y =>
        {
            for (var x = 0; x < size; x++)
            {
                shades[(y * size) + x] = MathHelper.Clamp(get((x + 0.5f) / size, (y + 0.5f) / size), 0, 1);
            }
        });
        return shades;
    }

    /// <summary>
    /// Draws four metal plates with seams and screws: two are plain, one has a tread and one has a grid.
    /// </summary>
    private static float GetPlate(float x, float y)
    {
        var (column, row) = ((int)(x * 2), (int)(y * 2));
        var (u, v) = ((x * 2) - column, (y * 2) - row);
        var shade = 0.5f + (0.05f * (Cloud(x, y, 9, 4) - 0.5f)) + (0.07f * (Cloud(x * 0.5f, y, 140, 5) - 0.5f));
        var edge = MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v));
        if (edge < 0.008f)
        {
            return 0.3f;
        }

        if (edge < 0.018f)
        {
            return shade + 0.06f;
        }

        var (cornerX, cornerY) = (MathF.Min(u, 1 - u) - 0.06f, MathF.Min(v, 1 - v) - 0.06f);
        var screw = MathF.Sqrt((cornerX * cornerX) + (cornerY * cornerY));
        if (screw < 0.017f)
        {
            return screw < 0.012f ? shade + 0.07f : 0.38f;
        }

        var isInside = edge > 0.12f;
        if (isInside && (column, row) == (0, 1))
        {
            // sets short raised lines at right angles, as on the floor of a truck
            var (a, b) = ((u * 9) - MathF.Floor(u * 9), (v * 9) - MathF.Floor(v * 9));
            var isEven = ((int)(u * 9) + (int)(v * 9)) % 2 == 0;
            var (along, across) = isEven ? (a, b) : (b, a);
            return along is > 0.14f and < 0.86f && MathF.Abs(across - 0.5f) < 0.09f ? shade + 0.055f : MathF.Abs(across - 0.62f) < 0.04f && along is > 0.14f and < 0.86f
                ? shade - 0.06f : shade;
        }

        if (isInside && (column, row) == (1, 0) && u is > 0.3f and < 0.7f)
        {
            return (v * 16) - MathF.Floor(v * 16) < 0.45f ? shade - 0.13f : shade + 0.02f;
        }

        return shade;
    }

    /// <summary>
    /// Lays small stones into the ground, with their light above and their shadow below.
    /// </summary>
    private static void AddStones(float[] shades, int size, int count)
    {
        var random = new Random(3);
        for (var i = 0; i < count; i++)
        {
            var (centerX, centerY, radius) = (random.Next(size), random.Next(size), 2 + (6 * MathF.Pow(random.NextSingle(), 3)));
            var tone = 0.5f + (0.14f * (random.NextSingle() - 0.4f));
            for (var y = (int)-radius - 2; y <= radius + 2; y++)
            {
                for (var x = (int)-radius - 2; x <= radius + 2; x++)
                {
                    var index = ((centerY + y + size) % size * size) + ((centerX + x + size) % size);
                    var distance = MathF.Sqrt((x * x) + (y * y * 1.5f)) / radius;
                    if (distance < 1)
                    {
                        shades[index] = MathHelper.Clamp(tone - (0.08f * (x + y) / radius), 0, 1);
                    }
                    else if (x + y > 0 && distance < 1.35f)
                    {
                        shades[index] *= 0.82f;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Gets a soft noise from 0 to 1, which repeats after 1.
    /// </summary>
    private static float Cloud(float x, float y, int cells, int seed)
    {
        var (total, weight, sum) = (0f, 1f, 0f);
        for (var layer = 0; layer < 2; layer++, cells *= 2, weight *= 0.5f)
        {
            var (px, py) = (x * cells, y * cells);
            var (column, row) = ((int)MathF.Floor(px), (int)MathF.Floor(py));
            var (u, v) = (MathHelper.SmoothStep(0, 1, px - column), MathHelper.SmoothStep(0, 1, py - row));
            total += weight * MathHelper.Lerp(MathHelper.Lerp(Get(column, row), Get(column + 1, row), u), MathHelper.Lerp(Get(column, row + 1), Get(column + 1, row + 1), u), v);
            sum += weight;

            float Get(int a, int b)
            {
                var hash = (uint)((((a % cells) + cells) % cells * 374761393) + (((b % cells) + cells) % cells * 668265263) + (seed * 1274126177));
                hash = (hash ^ (hash >> 13)) * 1274126177;
                return ((hash ^ (hash >> 16)) & 0xffff) / 65535f;
            }
        }

        return total / sum;
    }
}
