using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// The images that cover a shape: its color, its relief, and its shine.
/// </summary>
public enum Stone
{
    Wall,
    Roof,
    Paving,
    Bark,
    Night,
    Glow,
    Crypt,
    Slab,
    Spore,
    Day
}

/// <summary>
/// A light that is not a fire.
/// </summary>
public readonly record struct Lamp(Vector3 Place, Vector3 Color, float Reach);

/// <summary>
/// Builds the keep on its crag, the bridge, the ruins beside the path, and what stops the knight there.
/// </summary>
public sealed class Castle
{
    public const float GateZ = -48;
    public const float DoorScale = 2.7f;

    private const float Base = Land.KeepHeight;
    private const float WallHeight = 22;

    private static readonly Color s_wall = new(0.52f, 0.56f, 0.64f, 1f);
    private static readonly Color s_trim = new(0.36f, 0.39f, 0.45f, 0.8f);
    private static readonly Color s_roof = new(0.30f, 0.34f, 0.42f, 0.4f);
    private static readonly Color s_fort = new(0.66f, 0.72f, 0.80f, 0.9f);

    private readonly GltfModel _fort;
    private readonly GltfModel _statue;
    private readonly GltfModel _pit;
    private readonly GltfModel _knight;
    private readonly GltfModel _brazier;

    public Castle(string assets)
    {
        _fort = Load("modular_fort_01");
        _statue = Load("gothic_statue");
        _pit = Load("stone_fire_pit");
        Door = Load("large_castle_door");
        Crate = Load("wooden_crate_01");
        _knight = GltfModel.Load(Path.Combine(assets, "Knight", "knight.glb"));
        _brazier = GltfModel.Load(Path.Combine(assets, "Castle/brazier/brazier.glb"));
        BuildBridge();
        BuildGate();
        BuildWalls();
        BuildCourt();
        BuildKeep();
        BuildRuins();
        RaiseBanners();
        Ruins.Build(this, assets);
        Crypt.Build(this, assets);
        Cave.Build(this, assets);
        ThroneHall.Build(this, assets);
        foreach (var person in People.All)
        {
            // keeps the trees and the rocks away from him too
            Obstacles.AddRound(person.Place.X, person.Place.Y, 0.42f);
        }

        Rests = [.. Shrines.Select(shrine => (shrine.Name, GetRest(Fires[shrine.Fire])))];
        foreach (var (_, fire) in Shrines)
        {
            // plants an old sword into the coals, which tells these fires from the others
            AddSword(Fires[fire] - new Vector3(0, 0.25f, 0), 0.4f, 0.05f, 1, new Color(0.5f, 0.42f, 0.36f, 0.1f));
        }

        GltfModel Load(string name)
        {
            return GltfModel.Load(Path.Combine(assets, "Castle", name, $"{name}.gltf"));
        }
    }

    public Dictionary<Stone, MeshBuilder> Shapes { get; } = Enum.GetValues<Stone>().ToDictionary(stone => stone, _ => new MeshBuilder());

    /// <summary>
    /// Gets the models, joined by the images that they share.
    /// </summary>
    public Dictionary<ModelPart, MeshBuilder> Models { get; } = new(new SameImage());

    public Obstacles Obstacles { get; } = new();

    public GltfModel Door { get; }

    /// <summary>
    /// Gets the crate of the treasures, whose lid is drawn apart because it opens.
    /// </summary>
    public GltfModel Crate { get; }

    /// <summary>
    /// Gets where each crate stands, with its size.
    /// </summary>
    public List<Matrix> Crates { get; } = [];

    /// <summary>
    /// Gets the places of the fires, over their coals.
    /// </summary>
    public List<Vector3> Fires { get; } = [];

    /// <summary>
    /// Gets the other lights: lanterns, daylight that falls through a hole, and plants that glow.
    /// </summary>
    public List<Lamp> Lamps { get; } = [];

    /// <summary>
    /// Gets where daylight falls into the depths: the foot of each ray, and its half width and height.
    /// </summary>
    public List<(Vector3 Foot, float Width, float Height)> Rays { get; } = [];

    /// <summary>
    /// Gets the fires where the knight can rest, with the name of their place.
    /// </summary>
    public List<(string Name, int Fire)> Shrines { get; } = [];

    /// <summary>
    /// Gets the places beside these fires, where the knight comes back.
    /// </summary>
    public IReadOnlyList<(string Name, Vector2 Place)> Rests { get; }

    /// <summary>
    /// Gets the swords that stand in the ground.
    /// </summary>
    public MeshBuilder Swords { get; } = new();

    /// <summary>
    /// Gets the cloth of the banners, whose alpha tells how far the wind moves it.
    /// </summary>
    public MeshBuilder Cloth { get; } = new();

    private MeshBuilder Wall => Shapes[Stone.Wall];

    public void AddModel(GltfModel model, Matrix place, Color tint, Func<ModelPart, bool>? isChosen = null)
    {
        foreach (var part in model.Parts.Where(part => isChosen?.Invoke(part) ?? true))
        {
            if (!Models.TryGetValue(part, out var builder))
            {
                builder = Models[part] = new MeshBuilder();
            }

            (builder.Place, builder.Tint) = (place, tint);
            builder.AddModel(model, part);
        }
    }

    /// <summary>
    /// Tells if a part of a crate moves with its lid.
    /// </summary>
    public static bool IsLid(ModelPart part)
    {
        return part.Name.Contains("_lid", StringComparison.Ordinal) || part.Name.Contains("_latch", StringComparison.Ordinal);
    }

    /// <summary>
    /// Lets the gate stop the knight, or frees the way.
    /// </summary>
    public void SetGate(bool isOpen)
    {
        Obstacles.RemoveWall(-2.6f, GateZ - 2.9f, 2.6f, GateZ - 2.2f);
        if (!isOpen)
        {
            Obstacles.AddWall(-2.6f, GateZ - 2.9f, 2.6f, GateZ - 2.2f);
        }
    }

    /// <summary>
    /// Plants a sword into the ground, with the blade down.
    /// </summary>
    public void AddSword(Vector3 place, float turn, float lean, float scale, Color tint)
    {
        var part = _knight.Parts.Single(part => part.Material == "Sword");
        var tip = part.Vertices.MinBy(vertex => vertex.Position.Y).Position;
        Swords.Tint = tint;
        Swords.Place = Matrix.CreateTranslation(-tip) * Matrix.CreateScale(scale) * Matrix.CreateRotationZ(lean) * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(place);
        Swords.AddModel(_knight, part);
    }

    /// <summary>
    /// Hangs a torn cloth, which begins at a place and falls from there.
    /// </summary>
    public void AddCloth(Vector3 top, float turn, float width, float length, float sway)
    {
        const int steps = 10;
        Cloth.Place = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(top);
        for (var i = 0; i < steps; i++)
        {
            var (low, high) = ((i + 1f) / steps, i / (float)steps);
            var (corners, normal) = (new List<StoneVertex>(), Vector3.TransformNormal(Vector3.UnitZ, Cloth.Place));
            foreach (var (x, y) in new[] { (-0.5f, low), (0.5f, low), (0.5f, high), (-0.5f, high) })
            {
                corners.Add(new StoneVertex(
                    Vector3.Transform(new Vector3(x * width, -y * length, 0), Cloth.Place), normal, new Vector2(x + 0.5f, y), new Color(1f, 1f, 1f, y * y * sway)));
            }

            Cloth.AddTriangles(corners, [0, 1, 2, 0, 2, 3]);
        }
    }

    private static Vector2 GetRest(Vector3 fire)
    {
        if (Depths.Contains(fire.X))
        {
            return new Vector2(fire.X + 2.1f, fire.Z + 0.4f);
        }

        // stands on the side of the path, or of the middle of the court
        var middle = fire.Z > 0 ? Land.GetPath(fire.Z) : 0;
        return new Vector2(fire.X + (MathF.Sign(middle - fire.X) * 2.1f), fire.Z + 0.6f);
    }

    private void RaiseBanners()
    {
        // hangs over the walls beside the gate, high enough for the knight to look up
        AddCloth(new Vector3(-4, Base + 24, GateZ + 2.75f), 0, 2.1f, 11.5f, 0.35f);
        AddCloth(new Vector3(4, Base + 24, GateZ + 2.75f), 0, 2.1f, 11.5f, 0.35f);
        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
            {
                AddCloth(new Vector3(side * (22.5f + (i * 9)), Base + 20, GateZ + 2.95f), 0, 1.7f, 8, 0.3f);
            }

            foreach (var z in new[] { 5.5f, 24, 41, 63, 84, 100, 124, 148 })
            {
                var x = Land.GetPath(z) + (side * 5.2f);
                // leaves some of the poles out, as the years did
                if ((int)(z + side) % 3 != 0)
                {
                    AddPole(x, z, side);
                }
            }

            AddPole(side * 11, GateZ - 7, side);
            AddPole(side * 11, GateZ - 40, side);
        }

        void AddPole(float x, float z, int side)
        {
            var foot = new Vector3(x, Land.GetFloor(x, z) - 0.3f, z);
            var bark = Shapes[Stone.Bark];
            (bark.Place, bark.Tint) = (Matrix.CreateRotationZ(side * -0.04f) * Matrix.CreateTranslation(foot), new Color(0.35f, 0.32f, 0.3f, 0.2f));
            bark.AddTube(Vector3.Zero, 0.09f, 0.06f, 6.2f, 8);
            bark.AddBox(-0.75f, 5.6f, 0.02f, 0.75f, 5.68f, 0.10f);
            AddCloth(foot + new Vector3(side * 0.22f, 5.6f, 0.14f), 0, 1.25f, 3.9f, 0.9f);
            Obstacles.AddRound(x, z, 0.14f);
        }
    }

    private void At(float x, float y, float z, float turn = 0)
    {
        foreach (var builder in Shapes.Values)
        {
            builder.Place = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(x, y, z);
        }

        (Wall.Tint, Shapes[Stone.Roof].Tint, Shapes[Stone.Roof].Scale) = (s_wall, s_roof, 0.4f);
        (Shapes[Stone.Paving].Tint, Shapes[Stone.Paving].Scale) = (new Color(0.75f, 0.78f, 0.8f, 0.8f), 0.33f);
    }

    /// <summary>
    /// Puts the teeth of a rampart along X.
    /// </summary>
    private void AddTeeth(float from, float to, float y, float back, float front)
    {
        var count = Math.Max(1, (int)((to - from) / 2.6f));
        var step = (to - from) / count;
        for (var i = 0; i < count; i++)
        {
            Wall.AddBox(from + (i * step) + 0.4f, y, back, from + ((i + 1) * step) - 0.7f, y + 1.7f, front);
        }
    }

    /// <summary>
    /// Raises a round tower with a wide head on small arches, teeth, and a pointed roof.
    /// </summary>
    private void AddTower(float x, float z, float radius, float height, float roof, float depth = 14)
    {
        At(x, Base, z);
        Wall.AddTube(new Vector3(0, -depth, 0), radius * 1.22f, radius * 1.02f, depth + 3);
        Wall.AddTube(new Vector3(0, 3, 0), radius, radius * 0.96f, height - 3);
        Wall.Tint = s_trim;
        for (var y = 9f; y < height - 6; y += 11)
        {
            Wall.AddTube(new Vector3(0, y, 0), radius * 1.05f, radius * 1.05f, 0.5f);
            Wall.AddTube(new Vector3(0, y + 0.5f, 0), radius * 1.05f, radius * 0.98f, 0.35f);
        }

        Wall.AddTube(new Vector3(0, height - 2.6f, 0), radius * 0.96f, radius * 1.22f, 2.6f);
        Wall.Tint = s_wall;
        Wall.AddTube(new Vector3(0, height, 0), radius * 1.22f, radius * 1.22f, 2.4f);
        Wall.AddDisk(new Vector3(0, height + 1.6f, 0), radius * 1.2f);
        var teeth = Math.Max(8, (int)(radius * 2.6f));
        for (var i = 0; i < teeth; i++)
        {
            At(x, Base + height + 2.4f, z, i * MathHelper.TwoPi / teeth);
            Wall.AddBox(-radius * 0.26f, 0, (radius * 1.22f) - 0.7f, radius * 0.26f, 1.5f, radius * 1.22f);
        }

        // cuts narrow windows on the sides that are seen from the path and from the court
        for (var i = 0; i < 8; i++)
        {
            At(x, Base, z, (i * MathHelper.PiOver4) + 0.3f);
            for (var y = 6.5f + (i % 2 * 5); y < height - 6; y += 11)
            {
                AddWindow(0, y, radius * 0.995f, 0.32f, 2.2f, (i + (int)y) % 5 == 0);
            }
        }

        if (roof > 0)
        {
            At(x, Base, z);
            Wall.AddTube(new Vector3(0, height + 1.6f, 0), radius * 0.86f, radius * 0.84f, 3.4f);
            Shapes[Stone.Roof].AddTube(new Vector3(0, height + 4.6f, 0), radius * 1.12f, radius * 0.5f, roof * 0.42f);
            Shapes[Stone.Roof].AddTube(new Vector3(0, height + 4.6f + (roof * 0.42f), 0), radius * 0.5f, 0.04f, roof * 0.58f);
        }
    }

    /// <summary>
    /// Puts a pointed window on a wall that faces the front, with a frame that stands out.
    /// </summary>
    private void AddWindow(float x, float y, float z, float halfWidth, float height, bool isLit)
    {
        var glass = Shapes[isLit ? Stone.Glow : Stone.Night];
        var point = y + height + (halfWidth * 1.8f);
        var middle = y + height + (halfWidth * 1.05f);
        glass.AddSide(new(x - halfWidth, y, z + 0.05f), new(x + halfWidth, y, z + 0.05f), new(x + halfWidth, y + height, z + 0.05f), new(x - halfWidth, y + height, z + 0.05f));
        glass.AddSide(
            new(x - halfWidth, y + height, z + 0.05f), new(x + halfWidth, y + height, z + 0.05f), new(x + (halfWidth * 0.55f), middle, z + 0.05f),
            new(x - (halfWidth * 0.55f), middle, z + 0.05f));
        glass.AddSide(new(x - (halfWidth * 0.55f), middle, z + 0.05f), new(x + (halfWidth * 0.55f), middle, z + 0.05f), new(x, point, z + 0.05f), new(x, point, z + 0.05f));
        var edge = MathF.Max(0.16f, halfWidth * 0.24f);
        var tint = Wall.Tint;
        Wall.Tint = s_trim;
        if (halfWidth > 0.7f)
        {
            // divides a wide window with thin stone bars
            for (var bar = -1; bar <= 1; bar++)
            {
                var place = x + (bar * halfWidth * 0.5f);
                Wall.AddBox(place - 0.07f, y, z, place + 0.07f, bar == 0 ? point - 0.2f : middle - 0.1f, z + 0.18f);
            }

            for (var level = y + 1.6f; level < y + height; level += 1.6f)
            {
                Wall.AddBox(x - halfWidth, level - 0.05f, z, x + halfWidth, level + 0.05f, z + 0.14f);
            }
        }

        Vector2[] line =
        [
            new(-halfWidth, y), new(-halfWidth, y + height), new(-halfWidth * 0.55f, middle), new(0, point), new(halfWidth * 0.55f, middle), new(halfWidth, y + height),
            new(halfWidth, y)
        ];
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var (a, b) = (line[i], line[i + 1]);
            var way = Vector2.Normalize(b - a);
            var outside = new Vector2(-way.Y, way.X) * edge;
            var (front, back) = (z + 0.3f, z - 0.1f);
            Wall.AddSide(At3(a, front), At3(b, front), At3(b + outside, front), At3(a + outside, front));
            Wall.AddSide(At3(a, back), At3(b, back), At3(b, front), At3(a, front));
            Wall.AddSide(At3(a + outside, front), At3(b + outside, front), At3(b + outside, back), At3(a + outside, back));
        }

        Wall.AddBox(x - halfWidth - edge, y - 0.3f, z - 0.1f, x + halfWidth + edge, y, z + 0.45f);
        Wall.Tint = tint;

        Vector3 At3(Vector2 point2, float depth)
        {
            return new Vector3(x + point2.X, point2.Y, depth);
        }
    }

    private void BuildBridge()
    {
        const float half = Land.BridgeHalfWidth + 0.9f;
        // spans the gorge with three high arches, seen from its side
        for (var i = 0; i < 3; i++)
        {
            At(0, Base - 46, -4.5f - (i * 13.4f), MathHelper.PiOver2);
            Wall.AddArch(6.7f, 45.6f, 4.9f, 34, 7.4f, -half, half);
        }

        At(0, Base, 0);
        Wall.AddBox(-half, -3, Land.BridgeEnd - 1, half, -0.4f, Land.BridgeStart + 1);
        Shapes[Stone.Paving].AddBox(-half, -0.4f, Land.BridgeEnd - 1, half, 0.02f, Land.BridgeStart + 1);
        for (var side = -1; side <= 1; side += 2)
        {
            var (low, high) = (MathF.Min(side * half, side * (half - 0.7f)), MathF.Max(side * half, side * (half - 0.7f)));
            // leaves a hole in the parapet, where a piece fell into the gorge
            foreach (var (from, to) in side < 0 ? new[] { (-45f, -21f), (-16.5f, 2f) } : [(-45f, -9f), (-6f, 2f)])
            {
                Wall.AddBox(low, 0, from, high, 1.05f, to);
                Obstacles.AddWall(low, from, high, to);
            }

            for (var z = 2f; z > -44; z -= 11.4f)
            {
                Wall.AddBox(low - 0.2f, -2, z - 0.7f, high + 0.2f, 1.9f, z + 0.7f);
                Wall.AddTube(new Vector3((low + high) / 2, 1.9f, z), 0.62f, 0.05f, 0.9f, 4);
                Obstacles.AddWall(low - 0.2f, z - 0.7f, high + 0.2f, z + 0.7f);
            }
        }
    }

    private void BuildGate()
    {
        AddTower(-10.2f, GateZ, 5.8f, 40, 22);
        AddTower(10.2f, GateZ, 5.8f, 40, 22);
        Obstacles.AddRound(-10.2f, GateZ, 6.6f);
        Obstacles.AddRound(10.2f, GateZ, 6.6f);
        At(0, Base, GateZ);
        Wall.AddArch(5.5f, 30, 2.45f, 5.1f, 2.3f, -2.5f, 2.5f, -0.4f);
        Wall.AddBox(-5.5f, -14, -2.5f, 5.5f, -0.4f, 2.5f);
        // frames the gate with a second and a third arch, each one smaller and deeper
        Wall.Tint = s_trim;
        Wall.AddArch(3.9f, 11.4f, 3.3f, 5.4f, 3.7f, 2.4f, 3.5f, -0.4f);
        Wall.AddArch(3.4f, 9.9f, 2.85f, 5.2f, 3, 2.4f, 3, -0.4f);
        Wall.Tint = s_wall;
        AddWindow(0, 13.5f, 2.5f, 1.35f, 6.5f, true);
        AddTeeth(-5, 5, 30, 1.7f, 2.6f);
        Obstacles.AddWall(-5.5f, GateZ - 2.5f, -2.45f, GateZ + 3.4f);
        Obstacles.AddWall(2.45f, GateZ - 2.5f, 5.5f, GateZ + 3.4f);
    }

    private void BuildWalls()
    {
        foreach (var side in new[] { -1, 1 })
        {
            At(side * 36, Base, GateZ);
            Wall.AddBox(-21, -14, -2.2f, 21, WallHeight, 2.2f);
            Wall.Tint = s_trim;
            Wall.AddBox(-21, WallHeight - 1.6f, 2.2f, 21, WallHeight, 2.8f);
            for (var x = -18f; x <= 18; x += 9)
            {
                // leans heavy pillars on the wall, as on a cathedral
                Wall.AddBox(x - 0.9f, -14, 2.2f, x + 0.9f, 11, 5);
                Wall.AddBox(x - 0.7f, 11, 2.2f, x + 0.7f, 18, 3.8f);
            }

            Wall.Tint = s_wall;
            AddTeeth(-21, 21, WallHeight, 1.6f, 2.8f);
            for (var x = -13.5f; x <= 13.5f; x += 9)
            {
                AddWindow(x, 8.5f, 2.2f, 0.75f, 6, x is > 0 and < 9);
            }

            Obstacles.AddWall((side * 36) - 21, GateZ - 2.2f, (side * 36) + 21, GateZ + 4.6f);
            AddTower(side * 60, GateZ - 2, 6.6f, 33, side < 0 ? 20 : 0);
            AddTower(side * 60, GateZ - 58, 5.6f, 44, 22);
            AddTower(side * 60, GateZ - 112, 6.6f, 38, 20);
            Obstacles.AddRound(side * 60, GateZ - 2, 7.6f);

            // turns the same wall to the side of the crag
            At(side * 60, Base, GateZ - 57, side * MathHelper.PiOver2);
            Wall.AddBox(-55, -14, -2.2f, 55, WallHeight, 2.2f);
            AddTeeth(-55, 55, WallHeight, 1.3f, 2.4f);
            Obstacles.AddWall((side * 60) - 2.2f, GateZ - 112, (side * 60) + 2.2f, GateZ);
        }
    }

    private void BuildCourt()
    {
        At(0, Base, 0);
        for (var x = -57; x < 57; x += 19)
        {
            Shapes[Stone.Paving].AddSide(new(x, 0.02f, GateZ), new(x + 19, 0.02f, GateZ), new(x + 19, 0.02f, GateZ - 62), new(x, 0.02f, GateZ - 62));
        }

        // lines the court with the old walks of the fort
        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
            {
                var turn = side < 0 ? 0 : MathHelper.Pi;
                var place = new Vector3(side * 27, Base - 0.1f, GateZ - 9 - (side < 0 ? 14.6f : 0) - (i * 14.6f));
                AddFort(i == 1 && side > 0 ? "wall_stairs_straight_01" : "wall_walkway_straight_01", place, turn, 1);
            }

            Obstacles.AddWall(side * 26.6f, GateZ - 54, side * 31, GateZ - 8);
        }

        const float statueZ = GateZ - 33;
        At(0, Base, statueZ);
        Wall.Tint = s_trim;
        Wall.AddTube(Vector3.Zero, 6.2f, 6.2f, 0.4f, 8);
        Wall.AddDisk(new Vector3(0, 0.4f, 0), 6.2f, 8);
        Wall.AddTube(new Vector3(0, 0.4f, 0), 5, 4.7f, 2.4f, 8);
        Wall.AddDisk(new Vector3(0, 2.8f, 0), 4.7f, 8);
        Obstacles.AddRound(0, statueZ, 6);
        AddModel(_statue, Matrix.CreateScale(5.4f) * Matrix.CreateTranslation(0, Base + 2.8f, statueZ + 2), new Color(0.40f, 0.42f, 0.46f, 0.6f));

        AddFire(7.5f, GateZ - 15);
        AddFire(-9, GateZ - 47);
        AddFire(9, GateZ - 47);
    }

    /// <summary>
    /// Makes a fire where the knight can rest.
    /// </summary>
    public void AddShrine(string name, float x, float z)
    {
        Shrines.Add((name, Fires.Count));
        AddFire(x, z);
    }

    /// <summary>
    /// Puts a fire on an iron stand, which lights a room.
    /// </summary>
    public void AddBrazier(float x, float z)
    {
        const float height = 1.15f;
        var places = _brazier.Parts.SelectMany(part => part.Vertices.Select(vertex => Vector3.Transform(vertex.Position, _brazier.RestMatrices[part.Node]))).ToList();
        var (low, high) = (places.Min(place => place.Y), places.Max(place => place.Y));
        var middle = new Vector3(places.Average(place => place.X), low, places.Average(place => place.Z));
        var y = Land.GetFloor(x, z);
        AddModel(_brazier, Matrix.CreateTranslation(-middle) * Matrix.CreateScale(height / (high - low)) * Matrix.CreateTranslation(x, y, z), new Color(0.9f, 0.85f, 0.8f, 0f));
        Fires.Add(new Vector3(x, y + (height * 0.72f), z));
        Obstacles.AddRound(x, z, 0.42f);
    }

    private void AddFire(float x, float z)
    {
        var y = Land.GetFloor(x, z);
        AddModel(_pit, Matrix.CreateScale(1.25f) * Matrix.CreateTranslation(x, y + 0.2f, z), new Color(0.8f, 0.8f, 0.85f, 0));
        Fires.Add(new Vector3(x, y + 0.3f, z));
        Obstacles.AddRound(x, z, 0.95f);
    }

    /// <summary>
    /// Raises the great hall behind the court, and the towers that are seen from the start of the path.
    /// </summary>
    private void BuildKeep()
    {
        const float front = GateZ - 62;
        At(0, Base, front);
        Wall.AddBox(-26, 0, -44, 26, 30, 0);
        Wall.Tint = s_trim;
        for (var x = -22f; x <= 22; x += 8.8f)
        {
            Wall.AddBox(x - 1.1f, 0, 0, x + 1.1f, 21, 3.4f);
            Wall.AddBox(x - 0.8f, 21, 0, x + 0.8f, 27, 1.8f);
            Wall.AddTube(new Vector3(x, 21, 2.4f), 1.2f, 0.04f, 5, 4);
        }

        Wall.AddBox(-26.4f, 28.4f, -44.4f, 26.4f, 30, 0.6f);
        // sets the door of the hall deep into its arch, where only its foot catches the light
        Wall.AddArch(3.3f, 11, 2.5f, 5.2f, 3.4f, 0, 3.6f);
        Shapes[Stone.Night].AddSide(new(-2.6f, 0, 0.1f), new(2.6f, 0, 0.1f), new(2.6f, 9, 0.1f), new(-2.6f, 9, 0.1f));
        AddModel(Door, Matrix.CreateScale(2.05f) * Matrix.CreateTranslation(0, Base + 0.02f, front + 0.35f), new Color(0.62f, 0.58f, 0.55f, 0f));
        Wall.Tint = s_wall;
        AddTeeth(-26, 26, 30, -0.4f, 0.6f);
        foreach (var x in new[] { -17.6f, -8.8f, 8.8f, 17.6f })
        {
            AddWindow(x, 8, 0, 1.5f, 8, true);
        }

        AddWindow(0, 14.5f, 0, 2, 7, true);
        Shapes[Stone.Roof].AddSide(new(-24, 30, -2), new(24, 30, -2), new(24, 46, -22), new(-24, 46, -22));
        Shapes[Stone.Roof].AddSide(new(24, 30, -42), new(-24, 30, -42), new(-24, 46, -22), new(24, 46, -22));
        Wall.AddSide(new(24, 30, -2), new(24, 30, -42), new(24, 46, -22), new(24, 46, -22));
        Wall.AddSide(new(-24, 30, -42), new(-24, 30, -2), new(-24, 46, -22), new(-24, 46, -22));
        Obstacles.AddWall(-26, front - 44, 26, front + 3.4f);

        // builds the great tower in three steps, each one narrower
        At(0, Base, front - 38);
        Wall.AddBox(-10, 0, -10, 10, 78, 10);
        foreach (var x in new[] { -10f, 10f })
        {
            foreach (var z in new[] { -10f, 10f })
            {
                Wall.Tint = s_trim;
                Wall.AddBox(x - 1.8f, 0, z - 1.8f, x + 1.8f, 71, z + 1.8f);
                Wall.AddBox(x - 1.2f, 71, z - 1.2f, x + 1.2f, 84, z + 1.2f);
                Shapes[Stone.Roof].AddTube(new Vector3(x, 84, z), 2, 0.04f, 13, 8);
                Wall.Tint = s_wall;
            }
        }

        Wall.AddBox(-7.4f, 78, -7.4f, 7.4f, 97, 7.4f);
        AddTeeth(-9, 9, 78, 9.2f, 10.2f);
        Shapes[Stone.Roof].AddTube(new Vector3(0, 97, 0), 9.6f, 4, 13, 8);
        Shapes[Stone.Roof].AddTube(new Vector3(0, 110, 0), 4, 0.05f, 32, 8);
        foreach (var x in new[] { -4.4f, 4.4f })
        {
            AddWindow(x, 52, 10, 1.1f, 6, x < 0);
            AddWindow(x, 65, 10, 1.1f, 6, false);
            AddWindow(x * 0.7f, 83, 7.4f, 0.9f, 7, x > 0);
        }

        AddTower(-31, front - 6, 5, 58, 26);
        AddTower(31, front - 6, 5, 49, 24);
        AddTower(-27, front - 46, 6, 82, 32);
        AddTower(28, front - 48, 5.4f, 68, 28);
        AddTower(15, front - 60, 4.4f, 96, 28);
        AddTower(-46, front - 30, 4.8f, 50, 22);
        // joins two towers with a high walk
        At(-29, Base, front - 26);
        Wall.AddArch(3, 41, 1.8f, 26, 8, -16, 16, 0);
    }

    /// <summary>
    /// Leaves the remains of an older wall across the path.
    /// </summary>
    private void BuildRuins()
    {
        const float z = 104;
        var x = Land.GetPath(z);
        var y = Land.GetHeight(x, z) - 0.25f;
        // turns the piece, which goes along Z in its file, and puts its opening on the path
        AddFort("wall_thin_gate_01", new Vector3(x - 3.7f, y, z + 1.2f), MathHelper.PiOver2, 1);
        Obstacles.AddWall(x - 3.7f, z - 1.3f, x - 1.45f, z + 1.2f);
        Obstacles.AddWall(x + 1.45f, z - 1.3f, x + 3.7f, z + 1.2f);
        AddFort("wall_thin_straight_03", new Vector3(x - 11.1f, y - 1.3f, z + 1.2f), MathHelper.PiOver2, 1);
        AddFort("wall_thin_straight_04", new Vector3(x + 3.7f, y - 2.2f, z + 1.2f), MathHelper.PiOver2, 1);
        AddFort("wall_thick_end_01", new Vector3(x + 13.5f, y - 3.2f, z + 2.2f), MathHelper.PiOver2 + 0.16f, 1);
        Obstacles.AddWall(x - 11.1f, z - 1.3f, x - 3.7f, z + 1.2f);
        Obstacles.AddWall(x + 3.7f, z - 1.3f, x + 11.1f, z + 1.2f);
        Obstacles.AddWall(x + 13.5f, z - 2.2f, x + 18.4f, z + 2.2f);

        AddRound(-34, 58, 1.1f);
        AddRound(46, 22, 0.8f);
        AddShrine("The Golden March", Land.GetPath(195) + 4.2f, 195);
        AddShrine("The Broken Arch", Land.GetPath(113) - 4.6f, 113);
        AddShrine("Gorge of Mist", -5.6f, 9);
        AddShrine("Court of the Veiled Queen", -12, GateZ - 10);

        void AddRound(float towerX, float towerZ, float scale)
        {
            AddFort("tower_round", new Vector3(towerX, Land.GetHeight(towerX, towerZ) - 2.4f, towerZ), 0.7f, scale);
            Obstacles.AddRound(towerX, towerZ, 7.9f * scale);
        }
    }

    private void AddFort(string name, Vector3 place, float turn, float scale)
    {
        // takes the piece out of its row in the file, and makes it a little larger, so that no light comes through between two of them
        var node = _fort.FindNode($"modular_fort_01_{name}");
        var home = _fort.RestMatrices[node].Translation;
        var world = Matrix.CreateTranslation(-home) * Matrix.CreateScale(scale * 1.012f) * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(place);
        AddModel(_fort, world, s_fort, part => part.Node == node);
    }

    /// <summary>
    /// Takes two parts for one when they show the same picture.
    /// </summary>
    private sealed class SameImage : IEqualityComparer<ModelPart>
    {
        public bool Equals(ModelPart? x, ModelPart? y)
        {
            return x?.Material == y?.Material;
        }

        public int GetHashCode(ModelPart part)
        {
            return part.Material.GetHashCode(StringComparison.Ordinal);
        }
    }
}
