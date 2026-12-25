using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Grows the trees and spreads the rocks and the grass. The same seed gives the same land.
/// </summary>
public sealed class Scenery
{
    private const float GrassStep = 12;

    private readonly Castle _castle;
    private readonly Random _random;

    // grows a tree without showing it, because its place is taken by a ruin
    private bool _isCut;

    public Scenery(Castle castle, string assets, Random random)
    {
        (_castle, _random) = (castle, random);
        SpreadRocks(assets);
        PlantTrees();
        PlantSwords();
        SowGrass();
    }

    public MeshBuilder Leaves { get; } = new();

    /// <summary>
    /// Gets the tufts of each square of the land. The first ones of a list are the last ones to disappear far away.
    /// </summary>
    public List<(BoundingBox Bounds, GrassSpot[] Spots)> Grass { get; } = [];

    /// <summary>
    /// Builds the ground, with small steps where the eye goes and the same steps everywhere, so that no hole opens between two blocks.
    /// </summary>
    public static IReadOnlyList<(List<StoneVertex> Vertices, List<int> Indices)> CreateGround()
    {
        const int rows = 9;
        const int columns = 6;
        return [.. Enumerable.Range(0, rows * columns).AsParallel().AsOrdered().Select(i => CreateGround(-180 + (i % columns * 60), -270 + (i / columns * 60)))];
    }

    private static (List<StoneVertex> Vertices, List<int> Indices) CreateGround(float left, float top)
    {
        const float step = 1.5f;
        const int cells = 40;
        var vertices = new List<StoneVertex>();
        var indices = new List<int>();
        for (var j = 0; j <= cells; j++)
        {
            for (var i = 0; i <= cells; i++)
            {
                var (x, z) = (left + (i * step), top + (j * step));
                var path = Land.GetPathShare(x, z);
                vertices.Add(new StoneVertex(new Vector3(x, Land.GetHeight(x, z) - (path * 0.05f), z), Land.GetNormal(x, z), Vector2.Zero, new Color(path, 0f, 0f, 1f)));
            }
        }

        for (var j = 0; j < cells; j++)
        {
            for (var i = 0; i < cells; i++)
            {
                var first = (j * (cells + 1)) + i;
                indices.AddRange([first, first + 1, first + cells + 2, first, first + cells + 2, first + cells + 1]);
            }
        }

        return (vertices, indices);
    }

    private float Next(float low, float high)
    {
        return MathHelper.Lerp(low, high, _random.NextSingle());
    }

    /// <summary>
    /// Tells if a place was free before the ruins, so that the numbers drawn by lot stay the same with them.
    /// </summary>
    private bool IsFree(float x, float z, float margin)
    {
        return MathF.Abs(x - Land.GetPath(z)) > margin && !_castle.Obstacles.ContainsWild(new Vector2(x, z), margin);
    }

    private bool HasRuin(float x, float z, float margin)
    {
        return Land.IsOnSite(x, z) || _castle.Obstacles.ContainsRuin(new Vector2(x, z), margin);
    }

    private void SpreadRocks(string assets)
    {
        var set = GltfModel.Load(Path.Combine(assets, "Castle/rock_moss_set_01/rock_moss_set_01.gltf"));
        var face = GltfModel.Load(Path.Combine(assets, "Castle/rock_face_01/rock_face_01.gltf"));
        for (var i = 0; i < 90; i++)
        {
            var (x, z) = (Next(-95, 85), Next(8, 222));
            var size = MathF.Pow(_random.NextSingle(), 3) * 2.6f + 0.6f;
            if (!IsFree(x, z, 3 + size))
            {
                continue;
            }

            var part = set.Parts[_random.Next(set.Parts.Count)];
            var home = set.RestMatrices[part.Node].Translation;
            var place = Matrix.CreateTranslation(-home) * Matrix.CreateScale(size, size * Next(0.9f, 1.4f), size) * Matrix.CreateRotationY(Next(0, 6.28f))
                * Matrix.CreateTranslation(x, Land.GetHeight(x, z) + (size * 0.12f), z);
            if (HasRuin(x, z, size))
            {
                if (size > 0.8f)
                {
                    _castle.Obstacles.AddGhost(x, z, size * 0.95f);
                }

                continue;
            }

            _castle.AddModel(set, place, new Color(0.8f, 0.84f, 0.88f, 0.5f), other => other == part);
            if (size > 0.8f)
            {
                _castle.Obstacles.AddRound(x, z, size * 0.95f);
            }
        }

        // breaks the edges of the gorge and of the crag, which are too smooth as a plain ground
        for (var i = 0; i < 34; i++)
        {
            var isKeepSide = i % 2 == 0;
            var x = -92 + (i * 5.6f) + Next(-1.5f, 1.5f);
            if (MathF.Abs(x) < 8.5f)
            {
                continue;
            }

            var z = isKeepSide ? Next(-37, -33) : Next(-3, 0);
            var size = Next(2.2f, 3.8f);
            var height = size * Next(1.2f, 2);
            // is as high as the edge, because the model is three and a half meters high
            var place = Matrix.CreateScale(size, height, size) * Matrix.CreateRotationY((isKeepSide ? 0 : MathHelper.Pi) + Next(-0.4f, 0.4f))
                * Matrix.CreateTranslation(x, Land.KeepHeight + Next(-1.4f, 0.2f) - (height * 3.5f), z);
            _castle.AddModel(face, place, new Color(0.62f, 0.67f, 0.74f, 0.6f));
        }
    }

    private void PlantTrees()
    {
        var bark = _castle.Shapes[Stone.Bark];
        bark.Place = Matrix.Identity;
        bark.Tint = new Color(0.55f, 0.52f, 0.5f, 0.4f);
        for (var i = 0; i < 120; i++)
        {
            var (x, z) = (Next(-82, 74), Next(14, 216));
            if (!IsFree(x, z, 6.5f) || Land.GetWildNormal(x, z).Y < 0.86f)
            {
                continue;
            }

            // grows golden leaves far from the keep, and leaves the trees close to it bare
            var isBare = _random.NextSingle() < Land.Ease(120, 30, z) * 0.9f || _random.NextSingle() < 0.14f;
            if (_random.NextSingle() < 0.55f)
            {
                continue;
            }

            _isCut = HasRuin(x, z, 4);
            Grow(new Vector3(x, Land.GetHeight(x, z) - 0.3f, z), Next(0.8f, 1.35f), isBare);
            if (_isCut)
            {
                _castle.Obstacles.AddGhost(x, z, 0.5f);
            }
            else
            {
                _castle.Obstacles.AddRound(x, z, 0.5f);
            }
        }
    }

    /// <summary>
    /// Leaves the swords of a lost battle in the fields before the gorge.
    /// </summary>
    private void PlantSwords()
    {
        for (var i = 0; i < 150; i++)
        {
            // gathers them around a few places, where the lines met
            var center = new Vector2(Land.GetPath(28 + (i % 5 * 15)) + (i % 2 == 0 ? 11 : -11), 28 + (i % 5 * 15));
            var (x, z) = (center.X + (Next(-1, 1) * Next(2, 11)), center.Y + (Next(-1, 1) * Next(2, 9)));
            if (!IsFree(x, z, 3.2f))
            {
                continue;
            }

            var dark = Next(0.22f, 0.42f);
            var (depth, turn, lean, size) = (Next(0.2f, 0.5f), Next(0, 6.28f), Next(-0.35f, 0.35f), Next(0.8f, 1.05f));
            if (!_castle.Obstacles.ContainsRuin(new Vector2(x, z), 0.4f))
            {
                _castle.AddSword(new Vector3(x, Land.GetHeight(x, z) - depth, z), turn, lean, size, new Color(dark, dark * 0.86f, dark * 0.74f, 0.5f));
            }
        }
    }

    private void Grow(Vector3 foot, float size, bool isBare)
    {
        // leans every tree to the same side, because the wind always comes from the west
        var wind = new Vector3(0.34f, 0, 0.16f);
        var tint = Color.Lerp(new Color(0.80f, 0.50f, 0.16f), new Color(0.72f, 0.62f, 0.24f), _random.NextSingle());
        Branch(foot, Vector3.Normalize(new Vector3(Next(-0.15f, 0.2f), 1, Next(-0.15f, 0.15f))), 0.34f * size, 2.5f * size, 0);

        void Branch(Vector3 start, Vector3 way, float width, float length, int depth)
        {
            const int pieces = 4;
            var place = start;
            for (var i = 0; i < pieces; i++)
            {
                way = Vector3.Normalize(way + (wind * 0.13f * (depth + 1)) + (new Vector3(Next(-1, 1), Next(-0.5f, 0.9f), Next(-1, 1)) * 0.17f));
                var next = place + (way * (length / pieces));
                var (from, to) = (width * (1 - (i * 0.1f)), width * (1 - ((i + 1) * 0.1f)));
                AddLimb(place, next, i == 0 && depth == 0 ? from * 1.6f : from, to, depth == 0 ? 10 : depth < 3 ? 6 : 4);
                place = next;
                if (depth >= 3 && !isBare)
                {
                    AddLeaves(place, size, tint);
                }
            }

            if (depth >= 4)
            {
                return;
            }

            var children = depth == 0 ? 4 : 3;
            for (var i = 0; i < children; i++)
            {
                var side = Vector3.Normalize(Vector3.Cross(way, new Vector3(Next(-1, 1), Next(-1, 1), Next(-1, 1)) + new Vector3(0.01f)));
                var child = Vector3.Normalize((way * Next(0.55f, 1)) + (side * Next(0.55f, 1.05f)) + (wind * 0.5f));
                Branch(place - (way * width * 0.4f), child, width * 0.62f, length * Next(0.62f, 0.8f), depth + 1);
            }
        }
    }

    private void AddLimb(Vector3 from, Vector3 to, float start, float end, int sides)
    {
        if (_isCut)
        {
            return;
        }

        var bark = _castle.Shapes[Stone.Bark];
        var way = Vector3.Normalize(to - from);
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) < 0.9f ? Vector3.Up : Vector3.Right));
        var other = Vector3.Cross(way, side);
        var (low, high) = (from.Y * 0.4f, (from.Y + Vector3.Distance(from, to)) * 0.4f);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            var (left, right) = (i / (float)sides, (i + 1) / (float)sides);
            bark.AddSide(from + (a * start), from + (b * start), to + (b * end), to + (a * end), a, b, b, a, new(left, low), new(right, low), new(right, high), new(left, high));
        }

        Vector3 Around(int i)
        {
            var angle = i * MathHelper.TwoPi / sides;
            return (side * MathF.Cos(angle)) + (other * MathF.Sin(angle));
        }
    }

    private void AddLeaves(Vector3 center, float size, Color tint)
    {
        var half = Next(0.42f, 0.72f) * size;
        center += new Vector3(Next(-0.35f, 0.35f), Next(-0.15f, 0.35f), Next(-0.35f, 0.35f)) * size;
        var across = Vector3.Normalize(new Vector3(Next(-1, 1), Next(-0.4f, 0.4f), Next(-1, 1)) + new Vector3(0.01f)) * half;
        var up = Vector3.Normalize(Vector3.Cross(across, new Vector3(Next(-1, 1), Next(-0.3f, 0.3f), Next(-1, 1)) + new Vector3(0, 0, 0.01f))) * half;
        // rounds the light over the whole crown, or each leaf would shine on its own
        var normal = Vector3.Normalize(new Vector3(Next(-0.5f, 0.5f), 1, Next(-0.5f, 0.5f)));
        Leaves.Tint = Color.Lerp(tint, new Color(0.8f, 0.45f, 0.16f), _random.NextSingle() * 0.4f);
        if (_isCut)
        {
            return;
        }

        Leaves.AddSide(
            center - across - up, center + across - up, center + across + up, center - across + up,
            normal, normal, normal, normal, Vector2.UnitY, Vector2.One, Vector2.UnitX, Vector2.Zero);
    }

    private void SowGrass()
    {
        var squares = new List<(float X, float Z, int Seed)>();
        for (var z = -45f; z < 232; z += GrassStep)
        {
            for (var x = -100f; x < 100; x += GrassStep)
            {
                squares.Add((x, z, _random.Next()));
            }
        }

        // shares the work between the cores, with a seed for each square, so that the order does not change the land
        var fields = squares.AsParallel().AsOrdered().Select(square => SowSquare(square.X, square.Z, new Random(square.Seed))).ToList();
        foreach (var ((x, z, _), spots) in squares.Zip(fields).Where(pair => pair.Second.Length > 0))
        {
            var (low, high) = (spots.Min(spot => spot.Place.Y), spots.Max(spot => spot.Place.Y) + 1.5f);
            Grass.Add((new BoundingBox(new Vector3(x, low, z), new Vector3(x + GrassStep, high, z + GrassStep)), spots));
        }
    }

    private GrassSpot[] SowSquare(float left, float top, Random random)
    {
        const float density = 19;
        const int count = (int)(GrassStep * GrassStep * density);
        var spots = new List<GrassSpot>();
        for (var i = 0; i < count; i++)
        {
            var (x, z) = (left + (random.NextSingle() * GrassStep), top + (random.NextSingle() * GrassStep));
            if (Land.GetPathShare(x, z) > random.NextSingle() * 0.8f || Land.GetNormal(x, z).Y < 0.80f
                || (z < 4 && MathF.Abs(x) < 6) || _castle.Obstacles.Contains(new Vector2(x, z), 0.05f))
            {
                continue;
            }

            // lets the grass grow in fields of different heights
            var field = Noise.Get((x * 0.09f) + 11, z * 0.09f);
            var height = (0.30f + (field * field * 0.95f)) * (0.65f + (random.NextSingle() * 0.6f));
            var angle = random.NextSingle() * MathHelper.TwoPi;
            spots.Add(new GrassSpot(
                new Vector4(x, Land.GetHeight(x, z) - 0.04f, z, height), new Vector4(MathF.Cos(angle), MathF.Sin(angle), i / (float)count, random.NextSingle())));
        }

        return [.. spots];
    }
}

/// <summary>
/// Where one tuft of grass grows. The place holds its height too, and the look holds its turn, its rank and its color.
/// </summary>
public readonly record struct GrassSpot(Vector4 Place, Vector4 Look) : IVertexType
{
    private static readonly VertexDeclaration s_declaration = new(
        new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2));

    VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
}
