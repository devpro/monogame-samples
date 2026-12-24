using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// Longnoon: an island where the sun has not moved for a very long time.
/// </summary>
public sealed class Island : SeaLand
{
    public Island()
    {
        // always builds the same island, because the player learns the way
        var random = new Random(53);
        AddLanding();
        AddDials();
        AddRuins();
        AddFirstStone();
        AddPlants(random);
        Close();
    }

    public static Vector2 FirstStone { get; } = new(0, -117);

    public override LandKind Kind => LandKind.Island;

    public override Vector2 Start => new(0, 64);

    public override Vector2 Square => new(0, 53);

    public override Vector2 Lake => new(70, -60);

    public override Vector2 Gate => new(0, RidgeY);

    public override Vector2 Arena => new(0, -104);

    public override FighterKind BossKind => FighterKind.Solenne;

    public override IReadOnlyList<Landmark> Marks => Landmarks.OfIsland;

    public override (Vector3 Deep, Vector3 Light) SeaColors => (new(0.16f, 0.44f, 0.54f), new(0.34f, 0.63f, 0.66f));

    public override IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Landing, "Longnoon", new Vector2(0, 54), 22),
        new(Place.WarmPools, "The Warm Pools", new Vector2(48, 8), 18),
        new(Place.PalmGrove, "The Palm Grove", new Vector2(-45, 16), 18),
        new(Place.OldGarden, "The Old Garden", new Vector2(-32, -42), 18),
        new(Place.FirstStone, "The First Stone", new Vector2(0, -106), 20)
    ];

    public override IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 64), new(0, 38), new(4, 20), new(-3, 2), new(4, -18), new(5, -38), new(-1, -54), new(0, -68), new(0, -106)],
        [new(3, 18), new(18, 14), new(34, 9)],
        [new(1, 14), new(-16, 18), new(-30, 17)],
        [new(4, -28), new(-8, -36), new(-18, -41)],
        [new(4, -34), new(20, -38), new(32, -36)]
    ];

    public override IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; } =
    [
        (FighterKind.Basker, 7, 15), (FighterKind.Basker, 2, 11), (FighterKind.Basker, -6, 1), (FighterKind.Dazzler, 3, -5),
        (FighterKind.Basker, 38, 14), (FighterKind.Basker, 41, 3), (FighterKind.Dazzler, 58, 9), (FighterKind.Sentinel, 54, 2),
        (FighterKind.Sentinel, -38, 9), (FighterKind.Basker, -36, 23), (FighterKind.Basker, -52, 24), (FighterKind.Dazzler, -55, 14),
        (FighterKind.Basker, 7, -21), (FighterKind.Sentinel, 2, -25), (FighterKind.Dazzler, 9, -38), (FighterKind.Basker, 24, -40),
        (FighterKind.Sentinel, 34, -33), (FighterKind.Basker, 37, -40),
        (FighterKind.Basker, -24, -34), (FighterKind.Sentinel, -26, -46), (FighterKind.Dazzler, -42, -40), (FighterKind.Basker, -36, -52), (FighterKind.Basker, -38, -34)
    ];

    protected override (Vector2 Center, float Radius)[] Halls { get; } =
    [
        (new(0, 54), 23), (new(48, 8), 19), (new(-45, 16), 19), (new(0, 10), 21), (new(-32, -42), 19), (new(3, -26), 17), (new(32, -37), 13), (new(0, -58), 12), (new(0, -106), 18)
    ];

    protected override float HalfWay => 6;

    public override bool HasGrass(Vector2 place)
    {
        return GetShore(place) < -6.5f && GetPathDistance(place) > 2 && place.Y > RidgeY
            && Dials.All.All(dial => Vector2.Distance(dial.Center, place) > 10);
    }

    public override float GetHeight(Vector2 point)
    {
        var shore = GetShore(point);
        var flat = Smooth((Vector2.Distance(point, Square) - 14) / 10) * Smooth((Vector2.Distance(point, Arena) - 20) / 8);
        foreach (var dial in Dials.All)
        {
            // keeps the ground of the mirrors level, because the light goes straight
            flat *= Smooth((Vector2.Distance(point, dial.Center) - 10) / 7);
        }

        var hill = Smooth((-shore - 3) / 13) * flat * (0.8f + (2.8f * Noise((point / 17) + new Vector2(5, 60))));
        var beach = MathHelper.Lerp(0.7f, -4.5f, Smooth((shore + 2.6f) / 7));
        return beach + hill;
    }

    public override float GetDanger(Vector2 place)
    {
        return place.Y < -14 ? 1.6f : 1.45f;
    }

    public override Look GetLook(Vector2 place, Chapter chapter, int count)
    {
        // lets the sun go down a little with each dial that sleeps
        return chapter == Chapter.TheEvening ? Look.Sunset : Look.Lerp(Look.Noon, Look.Afternoon, count / 3f);
    }

    public override Color GetGroundColor(Vector2 place)
    {
        var noise = Noise(place / 4);
        var shore = GetShore(place);
        // stays under the white of a real beach, which would tire the eyes
        var sand = Vector3.Lerp(new Vector3(0.7f, 0.62f, 0.46f), new Vector3(0.76f, 0.68f, 0.52f), noise);
        var grass = Vector3.Lerp(new Vector3(0.42f, 0.56f, 0.3f), new Vector3(0.52f, 0.62f, 0.34f), noise);
        var green = Smooth((-shore - 5.5f) / 4) * Smooth((GetPathDistance(place) - 1.6f) / 2) * Smooth((place.Y - RidgeY - 6) / 8);
        var color = Vector3.Lerp(sand, grass, green * 0.9f);
        foreach (var dial in Dials.All)
        {
            var paved = 1 - Smooth((Vector2.Distance(place, dial.Center) - 8.5f) / 2.5f);
            color = Vector3.Lerp(color, new Vector3(0.62f, 0.58f, 0.52f) * (0.92f + (0.12f * noise)), paved * 0.8f);
        }

        color = Vector3.Lerp(color, new Vector3(0.64f, 0.6f, 0.54f), (1 - Smooth((Vector2.Distance(place, Arena) - 12) / 4)) * 0.7f);
        // makes the sand dark where the waves reach it
        color = Vector3.Lerp(color, new Vector3(0.5f, 0.45f, 0.36f), Smooth((shore + 1.8f) / 1.6f));
        return new Color(Vector3.Lerp(color, new Vector3(0.3f, 0.5f, 0.52f), Smooth((shore - 0.4f) / 3)));
    }

    private void AddLanding()
    {
        Add("medieval/resource_lumber", Square.X, Square.Y, 0, 4, 1.4f);
        Add("craft/ship", 9, 83, 74, 1, 0, WaterLevel);
        Add("medieval/tent", -14, 47, 70, 6, 1.7f);
        Add("medieval/tent", -15, 60, 110, 6, 1.7f);
        Add("medieval/building_home_B_blue", 16, 48, -100, 6, 3.1f);
        Add("medieval/crate_A_big", 7, 68, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_small", 8.6f, 67, 50, 5.5f, 0.5f);
        Add("medieval/barrel", 6.8f, 70, 0, 5.5f, 0.6f);
        Add("halloween/bench", -3.6f, 55.8f, 40, 1, 0.8f);
        Add("halloween/bench", 3.8f, 55.6f, -40, 1, 0.8f);
        Add("craft/boat", -17, 69, 60, 1, 1.4f);
    }

    private void AddDials()
    {
        foreach (var dial in Dials.All)
        {
            Add("craft/glass", dial.Glass.X, dial.Glass.Y, 0, 1, 0.6f);
            foreach (var mirror in dial.Mirrors)
            {
                Add("craft/foot", mirror.X, mirror.Y, 0, 1, 0.55f);
            }

            Add("craft/foot", dial.Crystal.X, dial.Crystal.Y, 0, 1, 0.7f);
            foreach (var (x, y) in new[] { (-9.4f, -8.4f), (9.4f, -8.4f), (-9.4f, 8.4f), (9.4f, 8.4f) })
            {
                Add("halloween/pillar", dial.Center.X + x, dial.Center.Y + y, 0, 1.1f, 0.8f);
            }
        }
    }

    private void AddRuins()
    {
        Add("medieval/building_destroyed", 40, -31, 120, 6, 4);
        Add("medieval/resource_stone", 28, -44, 40, 5, 1.1f);
        foreach (var side in new[] { -1, 1 })
        {
            Add("halloween/pillar", side * 5.8f, -61, 0, 1.2f, 0.8f);
            Add("halloween/pillar", side * 5.8f, -53, 0, 1.2f, 0.8f);
        }
    }

    private void AddFirstStone()
    {
        Add("craft/first", FirstStone.X, FirstStone.Y, 0, 1, 1.8f);
        for (var i = 0; i < 7; i++)
        {
            // opens the ring toward the gate
            var angle = MathHelper.ToRadians(-90 + ((i - 3) * 36));
            Add("halloween/pillar", Arena.X + (MathF.Cos(angle) * 15.4f), Arena.Y + (MathF.Sin(angle) * 15.4f), 0, 1.3f, 0.9f);
        }
    }

    private void AddPlants(Random random)
    {
        var plants = new List<Vector2>();
        for (var i = 0; i < 9000; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            var isGrove = FindArea(point)?.Place == Place.PalmGrove;
            var spacing = isGrove ? 5.5f : 8.5f;
            if (GetShore(point) > -2 || GetPathDistance(point) < 3.6f || point.Y < RidgeY + 9 || Vector2.Distance(point, Square) < 16
                || Dials.All.Any(dial => Vector2.Distance(dial.Center, point) < 13)
                || Marks.Any(mark => Vector2.Distance(mark.Position, point) < 5)
                || plants.Exists(plant => Vector2.DistanceSquared(plant, point) < spacing * spacing)
                || Props.Any(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 3))
            {
                continue;
            }

            plants.Add(point);
            var size = 0.85f + (random.NextSingle() * 0.4f);
            if (random.Next(6) == 0)
            {
                Add("medieval/rock_single_E", point.X, point.Y, random.Next(360), 6 * size, 1.3f);
            }
            else
            {
                Add("craft/palm", point.X, point.Y, random.Next(360), size, 0.5f);
            }
        }
    }
}
