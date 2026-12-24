using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Completes Navy Pier, whose east half is outside the map: its halls, its streets and its big wheel. The places come from OpenStreetMap too.
/// </summary>
public static class NavyPier
{
    /// <summary>
    /// Is the middle of the wheel, which turns over the roof of the pier.
    /// </summary>
    public static readonly Vector3 Axle = new(1618.2f, 34.2f, -1414);

    private const float WheelRadius = 27;
    private const float RoofHeight = 5;
    private const int CabinCount = 42;

    private static readonly Vector2 s_dome = new(2282, -1429);
    private static readonly Color s_white = new(196, 198, 200);

    public static IReadOnlyList<Building> Buildings { get; } =
    [
        Create("Pier Park", RoofHeight, "#a39c90", [new(1576.5f, -1450.6f), new(1731.7f, -1453), new(1733.3f, -1388.8f), new(1729, -1377), new(1720.2f, -1362), new(1649, -1360), new(1576.5f, -1358.5f)]),
        Create("Navy Pier Skyline Stage", 13, "#c9c6bd",
        [
            new(1649.3f, -1433.9f), new(1642.6f, -1414.2f), new(1650, -1395.3f), new(1701.6f, -1394.1f), new(1711.3f, -1400.6f), new(1718.1f, -1415.9f), new(1711.7f, -1428.6f), new(1711.7f, -1442.4f),
            new(1652.5f, -1440.2f)
        ]),
        Create("Festival Hall", 14, "#a88d78", [new(1791, -1462), new(1791, -1373), new(2131, -1380), new(2131, -1469)]),
        // stands for the stairs at both sides of the hall
        .. new (float X, float Y)[] { (1797.5f, -1376.7f), (1879, -1380.2f), (1961.5f, -1381.9f), (2044, -1383.6f), (2126, -1385.3f), (1878, -1459.3f), (1960, -1461), (2042.5f, -1463), (2125, -1464.5f) }
            .Select(place => Create("Festival Hall", 21, "#8c6a55", CreateBox(new Vector2(place.X, place.Y), new Vector2(5.8f, 6.2f)))),
        Create("Aon Grand Ballroom", 11, "#96705a", [new(2172, -1398), .. Enumerable.Range(0, 17).Select(i => s_dome + (new Vector2(MathF.Sin(i * MathHelper.Pi / 16), MathF.Cos(i * MathHelper.Pi / 16)) * 31)), new(2172, -1460)]),
        Create("Aon Grand Ballroom", 33, "#8c6a55", CreateBox(new Vector2(2262.8f, -1454.8f), new Vector2(4.8f, 4.8f))),
        Create("Aon Grand Ballroom", 33, "#8c6a55", CreateBox(new Vector2(2262.8f, -1404.8f), new Vector2(4.8f, 4.8f))),
        // stands for the halls of the water plant, which is the land north of the pier
        Create("Jardine Water Plant", 11, "#b3a892", CreateBox(new Vector2(1555, -1760), new Vector2(75, 95))),
        Create("Jardine Water Plant", 11, "#b3a892", CreateBox(new Vector2(1740, -1760), new Vector2(75, 95))),
        Create("Jardine Water Plant", 16, "#a39c90", CreateBox(new Vector2(1925, -1740), new Vector2(60, 70)))
    ];

    /// <summary>
    /// Gets the lawn of the water plant.
    /// </summary>
    public static IReadOnlyList<Vector2[]> Parks { get; } = [[new(1420, -1890), new(2020, -1890), new(2020, -1610), new(1420, -1610)]];

    public static IReadOnlyList<Street> Streets { get; } =
    [
        new("Dock Street", 7.8f, false,
        [
            // starts exactly on Streeter Drive, because only a shared point joins two streets
            new(1408.1f, -1348.1f), new(1426.9f, -1348.5f), new(1473.4f, -1349.6f), new(1557.1f, -1351.3f), new(1619.4f, -1353.1f), new(1721.8f, -1355), new(1811.8f, -1356.4f), new(1919.7f, -1358.2f),
            new(2036.1f, -1360.5f), new(2134.6f, -1362.4f), new(2148.5f, -1374.2f), new(2161.7f, -1385.4f), new(2175.1f, -1385.9f), new(2186.3f, -1389.6f), new(2268.1f, -1391.2f), new(2299.2f, -1391.9f),
            new(2310, -1396.1f), new(2317.9f, -1401.8f), new(2325.3f, -1409.8f), new(2329.7f, -1420.5f), new(2330.8f, -1431.7f), new(2329.1f, -1443.4f), new(2324.7f, -1453.2f), new(2316.6f, -1460.9f),
            new(2306.9f, -1466.1f), new(2295.9f, -1468.6f), new(2230, -1467.4f), new(2181.9f, -1466.6f), new(2173.1f, -1478.9f)
        ]),
        new("East Grand Avenue", 7.8f, false, [new(2173.1f, -1478.9f), new(2132.6f, -1478.3f), new(2096.8f, -1477.6f)])
    ];

    /// <summary>
    /// Adds what stands still: the legs of the wheel, the two rides beside it, and the dome at the end.
    /// </summary>
    public static void Build(CityBuilder city)
    {
        var solids = city.Solids;
        foreach (var side in new[] { -3.4f, 3.4f })
        {
            foreach (var foot in new[] { -13f, 13 })
            {
                solids.Beam(new Vector3(Axle.X + side, RoofHeight, Axle.Z + foot), Axle + new Vector3(side, 0.4f, 0), 0.9f, 0.9f, s_white, Plain(0.4f, 0.2f));
            }
        }

        AddRide(solids, new(1584, -1382.5f), 6.4f, new Color(150, 48, 44));
        AddRide(solids, new(1584, -1413.5f), 5.6f, new Color(44, 84, 128));
        AddDome(solids, At(s_dome, 11), 25, 15, new Color(136, 146, 142));
        // makes the roof of the theatre look like the white tent that it is
        AddDome(solids, new Vector3(1680, 13, -1418), 28, 8, new Color(204, 206, 206));
    }

    /// <summary>
    /// Makes the part of the wheel that turns around X, with its middle at zero.
    /// </summary>
    public static MeshBuilder CreateWheel()
    {
        var mesh = new MeshBuilder(100_000);
        const int parts = 42;
        for (var i = 0; i < parts; i++)
        {
            var (a, b) = (GetRim(i, parts), GetRim(i + 1, parts));
            foreach (var side in new[] { -1.5f, 1.5f })
            {
                var aside = new Vector3(side, 0, 0);
                mesh.Beam((a * WheelRadius) + aside, (b * WheelRadius) + aside, 0.34f, 0.34f, s_white, Plain(0.4f, 0.2f));
                mesh.Beam((a * (WheelRadius - 2.6f)) + aside, (b * (WheelRadius - 2.6f)) + aside, 0.2f, 0.2f, s_white, Plain(0.4f, 0.2f));
                if (i % 2 == 0)
                {
                    mesh.Beam(aside * 1.4f, (a * WheelRadius) + aside, 0.2f, 0.2f, s_white, Plain(0.4f, 0.2f));
                }
            }

            mesh.Beam((a * WheelRadius) - new Vector3(1.5f, 0, 0), (a * WheelRadius) + new Vector3(1.5f, 0, 0), 0.2f, 0.2f, s_white, Plain(0.4f, 0.2f));
        }

        mesh.Beam(new(-3.8f, 0.7f, 0), new(3.8f, 0.7f, 0), 1.4f, 1.4f, new Color(150, 152, 156), Plain(0.4f, 0.3f));
        return mesh;
    }

    /// <summary>
    /// Makes one cabin, which hangs under the rim.
    /// </summary>
    public static MeshBuilder CreateCabin()
    {
        var mesh = new MeshBuilder(100_000);
        mesh.Beam(new(-0.95f, -0.3f, 0), new(0.95f, -0.3f, 0), 1.9f, 0.25f, new Color(52, 84, 136), Plain(0.4f));
        mesh.Beam(new(-0.9f, -0.55f, 0), new(0.9f, -0.55f, 0), 1.8f, 1.05f, new Color(40, 48, 56), Plain(0.1f));
        mesh.Beam(new(-0.95f, -1.6f, 0), new(0.95f, -1.6f, 0), 1.9f, 0.75f, new Color(52, 84, 136), Plain(0.4f));
        return mesh;
    }

    /// <summary>
    /// Gets how the wheel stands. It needs five minutes for a turn, a little less than the real one.
    /// </summary>
    public static Matrix GetWheel(float time)
    {
        return Matrix.CreateRotationX(GetTurn(time)) * Matrix.CreateTranslation(Axle);
    }

    /// <summary>
    /// Gets the places of the cabins, which stay upright while the wheel turns.
    /// </summary>
    public static IEnumerable<Matrix> GetCabins(float time)
    {
        var turn = Matrix.CreateRotationX(GetTurn(time));
        return Enumerable.Range(0, CabinCount).Select(i => Matrix.CreateTranslation(Axle + Vector3.Transform(GetRim(i, CabinCount) * WheelRadius, turn)));
    }

    private static float GetTurn(float time)
    {
        return time * MathHelper.TwoPi / 300;
    }

    private static Vector3 GetRim(int index, int count)
    {
        var angle = index * MathHelper.TwoPi / count;
        return new Vector3(0, MathF.Cos(angle), MathF.Sin(angle));
    }

    private static Building Create(string name, float height, string color, Vector2[] outline)
    {
        return new Building(name, height, 0, color, null, outline);
    }

    private static Vector2[] CreateBox(Vector2 middle, Vector2 half)
    {
        return [middle - half, middle + new Vector2(half.X, -half.Y), middle + half, middle + new Vector2(-half.X, half.Y)];
    }

    /// <summary>
    /// Adds a ride with a pointed roof in two colors.
    /// </summary>
    private static void AddRide(MeshBuilder solids, Vector2 middle, float radius, Color color)
    {
        const int sides = 16;
        solids.Beam(At(middle, RoofHeight), At(middle, RoofHeight + 6), 1.6f, 1.6f, s_white, Plain(0.5f));
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Car.GetForward(i * MathHelper.TwoPi / sides) * radius, Car.GetForward((i + 1) * MathHelper.TwoPi / sides) * radius);
            var shade = i % 2 == 0 ? color : s_white;
            var top = At(middle, RoofHeight + 7);
            solids.Quad(top, At(middle + a, RoofHeight + 4.6f), At(middle + b, RoofHeight + 4.6f), top, Vector3.Normalize(At(a + b, radius * 3)), shade, Plain(0.6f));
            solids.Quad(At(middle + a, RoofHeight + 3.9f), At(middle + b, RoofHeight + 3.9f), At(middle + b, RoofHeight + 4.6f), At(middle + a, RoofHeight + 4.6f), Vector3.Normalize(At(a + b)), shade, Plain(0.6f));
            if (i % 2 == 0)
            {
                solids.Beam(At(middle + (a * 0.8f), RoofHeight), At(middle + (a * 0.8f), RoofHeight + 4.4f), 0.12f, 0.12f, new Color(176, 150, 92), Plain(0.4f, 0.3f));
            }
        }
    }

    private static void AddDome(MeshBuilder solids, Vector3 middle, float radius, float height, Color color)
    {
        const int sides = 24;
        const int rings = 6;
        for (var i = 0; i < sides; i++)
        {
            for (var j = 0; j < rings; j++)
            {
                var (a, b, c, d) = (Get(i, j), Get(i + 1, j), Get(i + 1, j + 1), Get(i, j + 1));
                solids.Quad(middle + a, middle + b, middle + c, middle + d, Vector3.Normalize((a + b + c + d) * new Vector3(1, radius * radius / (height * height), 1)), color, Plain(0.5f, 0.1f));
            }
        }

        Vector3 Get(int side, int ring)
        {
            var (around, up) = (side * MathHelper.TwoPi / sides, ring * MathHelper.PiOver2 / rings);
            return new Vector3(MathF.Sin(around) * MathF.Cos(up) * radius, MathF.Sin(up) * height, MathF.Cos(around) * MathF.Cos(up) * radius);
        }
    }
}
