using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Puts the small things of a real city on its pavements and roofs: benches, bins, hydrants, boxes, flowers, shelters and water tanks.
/// </summary>
public static class StreetFurniture
{
    private static readonly Color s_iron = new(40, 44, 44);
    private static readonly Color s_wood = new(116, 84, 58);
    private static readonly Color[] s_flowers = [new(168, 60, 74), new(186, 142, 58), new(142, 92, 150), new(188, 186, 178)];
    private static readonly Color[] s_papers = [new(150, 46, 42), new(44, 78, 128), new(170, 140, 54)];

    /// <summary>
    /// Goes along both sides of a street.
    /// </summary>
    /// <param name="canStand">Tells if a circle on the pavement is free.</param>
    public static void AddAlong(Street street, MeshBuilder solids, Obstacles obstacles, Func<Vector2, float, bool> canStand, Random random)
    {
        var points = Lines.Resample(street.Points, 17, false);
        var isAvenue = street.Name is { } name && (name.Contains("Michigan", StringComparison.Ordinal) || name.Contains("State Street", StringComparison.Ordinal) || name.Contains("Dock", StringComparison.Ordinal));
        for (var i = 0; i < points.Count - 1; i++)
        {
            var way = Vector2.Normalize(points[i + 1] - points[i]);
            foreach (var side in new[] { -1, 1 })
            {
                // draws the number first, so that a place that is not free changes nothing after it
                var kind = random.NextSingle();
                var color = random.Next(12);
                var away = new Vector2(-way.Y, way.X) * side;
                var place = Vector2.Lerp(points[i], points[i + 1], 0.2f) + (away * ((street.Width / 2) + 1.3f));
                if (kind > 0.62f || !canStand(place, 2.2f))
                {
                    continue;
                }

                var ground = Pavement.Height;
                switch (kind)
                {
                    case < 0.09f:
                        AddHydrant(solids, place, ground);
                        obstacles.AddPost(place, 0.2f);
                        break;
                    case < 0.21f:
                        AddBin(solids, place, ground);
                        obstacles.AddPost(place, 0.35f);
                        break;
                    case < 0.27f:
                        solids.Beam(At(place, ground + 0.25f), At(place, ground + 1.15f), 0.55f, 0.55f, new Color(38, 66, 118), Plain(0.4f));
                        solids.Beam(At(place - (way * 0.27f), ground + 1.32f), At(place + (way * 0.27f), ground + 1.32f), 0.42f, 0.2f, new Color(38, 66, 118), Plain(0.4f));
                        obstacles.AddPost(place, 0.4f);
                        break;
                    case < 0.34f:
                        for (var j = -1; j <= 1; j++)
                        {
                            var box = place + (way * j * 0.62f);
                            solids.Beam(At(box, ground + 0.2f), At(box, ground + 1.15f), 0.5f, 0.45f, s_papers[(color + j + 3) % s_papers.Length], Plain(0.5f));
                            obstacles.AddPost(box, 0.35f);
                        }

                        break;
                    case < 0.46f:
                        AddBench(solids, place, way, away, ground);
                        obstacles.AddPost(place - (way * 0.6f), 0.4f);
                        obstacles.AddPost(place + (way * 0.6f), 0.4f);
                        break;
                    case < 0.49f when street.Width > 10 && canStand(place + (way * 2.4f), 1.4f) && canStand(place - (way * 2.4f), 1.4f):
                        AddShelter(solids, obstacles, place + (away * 0.5f), way, away, ground);
                        break;
                    case > 0.5f when isAvenue && canStand(place + (way * 1.6f), 1) && canStand(place - (way * 1.6f), 1):
                        AddFlowers(solids, obstacles, place, way, ground, s_flowers[color % s_flowers.Length], random.Next());
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Adds a tank of wood on its legs, as the old roofs of Chicago have.
    /// </summary>
    public static void AddWaterTank(MeshBuilder solids, Vector2 place, float roof)
    {
        const int sides = 12;
        const float radius = 1.9f;
        foreach (var leg in new Vector2[] { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) })
        {
            solids.Beam(At(place + (leg * 1.2f), roof - 0.5f), At(place + (leg * 1.2f), roof + 3), 0.2f, 0.2f, s_iron, Plain(0.6f, 0.3f));
        }

        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Car.GetForward(i * MathHelper.TwoPi / sides) * radius, Car.GetForward((i + 1) * MathHelper.TwoPi / sides) * radius);
            var outside = Vector3.Normalize(At(a + b));
            solids.Quad(At(place + a, roof + 3), At(place + b, roof + 3), At(place + b, roof + 6.6f), At(place + a, roof + 6.6f), outside, i % 2 == 0 ? s_wood : new Color(104, 75, 52), Plain());
            solids.Quad(At(place, roof + 7.7f), At(place + (a * 1.08f), roof + 6.55f), At(place + (b * 1.08f), roof + 6.55f), At(place, roof + 7.7f), Vector3.Normalize(outside + Vector3.Up), new Color(74, 70, 66), Plain());
            solids.Quad(At(place, roof + 3), At(place + a, roof + 3), At(place + b, roof + 3), At(place, roof + 3), Vector3.Down, s_iron, Plain());
        }

        foreach (var height in new[] { 3.6f, 4.8f, 6 })
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (Car.GetForward(i * MathHelper.TwoPi / sides) * (radius + 0.03f), Car.GetForward((i + 1) * MathHelper.TwoPi / sides) * (radius + 0.03f));
                solids.Quad(At(place + a, roof + height), At(place + b, roof + height), At(place + b, roof + height + 0.1f), At(place + a, roof + height + 0.1f), Vector3.Normalize(At(a + b)), s_iron, Plain(0.5f, 0.3f));
            }
        }
    }

    private static void AddHydrant(MeshBuilder solids, Vector2 place, float ground)
    {
        var red = new Color(146, 42, 36);
        solids.Beam(At(place, ground), At(place, ground + 0.6f), 0.24f, 0.24f, red, Plain(0.5f));
        solids.Beam(At(place, ground + 0.6f), At(place, ground + 0.74f), 0.16f, 0.16f, red, Plain(0.5f));
        solids.Beam(At(place - new Vector2(0.21f, 0), ground + 0.52f), At(place + new Vector2(0.21f, 0), ground + 0.52f), 0.13f, 0.13f, new Color(170, 168, 160), Plain(0.4f, 0.3f));
    }

    private static void AddBin(MeshBuilder solids, Vector2 place, float ground)
    {
        solids.Beam(At(place, ground), At(place, ground + 0.95f), 0.55f, 0.55f, s_iron, Plain(0.6f));
        solids.Beam(At(place, ground + 0.95f), At(place, ground + 1.05f), 0.62f, 0.62f, new Color(62, 66, 66), Plain(0.4f, 0.3f));
    }

    private static void AddBench(MeshBuilder solids, Vector2 place, Vector2 way, Vector2 away, float ground)
    {
        var (from, to) = (place - (way * 0.9f), place + (way * 0.9f));
        for (var i = 0; i < 3; i++)
        {
            var across = away * ((i - 1) * 0.16f);
            solids.Beam(At(from + across, ground + 0.48f), At(to + across, ground + 0.48f), 0.13f, 0.05f, s_wood, Plain());
        }

        foreach (var height in new[] { 0.72f, 0.9f })
        {
            // turns its back to the road
            solids.Beam(At(from - (away * 0.27f), ground + height), At(to - (away * 0.27f), ground + height), 0.05f, 0.13f, s_wood, Plain());
        }

        foreach (var end in new[] { from + (way * 0.12f), to - (way * 0.12f) })
        {
            solids.Beam(At(end - (away * 0.24f), ground), At(end - (away * 0.24f), ground + 0.9f), 0.06f, 0.06f, s_iron, Plain(0.5f, 0.3f));
            solids.Beam(At(end + (away * 0.2f), ground), At(end + (away * 0.2f), ground + 0.44f), 0.06f, 0.06f, s_iron, Plain(0.5f, 0.3f));
        }
    }

    private static void AddShelter(MeshBuilder solids, Obstacles obstacles, Vector2 place, Vector2 way, Vector2 away, float ground)
    {
        var (from, to) = (place - (way * 2), place + (way * 2));
        foreach (var post in new[] { from - (away * 0.6f), to - (away * 0.6f), from + (away * 0.6f), to + (away * 0.6f) })
        {
            solids.Beam(At(post, ground), At(post, ground + 2.5f), 0.09f, 0.09f, s_iron, Plain(0.5f, 0.3f));
            obstacles.AddPost(post, 0.1f);
        }

        solids.Beam(At(from - (way * 0.2f), ground + 2.62f), At(to + (way * 0.2f), ground + 2.62f), 1.6f, 0.12f, new Color(92, 98, 100), Plain(0.3f, 0.2f));
        // closes the side of the houses with a dark pane
        solids.Beam(At(from + (away * 0.6f), ground + 2.3f), At(to + (away * 0.6f), ground + 2.3f), 0.04f, 1.9f, new Color(56, 66, 72), Plain(0.12f));
        obstacles.AddWall(from + (away * 0.6f), to + (away * 0.6f));
        solids.Beam(At(from + (way * 0.6f) + (away * 0.3f), ground + 0.5f), At(to - (way * 0.6f) + (away * 0.3f), ground + 0.5f), 0.35f, 0.06f, s_wood, Plain());
    }

    private static void AddFlowers(MeshBuilder solids, Obstacles obstacles, Vector2 place, Vector2 way, float ground, Color color, int seed)
    {
        var (from, to) = (place - (way * 1.4f), place + (way * 1.4f));
        solids.Beam(At(from, ground + 0.5f), At(to, ground + 0.5f), 0.9f, 0.5f, new Color(142, 138, 130), Plain());
        solids.Beam(At(from + (way * 0.1f), ground + 0.72f), At(to - (way * 0.1f), ground + 0.72f), 0.7f, 0.22f, new Color(62, 84, 46), Plain());
        var random = new Random(seed);
        for (var i = 0; i < 16; i++)
        {
            var spot = Vector2.Lerp(from, to, 0.08f + (random.NextSingle() * 0.84f)) + (new Vector2(-way.Y, way.X) * ((random.NextSingle() * 0.56f) - 0.28f));
            solids.Beam(At(spot, ground + 0.7f), At(spot, ground + 0.8f + (random.NextSingle() * 0.16f)), 0.15f, 0.15f, color, Plain());
        }

        for (var i = -1; i <= 1; i++)
        {
            obstacles.AddPost(place + (way * i * 0.95f), 0.5f);
        }
    }
}
