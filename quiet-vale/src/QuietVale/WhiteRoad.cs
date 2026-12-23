using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The White Road: an inn, a frozen lake, a lost camp and bowed pines, on the way up to the high lamp.
/// </summary>
public sealed class WhiteRoad : Land
{
    public const float PillarHeight = 4.4f;
    public const float PillarScale = 0.42f;

    public WhiteRoad()
    {
        // always places the same snow and the same trees, because the player learns the way
        var random = new Random(23);
        AddInn();
        AddLake();
        AddCamp();
        AddHollow();
        AddSummit();
        AddRoadLamps();
        AddTrees(random);
        AddMountains(random);
        Close();
    }

    public static Vector2 Fire { get; } = new(0, 52);

    public static Vector2 Hollow { get; } = new(-31, -45);

    public static Vector2 Summit { get; } = new(-8, -106);

    public override LandKind Kind => LandKind.Road;

    public override Vector2 Start => new(0, 62);

    public override Vector2 Square => Fire;

    public override Vector2 Lake => new(56, 6);

    public override Vector2 Gate => new(-8, RidgeY);

    public override Vector2 Arena => Summit;

    public override FighterKind BossKind => FighterKind.Lampwarden;

    public override IReadOnlyList<Landmark> Marks => Landmarks.OfWhiteRoad;

    public override bool IsSnowy => true;

    public override IReadOnlyList<Area> Areas { get; } =
    [
        new(Place.Lanternrest, "Lanternrest", new Vector2(0, 54), 23),
        new(Place.GlassLake, "The Glass Lake", new Vector2(56, 6), 23),
        new(Place.LostCamp, "The Lost Camp", new Vector2(-54, -6), 17),
        new(Place.BowedPines, "The Bowed Pines", new Vector2(-12, -44), 29),
        new(Place.HighLamp, "The High Lamp", new Vector2(-8, -103), 23)
    ];

    public override IReadOnlyList<Vector2[]> Paths { get; } =
    [
        [new(0, 63), new(0, 46), new(-4, 32), new(2, 15), new(8, -4), new(4, -22), new(8, -42), new(2, -57), new(-8, -69), new(-8, -106)],
        [new(1, 17), new(16, 13), new(28, 8), new(38, 6)],
        [new(7, -1), new(-10, 2), new(-26, -2), new(-42, -5), new(-52, -7)],
        [new(6, -33), new(-10, -40), new(-29, -44)]
    ];

    public override IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; } =
    [
        (FighterKind.Drifter, -5, 21), (FighterKind.Drifter, 6, 4), (FighterKind.Drifter, 11, -1),
        (FighterKind.Drifter, 53, 10), (FighterKind.Drifter, 60, 3), (FighterKind.Whisperer, 58, -5), (FighterKind.Rogue, 50, 0),
        (FighterKind.Bearer, 70, 20), (FighterKind.Drifter, 74, 14),
        (FighterKind.Drifter, -44, -3), (FighterKind.Rogue, -49, -12), (FighterKind.Bearer, -53, -4), (FighterKind.Whisperer, -59, -9),
        (FighterKind.Drifter, -56, 1),
        (FighterKind.Rogue, 1, -27), (FighterKind.Drifter, -9, -39), (FighterKind.Drifter, -17, -43), (FighterKind.Bearer, -27, -42),
        (FighterKind.Whisperer, -33, -49), (FighterKind.Rogue, -36, -41), (FighterKind.Drifter, 28, -44), (FighterKind.Bearer, 32, -48),
        (FighterKind.Whisperer, 6, -55), (FighterKind.Drifter, 1, -52)
    ];

    protected override bool HasWater => false;

    public override bool IsIce(Vector2 place)
    {
        return Vector2.Distance(place, Lake) < LakeRadius - 1.5f;
    }

    public override float GetHeight(Vector2 point)
    {
        var flat = 1f;
        foreach (var (center, radius) in new[] { (new Vector2(0, 54), 19f), (Summit, 19f), (Hollow, 7f) })
        {
            flat *= Smooth((Vector2.Distance(point, center) - radius) / 12);
        }

        var height = ((Noise((point / 24) + new Vector2(9, 31)) * 3.6f) - 1.2f) * flat;
        height += Noise((point / 9) + new Vector2(71, 3)) * 0.6f * flat;
        // climbs all the way, because the road goes over a mountain
        height += 9 * Smooth((36 - point.Y) / 104);
        height = MathHelper.Lerp(0.2f, height, Smooth((Vector2.Distance(point, Lake) - LakeRadius + 1) / 9));
        var ridge = MathF.Exp(-MathF.Pow((point.Y - RidgeY) / 5, 2)) * Smooth((MathF.Abs(point.X - Gate.X) - 2.5f) / 7);
        height += ridge * (9 + (3 * Noise(point / 6)));
        var border = GetBorder(point);
        return height + (MathF.Max(0, border - 0.8f) * 62) + (border > 0.85f ? Noise(point / 7) * (border - 0.85f) * 40 : 0);
    }

    public override float GetDanger(Vector2 place)
    {
        return place.Y < -12 || MathF.Abs(place.X) > 40 ? 1.35f : 1.15f;
    }

    public override Look GetLook(Vector2 place, Chapter chapter, int count)
    {
        if (chapter == Chapter.TheThaw)
        {
            return Look.SnowDawn;
        }

        // clears the air with each lamp, so that the player sees what the light changes
        var look = Look.Lerp(Look.SnowStorm, Look.SnowCalm, MathHelper.Clamp(count / 4f, 0, 1));
        return place.Y < RidgeY + 4 ? Look.Lerp(look, Look.Summit, 0.8f) : look;
    }

    public override Color GetGroundColor(Vector2 place)
    {
        var noise = Noise(place / 5);
        var color = Vector3.Lerp(new Vector3(0.69f, 0.74f, 0.83f), new Vector3(0.78f, 0.81f, 0.87f), noise);
        var fire = 1 - Smooth((Vector2.Distance(place, Fire) - 4) / 4);
        var path = MathF.Max(fire, 1 - Smooth((GetPathDistance(place) - 1) / 1.5f));
        color = Vector3.Lerp(color, new Vector3(0.55f, 0.54f, 0.57f) * (0.92f + (0.14f * noise)), path * 0.8f);
        // draws long pale veins in the ice
        var vein = MathF.Abs(Noise(place / new Vector2(9, 4)) - 0.5f) < 0.05f ? 0.09f : 0;
        var ice = Vector3.Lerp(new Vector3(0.38f, 0.52f, 0.62f), new Vector3(0.47f, 0.6f, 0.69f), noise) + new Vector3(vein);
        color = Vector3.Lerp(color, ice, 1 - Smooth((Vector2.Distance(place, Lake) - LakeRadius + 2.5f) / 2.5f));
        // shows the bare rock on the walls, where the snow does not hold
        var slope = MathF.Abs(GetHeight(place + new Vector2(0.8f, 0)) - GetHeight(place - new Vector2(0.8f, 0)))
            + MathF.Abs(GetHeight(place + new Vector2(0, 0.8f)) - GetHeight(place - new Vector2(0, 0.8f)));
        return new Color(Vector3.Lerp(color, new Vector3(0.42f, 0.44f, 0.52f), Smooth((slope - 1.7f) / 1.4f)));
    }

    private void AddInn()
    {
        Add("medieval/resource_lumber", Fire.X, Fire.Y, 0, 4, 1.4f);
        Add("medieval/building_tavern_blue", 15, 50, -90, 8, 5);
        Add("medieval/building_home_A_blue", -15, 45, 80, 6.5f, 3);
        Add("medieval/building_home_B_blue", -14, 61, 110, 6.2f, 3.1f);
        Add("medieval/building_blacksmith_blue", 13, 65, -130, 6, 3.6f);
        Add("medieval/building_tower_base_blue", 0, 76, 180, 5, 2.9f);
        foreach (var (x, y) in new[] { (9.5f, 43.5f), (10.8f, 42.2f), (-9.5f, 41.5f) })
        {
            Add("medieval/barrel", x, y, x * 40, 5.5f, 0.6f);
        }

        Add("medieval/crate_A_big", -10, 65, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_small", -8.6f, 66, 50, 5.5f, 0.5f);
        Add("medieval/sack", -8.6f, 42.6f, 0, 5.5f, 0.5f);
        Add("medieval/wheelbarrow", 7, 67, 30, 5, 0.8f);
        Add("halloween/bench", -3.6f, 55.6f, 40, 1, 0.8f);
        Add("halloween/bench", 3.8f, 55.4f, -40, 1, 0.8f);
    }

    private void AddLake()
    {
        Add("medieval/tent", 33, 14, 200, 6, 1.7f);
        Add("medieval/barrel", 30, 14.5f, 0, 5.5f, 0.6f);
        Add("medieval/resource_lumber", 36, 17, 60, 4, 1);
        for (var i = 0; i < 9; i++)
        {
            var angle = (i * MathHelper.TwoPi / 9) + 0.3f;
            var place = Lake + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (LakeRadius + 1.5f + (i % 3)));
            if (GetPathDistance(place) > 4)
            {
                Add("medieval/rock_single_E", place.X, place.Y, i * 70, 4 + (i % 3), 0.9f);
            }
        }
    }

    private void AddCamp()
    {
        Add("medieval/tent", -60, -2, 110, 6, 1.7f);
        Add("medieval/tent", -60, -15, 60, 6, 1.7f);
        Add("medieval/wheelbarrow", -47, 1, 70, 6, 0.9f);
        Add("medieval/crate_B_big", -51, -14.5f, 20, 5.5f, 0.8f);
        Add("medieval/crate_A_big", -49.4f, -15.4f, 50, 5.5f, 0.8f);
        Add("medieval/barrel", -47.6f, -14, 0, 5.5f, 0.6f);
        Add("medieval/resource_lumber", -64, -8, 90, 5, 1.2f);
        Add("medieval/weaponrack", -56, 4, 160, 5.5f, 0.7f);
    }

    private void AddHollow()
    {
        for (var i = 0; i < 7; i++)
        {
            // leaves the side of the path open
            var angle = MathHelper.ToRadians(75 + (i * 40));
            Add("medieval/rock_single_E", Hollow.X + (MathF.Cos(angle) * 9), Hollow.Y + (MathF.Sin(angle) * 9), i * 80, 6 + (i % 2), 1.3f);
        }
    }

    private void AddSummit()
    {
        foreach (var side in new[] { -1, 1 })
        {
            Add("halloween/pillar", Summit.X + (side * 5), Summit.Y - 16, 0, 1.2f, 0.8f);
            Add("halloween/pillar", Summit.X + (side * 15), Summit.Y - 8, 0, 1.2f, 0.8f);
            Add("halloween/pillar", Summit.X + (side * 15), Summit.Y + 9, 0, 1.2f, 0.8f);
            Add("halloween/tree_dead_large", Summit.X + (side * 19), Summit.Y + 2, side * 70, 1.5f, 0.6f);
            Add("halloween/tree_dead_medium", Summit.X + (side * 11), Summit.Y + 17, side * 40, 1.4f, 0.5f);
        }

        Add("medieval/building_tower_base_blue", Summit.X, Summit.Y - 21, 0, 6, 3.4f);
    }

    /// <summary>
    /// Places the pillars of the great lamps, and the small lamps of the road, which burn again after them.
    /// </summary>
    private void AddRoadLamps()
    {
        foreach (var mark in Marks.Where(mark => mark.IsLamp))
        {
            Add("halloween/pillar", mark.Position.X, mark.Position.Y, 0, PillarScale * mark.LampSize, 0.5f * mark.LampSize * PillarScale);
        }

        foreach (var (x, y, turn) in new[]
        {
            (3.4f, 41f, 180f), (-7.6f, 31, 0), (5.4f, 24, 180), (11.6f, 5, 180), (0.4f, -13, 0), (9, -30, 180), (11.6f, -44, 180), (-1.6f, -57, 0),
            (14, 16.4f, 90), (26, 4.6f, 270), (-9, 5.4f, 90), (-25, -5.6f, 270), (-40, -1.6f, 90), (-9, -36.4f, 90), (-19, -45.6f, 270), (-5.4f, -69, 180)
        })
        {
            Add("halloween/post_lantern", x, y, turn, 1.15f, 0.3f);
        }
    }

    private void AddTrees(Random random)
    {
        var trees = new List<Vector2>();
        for (var i = 0; i < 9000; i++)
        {
            var point = new Vector2(((random.NextSingle() * 2) - 1) * HalfWidth, North + (random.NextSingle() * (South - North)));
            var area = FindArea(point);
            var isWood = area?.Place == Place.BowedPines || (point.Y is < -14 and > -70 && MathF.Abs(point.X) < 60);
            var spacing = isWood ? 6 : point.Y < RidgeY ? 10 : 9.5f;
            if ((area is not null && area.Place != Place.BowedPines) || GetPathDistance(point) < 3.4f || Vector2.Distance(point, Hollow) < 13 || !IsOpen(point, true)
                || Vector2.Distance(point, Lake) < LakeRadius + 4 || MathF.Abs(point.Y - RidgeY) < 9
                || Marks.Any(mark => Vector2.Distance(mark.Position, point) < 6)
                || trees.Exists(tree => Vector2.DistanceSquared(tree, point) < spacing * spacing)
                || Props.Any(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, point) < prop.Solid + 3))
            {
                continue;
            }

            trees.Add(point);
            var size = 0.8f + (random.NextSingle() * 0.4f);
            var turn = random.Next(360);
            switch (random.Next(isWood ? 9 : 6))
            {
                case 0:
                    Add("medieval/rock_single_E", point.X, point.Y, turn, 7 * size, 1.4f);
                    break;
                case 1:
                    Add("halloween/tree_dead_medium", point.X, point.Y, turn, 1.3f * size, 0.5f);
                    break;
                default:
                    Add($"halloween/tree_pine_yellow_{(random.Next(3) == 0 ? "medium" : "large")}", point.X, point.Y, turn, 1.1f * size, 0.6f);
                    break;
            }
        }
    }
}
