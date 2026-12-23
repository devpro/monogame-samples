using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The Old Galleries: a camp of miners, old workings, still water and a shaft, under the mountain.
/// </summary>
public sealed class Galleries : Land
{
    private const float HalfPath = 5.6f;

    private static readonly (Vector2 Center, float Radius)[] s_halls =
    [
        (new(0, 53), 20), (new(-2, 6), 10), (new(-46, 18), 17), (new(26, -16), 13), (new(46, -14), 26), (new(-2, -31), 10), (new(-38, -42), 16), (new(4, -65), 10),
        (new(4, -106), 22)
    ];

    private readonly List<(Vector2 Place, Vector3 Color, float Reach)> _lights = [];

    public Galleries()
    {
        // always grows the same crystals, because the player learns the way
        var random = new Random(31);
        AddCamp();
        AddWorkings();
        AddBells();
        AddCrystals(random);
        AddRocks(random);
        Close();
    }

    public static Vector2 Depth { get; } = new(4, -106);

    public override LandKind Kind => LandKind.Deep;

    public override Vector2 Start => new(0, 63);

    public override Vector2 Square => new(0, 52);

    public override Vector2 Lake => new(46, -14);

    public override Vector2 Gate => new(4, RidgeY);

    public override Vector2 Arena => Depth;

    public override FighterKind BossKind => FighterKind.Listener;

    public override IReadOnlyList<Landmark> Marks => Landmarks.OfGalleries;

    public override bool HasWalls => true;

    public override IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Lowlight, "Lowlight", new Vector2(0, 53), 20),
        new(Place.OldWorkings, "The Old Workings", new Vector2(-46, 18), 17),
        new(Place.StillWater, "The Still Water", new Vector2(40, -15), 27),
        new(Place.WhistlingShaft, "The Whistling Shaft", new Vector2(-38, -42), 17),
        new(Place.Heart, "The Heart of the Mountain", new Vector2(4, -104), 23)
    ];

    public override IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 63), new(0, 34), new(-4, 14), new(3, -8), new(-2, -30), new(2, -52), new(4, -68), new(4, -106)],
        [new(-3, 18), new(-20, 23), new(-38, 19)],
        [new(3, -9), new(12, -13), new(20, -16)],
        [new(-2, -32), new(-18, -40), new(-31, -42)],
        [new(-50, 12), new(-54, -8), new(-46, -28), new(-40, -36)]
    ];

    public override IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; } =
    [
        (FighterKind.Digger, -5, 9), (FighterKind.Shade, 1, 3),
        (FighterKind.Digger, -39, 12), (FighterKind.Digger, -53, 23), (FighterKind.Hummer, -52, 11), (FighterKind.Shade, -44, 26),
        (FighterKind.Digger, 20, -22), (FighterKind.Shade, 32, -8), (FighterKind.Hummer, 25, -26), (FighterKind.Digger, 50, 6),
        (FighterKind.Shade, 66, -22), (FighterKind.Hummer, 66, -8),
        (FighterKind.Shade, -53, -10), (FighterKind.Digger, -49, -22),
        (FighterKind.Hummer, 1, -36), (FighterKind.Digger, -7, -30), (FighterKind.Shade, -20, -41),
        (FighterKind.Digger, -45, -49), (FighterKind.Hummer, -46, -36), (FighterKind.Shade, -31, -50), (FighterKind.Shade, -36, -33)
    ];

    public override bool IsOpen(Vector2 point, bool isGateOpen)
    {
        return base.IsOpen(point, isGateOpen) && GetRock(point) < -0.9f;
    }

    public override float GetHeight(Vector2 point)
    {
        // goes down all the way to the heart
        var height = (5.5f * Smooth((point.Y + 70) / 112)) + (Noise(point / 8) * 0.5f);
        var lake = Vector2.Distance(point, Lake);
        height = MathHelper.Lerp(-3.4f, MathHelper.Lerp(0.2f, height, Smooth((lake - LakeRadius - 1) / 9)), Smooth((lake - LakeRadius + 7) / 8));
        var rock = GetRock(point);
        return height + (Smooth((rock + 0.7f) / 3.4f) * (8.5f + (4 * Noise((point / 6) + new Vector2(17, 5)))));
    }

    public override float GetDanger(Vector2 place)
    {
        return place.Y < -20 || MathF.Abs(place.X) > 30 ? 1.45f : 1.25f;
    }

    public override Look GetLook(Vector2 place, Chapter chapter, int count)
    {
        if (chapter == Chapter.TheChorus)
        {
            return Look.DeepSong;
        }

        var look = place.Y < RidgeY + 4 ? Look.DeepHeart
            : Vector2.Distance(place, s_halls[2].Center) < 20 ? Look.DeepWarm
            : Vector2.Distance(place, Lake) < 32 ? Look.DeepWater
            : Vector2.Distance(place, s_halls[6].Center) < 20 ? Look.DeepViolet : Look.Deep;
        // wakes the light of the crystals a little with each bell
        return Look.Lerp(look, Look.DeepSong, 0.1f * count);
    }

    public override Color GetGroundColor(Vector2 place)
    {
        var noise = Noise(place / 4);
        var floor = Vector3.Lerp(new Vector3(0.3f, 0.3f, 0.38f), new Vector3(0.38f, 0.36f, 0.43f), noise);
        var path = 1 - Smooth((GetPathDistance(place) - 1.1f) / 1.6f);
        var color = Vector3.Lerp(floor, new Vector3(0.46f, 0.42f, 0.42f), path * 0.7f);
        color = Vector3.Lerp(color, new Vector3(0.2f, 0.2f, 0.28f), Smooth((GetRock(place) + 0.8f) / 2));
        // paints the light of the crystals on the ground, where it costs nothing and never moves
        foreach (var (center, light, reach) in _lights)
        {
            var amount = 1 - (Vector2.Distance(place, center) / reach);
            color += amount > 0 ? light * (amount * amount * 0.5f) : Vector3.Zero;
        }

        return new Color(Vector3.Min(color, new Vector3(0.86f)));
    }

    /// <summary>
    /// Gets the distance to the nearest open ground: it is negative inside the halls and the galleries.
    /// </summary>
    private float GetRock(Vector2 point)
    {
        // keeps the gallery of the door narrow, as the door is
        var half = MathF.Abs(point.Y - RidgeY) < 9 ? 3.4f : HalfPath;
        var gallery = GetPathDistance(point) - half;
        var hall = float.MaxValue;
        foreach (var (center, radius) in s_halls)
        {
            hall = MathF.Min(hall, Vector2.Distance(point, center) - radius);
        }

        hall += Noise(point / 5) * 1.4f;
        // rounds the rock where a gallery meets a hall, because a thin blade of stone would hold the hero
        const float round = 4;
        var share = MathHelper.Clamp(0.5f + ((gallery - hall) / (2 * round)), 0, 1);
        return MathHelper.Lerp(gallery, hall, share) - (round * share * (1 - share));
    }

    private void AddCamp()
    {
        Add("medieval/building_mine_blue", 0, 71, 180, 8, 4);
        Add("medieval/tent", -12, 58, 120, 6, 1.7f);
        Add("medieval/tent", 12.5f, 57, 240, 6, 1.7f);
        Add("medieval/tent", -13.5f, 47, 80, 6, 1.7f);
        Add("medieval/wheelbarrow", 8, 64, 30, 5, 0.8f);
        Add("medieval/barrel", 13.4f, 51, 0, 5.5f, 0.6f);
        Add("medieval/barrel", 14.2f, 49.6f, 40, 5.5f, 0.6f);
        Add("medieval/crate_A_big", 11.6f, 45, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_small", 10.2f, 43.8f, 50, 5.5f, 0.5f);
        Add("medieval/sack", -8.4f, 63, 0, 5.5f, 0.5f);
        Add("medieval/resource_stone", -11, 41, 30, 5, 1.1f);
        Add("halloween/bench", -4, 55, 60, 1, 0.8f);
        Add("medieval/resource_lumber", Square.X, Square.Y, 0, 4, 1.4f);
        _lights.Add((Square, new Vector3(0.9f, 0.56f, 0.3f), 11));
        AddLantern(3.6f, 60, 200);
        AddLantern(-5.4f, 49, 20);
        AddLantern(3.4f, 38, 180);
    }

    private void AddWorkings()
    {
        AddLantern(-4.6f, 28, 0);
        AddLantern(-17, 26.4f, 270);
        AddLantern(-33, 24, 200);
        AddLantern(1.6f, -19, 180);
        AddLantern(5.4f, -48, 180);
        Add("medieval/resource_stone", -56, 27, 0, 5, 1.1f);
        Add("medieval/resource_stone", -58, 17, 80, 5, 1.1f);
        Add("medieval/resource_lumber", -38, 30, 10, 5, 1.2f);
        Add("medieval/wheelbarrow", -36, 9, 70, 5, 0.8f);
        Add("medieval/crate_B_big", -55, 9.5f, 30, 5.5f, 0.8f);
        Add("medieval/weaponrack", -47, 31.4f, 180, 5.5f, 0.7f);
        Add("medieval/tent", 26, -5.6f, 180, 6, 1.7f);
    }

    /// <summary>
    /// Places the bells, and around each of them the crystals that play its notes.
    /// </summary>
    private void AddBells()
    {
        foreach (var mark in Marks)
        {
            if (mark.Kind == LandmarkKind.Bell)
            {
                Add("crystal/pale", mark.Position.X, mark.Position.Y, 20, mark.Name == Landmarks.Heart ? 2.4f : 1.5f, 0.8f);
                _lights.Add((mark.Position, new Vector3(0.6f, 0.62f, 0.7f), 7));
            }
            else if (mark.Kind == LandmarkKind.Crystal)
            {
                // makes the low notes large and the high ones small, as real bells are
                Add($"crystal/{Tunes.Names[mark.Note]}", mark.Position.X, mark.Position.Y, 40 * mark.Note, 1.5f - (0.22f * mark.Note), 0.6f);
                _lights.Add((mark.Position, Tunes.Colors[mark.Note], 5));
            }
        }
    }

    private void AddCrystals(Random random)
    {
        var places = new List<Vector2>();
        string[] names = ["teal", "sky", "lilac"];
        Vector3[] colors = [new(0.2f, 0.55f, 0.52f), new(0.26f, 0.44f, 0.72f), new(0.46f, 0.34f, 0.7f)];
        for (var i = 0; i < 16000; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            // grows them in the wall or well away from it, because a narrow gap between the two would hold the hero
            if (GetRock(point) is < -7 or > 0.4f or (> -3.6f and < -0.7f) || GetPathDistance(point) < 3.6f
                || MathF.Abs(point.Y - RidgeY) < 8 || Vector2.Distance(point, Lake) < LakeRadius + 1
                || places.Exists(place => Vector2.Distance(place, point) < 5.5f) || !IsApart(point))
            {
                continue;
            }

            places.Add(point);
            var kind = Math.Clamp((int)(Noise((point / 26) + new Vector2(3, 8)) * 3.6f) - (random.Next(5) == 0 ? 1 : 0), 0, 2);
            if (Marks.Any(mark => mark.Kind == LandmarkKind.Bell && Vector2.Distance(mark.Position, point) < 22))
            {
                // keeps the colors of the notes for the notes
                kind = 0;
            }

            var size = 0.7f + (random.NextSingle() * 0.9f);
            Add($"crystal/{names[kind]}", point.X, point.Y, random.Next(360), size, 0.5f * size);
            _lights.Add((point, colors[kind], 4 + (3 * size)));
        }
    }

    private void AddRocks(Random random)
    {
        for (var i = 0; i < 500; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            if (GetRock(point) is > -1.6f and < 0.4f && GetPathDistance(point) > 4 && MathF.Abs(point.Y - RidgeY) > 8 && IsApart(point)
                && Vector2.Distance(point, Lake) > LakeRadius + 2)
            {
                Add("medieval/rock_single_E", point.X, point.Y, random.Next(360), 4 + (random.NextSingle() * 4), 1);
            }
        }
    }

    private bool IsApart(Vector2 point)
    {
        return !Marks.Any(mark => Vector2.Distance(mark.Position, point) < 4) && !Props.Any(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 1.8f);
    }

    private void AddLantern(float x, float y, float turn)
    {
        Add("halloween/post_lantern", x, y, turn, 1.15f, 0.3f);
        _lights.Add((new Vector2(x, y), new Vector3(0.75f, 0.5f, 0.28f), 8));
    }
}
