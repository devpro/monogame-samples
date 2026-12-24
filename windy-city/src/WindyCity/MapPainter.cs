using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Paints the large map of the city, as an array of pixels.
/// </summary>
public static class MapPainter
{
    private static readonly Color s_land = new(30, 35, 44);
    private static readonly Color s_house = new(47, 53, 64);
    private static readonly Color s_park = new(38, 62, 50);
    private static readonly Color s_water = new(44, 74, 98);
    private static readonly Color s_street = new(112, 120, 134);
    private static readonly Color s_avenue = new(158, 164, 174);

    /// <param name="scale">The width of a pixel, in meters.</param>
    public static Color[] Paint(CityMap map, Vector2 low, float scale, int width, int height)
    {
        var pixels = new Color[width * height];
        Array.Fill(pixels, s_land);
        foreach (var park in map.Parks)
        {
            Fill([park], s_park);
        }

        // fills the water in one go, because an island is an outline inside another one
        Fill([.. map.Water.Where(ring => MathF.Abs(Polygon.GetArea(ring)) > 4000)], s_water);
        foreach (var building in map.Buildings.Where(building => building.Base < 3))
        {
            Fill([building.Outline], s_house);
        }

        foreach (var street in map.Streets.OrderBy(street => street.Width))
        {
            var (color, half) = (street.Width > 12 ? s_avenue : s_street, MathF.Max(street.Width * 0.42f / scale, 0.5f));
            for (var i = 0; i < street.Points.Length - 1; i++)
            {
                DrawLine((street.Points[i] - low) / scale, (street.Points[i + 1] - low) / scale, half, color);
            }
        }

        return pixels;

        void Fill(IReadOnlyList<Vector2[]> rings, Color color)
        {
            if (rings.Count == 0)
            {
                return;
            }

            var first = Math.Max(0, (int)((rings.Min(ring => ring.Min(point => point.Y)) - low.Y) / scale));
            var last = Math.Min(height - 1, (int)((rings.Max(ring => ring.Max(point => point.Y)) - low.Y) / scale));
            var cuts = new List<float>();
            for (var y = first; y <= last; y++)
            {
                cuts.Clear();
                var line = low.Y + ((y + 0.5f) * scale);
                foreach (var ring in rings)
                {
                    for (var i = 0; i < ring.Length; i++)
                    {
                        var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
                        if (a.Y > line != b.Y > line)
                        {
                            cuts.Add((((b.X - a.X) * (line - a.Y) / (b.Y - a.Y)) + a.X - low.X) / scale);
                        }
                    }
                }

                cuts.Sort();
                for (var i = 0; i + 1 < cuts.Count; i += 2)
                {
                    var (from, to) = (Math.Max(0, (int)MathF.Round(cuts[i])), Math.Min(width, (int)MathF.Round(cuts[i + 1])));
                    if (to > from)
                    {
                        Array.Fill(pixels, color, (y * width) + from, to - from);
                    }
                }
            }
        }

        void DrawLine(Vector2 from, Vector2 to, float half, Color color)
        {
            var (start, end) = (Vector2.Min(from, to) - new Vector2(half), Vector2.Max(from, to) + new Vector2(half));
            for (var y = Math.Max(0, (int)start.Y); y <= Math.Min(height - 1, (int)end.Y); y++)
            {
                for (var x = Math.Max(0, (int)start.X); x <= Math.Min(width - 1, (int)end.X); x++)
                {
                    var place = new Vector2(x + 0.5f, y + 0.5f);
                    if (Vector2.DistanceSquared(place, Vector2.Lerp(from, to, RoutePlanner.GetShare(from, to, place))) <= half * half)
                    {
                        pixels[(y * width) + x] = color;
                    }
                }
            }
        }
    }
}
