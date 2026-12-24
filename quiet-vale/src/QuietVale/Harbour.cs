using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// A voice that lost its way: who waits for it, and the color of the lantern that burns for it.
/// </summary>
public sealed record LostVoice(string Name, string Owner, Vector3 Color, string ColorName);

/// <summary>
/// Saltwick: a town on quays, in the sea and in the rain, with a breakwater that ends at a lighthouse.
/// </summary>
public sealed class Harbour : Land
{
    private const float HalfQuay = 4.6f;

    private static readonly (Vector2 Center, float Radius)[] s_halls =
    [
        (new(0, 54), 22), (new(-44, 15), 16), (new(46, 8), 17), (new(-36, -42), 15), (new(3, -6), 9), (new(1, -40), 9), (new(0, -66), 10), (new(0, -106), 17)
    ];

    private readonly List<(Vector2 Place, Vector3 Color, float Reach)> _lights = [];

    public Harbour()
    {
        // always builds the same harbour, because the player learns the way
        var random = new Random(47);
        AddTown();
        AddMarket();
        AddBeach();
        AddRopeWalk();
        AddBreakwater();
        AddLanterns();
        AddBoats(random);
        AddCargo(random);
        AddCoast(random);
        Close();
    }

    public static Vector2 Mole { get; } = new(0, -106);

    public static Vector2 Lighthouse { get; } = new(0, -120);

    // uses no amber, which is the color of all the other lanterns, and no green, which belongs to the shrines
    public static IReadOnlyList<LostVoice> Voices { get; } =
    [
        new("Voice of the market", Landmarks.Perrin, new(0.94f, 0.4f, 0.54f), "rose"),
        new("Voice of the beach", Landmarks.Gorse, new(0.3f, 0.58f, 0.96f), "blue"),
        new("Voice of the rope walk", Landmarks.Ysolt, new(0.88f, 0.92f, 1), "white")
    ];

    public override LandKind Kind => LandKind.Harbour;

    public override Vector2 Start => new(0, 63);

    public override Vector2 Square => new(0, 53);

    public override Vector2 Lake => new(70, -60);

    public override Vector2 Gate => new(0, RidgeY);

    public override Vector2 Arena => Mole;

    public override FighterKind BossKind => FighterKind.Captain;

    public override IReadOnlyList<Landmark> Marks => Landmarks.OfHarbour;

    public override bool IsRainy => true;

    public override IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Saltwick, "Saltwick", new Vector2(0, 54), 22),
        new(Place.FishMarket, "The Fish Market", new Vector2(-44, 15), 17),
        new(Place.WreckBeach, "The Wreck Beach", new Vector2(46, 8), 18),
        new(Place.RopeWalk, "The Rope Walk", new Vector2(-36, -42), 16),
        new(Place.Breakwater, "The Breakwater", new Vector2(0, -104), 20)
    ];

    public override IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 63), new(0, 36), new(-3, 16), new(4, -6), new(0, -28), new(2, -52), new(0, -68), new(0, -106)],
        [new(-2, 20), new(-20, 21), new(-38, 16)],
        [new(3, -2), new(20, 4), new(40, 9)],
        [new(0, -31), new(-16, -38), new(-31, -42)],
        [new(43, 2), new(40, -18), new(24, -34), new(3, -40)]
    ];

    public override IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; } =
    [
        (FighterKind.Boarder, -4, 11), (FighterKind.Harpooner, 6, -3),
        (FighterKind.Boarder, -40, 8), (FighterKind.Hauler, -48, 11), (FighterKind.Harpooner, -52, 15), (FighterKind.Boarder, -38, 23),
        (FighterKind.Boarder, 38, 14), (FighterKind.Hauler, 50, 5), (FighterKind.Harpooner, 54, 9), (FighterKind.Boarder, 44, -2),
        (FighterKind.Harpooner, 40, -20), (FighterKind.Boarder, 26, -32), (FighterKind.Hauler, 3, -40), (FighterKind.Boarder, -3, -37),
        (FighterKind.Boarder, -19, -39), (FighterKind.Hauler, -33, -47), (FighterKind.Harpooner, -43, -39), (FighterKind.Boarder, -39, -50),
        (FighterKind.Harpooner, -30, -34)
    ];

    protected override bool HasWater => false;

    public override bool IsOpen(Vector2 point, bool isGateOpen)
    {
        return base.IsOpen(point, isGateOpen) && GetShore(point) < -0.7f;
    }

    public override float GetHeight(Vector2 point)
    {
        var shore = GetShore(point);
        var quay = 0.35f + (Noise(point / 9) * 0.35f);
        var height = MathHelper.Lerp(quay, -5, Smooth((shore + 0.3f) / 2.6f));
        // rises behind the town, where the coast begins
        return height + (MathF.Max(0, point.Y - 74) * 0.7f) + (Smooth((point.Y - 76) / 14) * Noise(point / 7) * 6);
    }

    public override float GetDanger(Vector2 place)
    {
        return place.Y < -20 || MathF.Abs(place.X) > 30 ? 1.5f : 1.3f;
    }

    public override Look GetLook(Vector2 place, Chapter chapter, int count)
    {
        if (chapter == Chapter.TheSail)
        {
            return Look.HarbourDawn;
        }

        // lets a little more light through the clouds with each voice that is home
        var look = Look.Lerp(Look.Rain, Look.RainThin, count / 3f);
        return place.Y < RidgeY + 4 && chapter < Chapter.TheTide ? Look.Lerp(look, Look.RainSea, 0.85f) : look;
    }

    public override Color GetGroundColor(Vector2 place)
    {
        var noise = Noise(place / 4);
        var color = Vector3.Lerp(new Vector3(0.44f, 0.45f, 0.49f), new Vector3(0.52f, 0.52f, 0.54f), noise);
        var path = 1 - Smooth((GetPathDistance(place) - 1.2f) / 1.4f);
        color = Vector3.Lerp(color, new Vector3(0.5f, 0.45f, 0.4f), path * 0.6f);
        var beach = 1 - Smooth((Vector2.Distance(place, s_halls[2].Center) - 13) / 6);
        color = Vector3.Lerp(color, new Vector3(0.66f, 0.6f, 0.48f) * (0.9f + (0.16f * noise)), beach);
        // paints still puddles, which show the color of the sky
        var puddle = Smooth((Noise((place / 2.7f) + new Vector2(40, 7)) - 0.66f) / 0.07f) * (1 - beach);
        color = Vector3.Lerp(color, new Vector3(0.6f, 0.67f, 0.75f), puddle * 0.55f);
        color = Vector3.Lerp(color, new Vector3(0.36f, 0.4f, 0.32f), Smooth((place.Y - 73) / 5));
        // darkens the walls of the quays
        color = Vector3.Lerp(color, new Vector3(0.25f, 0.28f, 0.31f), Smooth((GetShore(place) + 0.2f) / 1.2f));
        foreach (var (center, light, reach) in _lights)
        {
            var amount = 1 - (Vector2.Distance(place, center) / reach);
            color += amount > 0 ? light * (amount * amount * 0.42f) : Vector3.Zero;
        }

        return new Color(Vector3.Min(color, new Vector3(0.84f)));
    }

    /// <summary>
    /// Gets the distance to the border of the quays: it is negative on the stones, and positive in the sea.
    /// </summary>
    private static float GetHalls(Vector2 point)
    {
        var best = float.MaxValue;
        foreach (var (center, radius) in s_halls)
        {
            best = MathF.Min(best, Vector2.Distance(point, center) - radius);
        }

        return best + (Noise(point / 6) * 1.2f);
    }

    private float GetShore(Vector2 point)
    {
        // keeps the quay of the gate narrow, as the gate is
        var quay = GetPathDistance(point) - (MathF.Abs(point.Y - RidgeY) < 9 ? 3.6f : HalfQuay);
        var hall = GetHalls(point);
        // rounds the corners, because a thin blade of water would hold the hero
        const float round = 4;
        var share = MathHelper.Clamp(0.5f + ((quay - hall) / (2 * round)), 0, 1);
        var shore = MathHelper.Lerp(quay, hall, share) - (round * share * (1 - share));
        return MathF.Min(shore, 69 + (3 * Noise(point / 8)) - point.Y);
    }

    private void AddTown()
    {
        Add("medieval/resource_lumber", Square.X, Square.Y, 0, 4, 1.4f);
        Add("medieval/building_tavern_blue", 17, 46, -90, 8, 5);
        Add("medieval/building_home_A_blue", -17.5f, 44, 80, 6.5f, 3);
        Add("medieval/building_home_B_blue", -15, 67, 130, 6.2f, 3.1f);
        Add("medieval/building_home_A_blue", 16.6f, 64, -110, 6.5f, 3);
        Add("medieval/building_church_blue", 0, 75, 180, 7.5f, 4.2f);
        Add("medieval/building_home_B_blue", -27, 73, 170, 6, 3.1f);
        Add("medieval/building_home_A_blue", 28, 73, 200, 6, 3);
        Add("halloween/bench", -3.6f, 55.8f, 40, 1, 0.8f);
        Add("halloween/bench", 3.8f, 55.6f, -40, 1, 0.8f);
        Add("medieval/wheelbarrow", 7, 67, 30, 5, 0.8f);
        Add("medieval/crate_A_big", 9.6f, 40, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_small", 8.2f, 39, 50, 5.5f, 0.5f);
        Add("medieval/barrel", -8, 38.6f, 0, 5.5f, 0.6f);
        Add("medieval/barrel", -9.2f, 39.6f, 30, 5.5f, 0.6f);
        _lights.Add((Square, new Vector3(0.9f, 0.56f, 0.3f), 11));
        _lights.Add((new Vector2(11.4f, 46), new Vector3(0.8f, 0.55f, 0.3f), 8));
        _lights.Add((new Vector2(-13.8f, 45), new Vector3(0.7f, 0.5f, 0.3f), 6));
    }

    private void AddMarket()
    {
        Add("medieval/building_market_blue", -50, 22, 140, 7, 4);
        Add("medieval/building_market_blue", -53, 6, 60, 6, 3.6f);
        Add("medieval/tent", -37, 6, 20, 6, 1.7f);
        Add("medieval/crate_B_big", -45, 25, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_big", -43.4f, 26, 60, 5.5f, 0.8f);
        Add("medieval/barrel", -35, 25, 0, 5.5f, 0.6f);
        Add("medieval/barrel", -34, 24, 40, 5.5f, 0.6f);
        Add("medieval/sack", -46, 3.6f, 0, 5.5f, 0.5f);
        Add("medieval/wheelbarrow", -57, 14, 80, 5, 0.8f);
    }

    private void AddBeach()
    {
        Add("craft/wreck", 55, 15, 25, 1, 3.6f);
        Add("craft/boat", 37, 19, 60, 1, 1.5f);
        Add("medieval/rock_single_E", 60, 3, 40, 6, 1.4f);
        Add("medieval/rock_single_E", 36, -3, 130, 5, 1.2f);
        Add("medieval/resource_lumber", 48, 20, 40, 5, 1.2f);
        Add("medieval/barrel", 50, -4, 40, 5.5f, 0.6f);
        Add("medieval/crate_A_small", 49, -5.2f, 10, 5.5f, 0.5f);
    }

    private void AddRopeWalk()
    {
        Add("medieval/building_watermill_blue", -46, -33, 120, 6, 3.6f);
        Add("medieval/resource_lumber", -28, -47, 10, 5, 1.2f);
        Add("medieval/resource_lumber", -42, -53, 100, 5, 1.2f);
        Add("medieval/weaponrack", -36, -30, 180, 5.5f, 0.7f);
        Add("medieval/tent", -27, -36, 250, 6, 1.7f);
        Add("medieval/crate_B_big", -48, -40.5f, 30, 5.5f, 0.8f);
    }

    private void AddBreakwater()
    {
        Add("medieval/building_tower_B_blue", Lighthouse.X, Lighthouse.Y, 0, 8, 3.2f);
        Add("craft/ship", 25, -102, 8, 1, 0, WaterLevel);
        foreach (var side in new[] { -1, 1 })
        {
            Add("medieval/barrel", side * 13, -112, side * 40, 5.5f, 0.6f);
            Add("medieval/crate_A_big", side * 12, -96, side * 25, 5.5f, 0.8f);
            Add("halloween/post_lantern", side * 9, -92.5f, side > 0 ? 180 : 0, 1.15f, 0.3f);
        }

        _lights.Add((Lighthouse + new Vector2(0, 4), new Vector3(0.7f, 0.6f, 0.4f), 13));
    }

    private void AddLanterns()
    {
        foreach (var (x, y, turn) in new[]
        {
            (4.2f, 61f, 200f), (-3.6f, 37, 0), (2.4f, 26, 180), (-6.6f, 12, 0), (7.4f, 3, 180), (-3.8f, -16, 0), (4.4f, -29, 180), (-2, -51, 0),
            (-14, 24.4f, 90), (-30, 21, 270), (13, -0.4f, 90), (31, 4, 270), (37, -12, 0), (29, -32, 200), (-10, -32.4f, 90), (4, -69, 180)
        })
        {
            Add("halloween/post_lantern", x, y, turn, 1.15f, 0.3f);
            _lights.Add((new Vector2(x, y), new Vector3(0.75f, 0.52f, 0.3f), 8));
        }

        foreach (var voice in Voices)
        {
            // hangs the lantern of each one who waits, with the color of the voice
            var place = GetLantern(voice);
            Add("halloween/post_lantern", place.X, place.Y, 0, 1.15f, 0.3f);
            _lights.Add((place, voice.Color, 6));
        }
    }

    public static Vector2 GetLantern(LostVoice voice)
    {
        return Landmarks.Get(voice.Owner).Position + new Vector2(1.9f, -1.3f);
    }

    private void AddBoats(Random random)
    {
        var boats = new List<Vector2>();
        for (var i = 0; i < 6000 && boats.Count < 26; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + 20 + (random.NextSingle() * 170));
            // leaves the water of the breakwater to the ship
            if (GetShore(point) is < 3.6f or > 9 || point.Y is < -84 or > 60 || boats.Exists(boat => Vector2.Distance(boat, point) < 13))
            {
                continue;
            }

            boats.Add(point);
            Add("craft/boat", point.X, point.Y, random.Next(360), 0.9f + (0.4f * random.NextSingle()), 0, WaterLevel);
        }
    }

    private void AddCargo(Random random)
    {
        string[] models = ["medieval/barrel", "medieval/crate_A_big", "medieval/crate_A_small", "medieval/sack", "medieval/crate_B_big"];
        for (var i = 0; i < 5000; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            if (GetShore(point) is < -2.2f or > -1 || GetPathDistance(point) < 3 || MathF.Abs(point.Y - RidgeY) < 9 || point.Y is > 66 or < -90
                || Marks.Any(mark => Vector2.Distance(mark.Position, point) < 4)
                || Props.Any(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 5))
            {
                continue;
            }

            Add(models[random.Next(models.Length)], point.X, point.Y, random.Next(360), 5.5f, 0.6f);
        }
    }

    private void AddCoast(Random random)
    {
        for (var x = -96; x <= 96; x += 12)
        {
            Add($"medieval/mountain_{"ABC"[random.Next(3)]}", x, 104 + random.Next(8), random.Next(360), 9 + (random.NextSingle() * 5), 0, 3);
            Add("medieval/tree_single_A", x + random.Next(-4, 5), 82 + random.Next(6), random.Next(360), 7, 0.6f);
        }
    }
}
