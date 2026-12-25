using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Joins simple shapes into blocks, one for each part of the land, so that what is behind the camera is not drawn.
/// </summary>
public sealed class MeshBuilder
{
    private const float BlockSize = 48;

    private readonly Dictionary<(int, int), (List<StoneVertex> Vertices, List<int> Indices)> _blocks = [];

    /// <summary>
    /// Gets or sets where the next shapes go.
    /// </summary>
    public Matrix Place { get; set; } = Matrix.Identity;

    /// <summary>
    /// Gets or sets the color of the next shapes, and their moss in the alpha.
    /// </summary>
    public Color Tint { get; set; } = Color.White;

    /// <summary>
    /// Gets or sets how many times the image is repeated over one meter.
    /// </summary>
    public float Scale { get; set; } = 0.28f;

    /// <summary>
    /// Sends the shapes to the graphics card, and forgets them, because they take much memory.
    /// </summary>
    public List<Mesh> Build(GraphicsDevice device)
    {
        List<Mesh> meshes = [.. _blocks.Values.Select(block => Mesh.Create(device, block.Vertices, block.Indices))];
        _blocks.Clear();
        return meshes;
    }

    /// <summary>
    /// Adds a flat side with four corners, in the order of its edge. Its image follows the size of the side.
    /// </summary>
    public void AddSide(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var normal = Vector3.Normalize(Vector3.Cross(b - a, d - a));
        AddSide(a, b, c, d, normal, normal, normal, normal, GetUv(a, normal), GetUv(b, normal), GetUv(c, normal), GetUv(d, normal));
    }

    public void AddBox(float x1, float y1, float z1, float x2, float y2, float z2)
    {
        AddSide(new(x1, y1, z2), new(x2, y1, z2), new(x2, y2, z2), new(x1, y2, z2));
        AddSide(new(x2, y1, z1), new(x1, y1, z1), new(x1, y2, z1), new(x2, y2, z1));
        AddSide(new(x2, y1, z2), new(x2, y1, z1), new(x2, y2, z1), new(x2, y2, z2));
        AddSide(new(x1, y1, z1), new(x1, y1, z2), new(x1, y2, z2), new(x1, y2, z1));
        AddSide(new(x1, y2, z2), new(x2, y2, z2), new(x2, y2, z1), new(x1, y2, z1));
        AddSide(new(x1, y1, z1), new(x2, y1, z1), new(x2, y1, z2), new(x1, y1, z2));
    }

    /// <summary>
    /// Adds a round wall, which becomes a cone when one of its ends has no radius.
    /// </summary>
    public void AddTube(Vector3 foot, float bottom, float top, float height, int sides = 28)
    {
        var turns = MathF.Max(1, MathF.Round(MathHelper.TwoPi * MathF.Max(bottom, top) * Scale));
        var slope = (bottom - top) / height;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Corner(i), Corner(i + 1));
            var (normalA, normalB) = (Vector3.Normalize(a with { Y = slope }), Vector3.Normalize(b with { Y = slope }));
            var (left, right) = (i * turns / sides, (i + 1) * turns / sides);
            var (low, high) = (-foot.Y * Scale, -(foot.Y + height) * Scale);
            AddSide(
                foot + (a * bottom), foot + (b * bottom), foot + (b * top) + new Vector3(0, height, 0), foot + (a * top) + new Vector3(0, height, 0),
                normalA, normalB, normalB, normalA, new(left, low), new(right, low), new(right, high), new(left, high));
        }

        Vector3 Corner(int i)
        {
            var angle = i * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle));
        }
    }

    public void AddDisk(Vector3 center, float radius, int sides = 28)
    {
        for (var i = 0; i < sides; i += 2)
        {
            AddSide(center, Corner(i), Corner(i + 1), Corner(i + 2));
        }

        Vector3 Corner(int i)
        {
            var angle = i * MathHelper.TwoPi / sides;
            return center + new Vector3(MathF.Sin(angle) * radius, 0, MathF.Cos(angle) * radius);
        }
    }

    /// <summary>
    /// Adds a wall with a pointed opening in its middle. The wall goes along X, around zero.
    /// </summary>
    /// <param name="rise">The height of the point over the straight part of the opening.</param>
    public void AddArch(float halfWidth, float top, float opening, float straight, float rise, float back, float front, float bottom = 0)
    {
        const int steps = 9;
        AddBox(-halfWidth, bottom, back, -opening, top, front);
        AddBox(opening, bottom, back, halfWidth, top, front);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < steps; i++)
            {
                var (x1, y1) = Curve(i);
                var (x2, y2) = Curve(i + 1);
                if (side < 0)
                {
                    (x1, y1, x2, y2) = (-x2, y2, -x1, y1);
                }

                AddSide(new(x1, y1, front), new(x2, y2, front), new(x2, top, front), new(x1, top, front));
                AddSide(new(x2, y2, back), new(x1, y1, back), new(x1, top, back), new(x2, top, back));
                AddSide(new(x1, y1, back), new(x2, y2, back), new(x2, y2, front), new(x1, y1, front));
            }
        }

        AddSide(new(-opening, top, front), new(opening, top, front), new(opening, top, back), new(-opening, top, back));

        // follows a part of a circle whose center is on the other side, as the masons did
        (float X, float Y) Curve(int step)
        {
            var x = opening * step / steps;
            var radius = ((opening * opening) + (rise * rise)) / (2 * opening);
            var center = opening - radius;
            return (x, bottom + straight + MathF.Sqrt(MathF.Max(0, (radius * radius) - ((x - center) * (x - center)))));
        }
    }

    /// <summary>
    /// Adds a part of a model, in the place of its node.
    /// </summary>
    public void AddModel(GltfModel model, ModelPart part)
    {
        var world = model.RestMatrices[part.Node] * Place;
        var (vertices, indices) = GetBlock(world.Translation);
        var first = vertices.Count;
        vertices.AddRange(part.Vertices.Select(vertex => new StoneVertex(
            Vector3.Transform(vertex.Position, world), Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, world)), vertex.TextureCoordinate, Tint)));
        indices.AddRange(part.Indices.Select(index => first + index));
    }

    public void AddTriangles(IReadOnlyList<StoneVertex> corners, IReadOnlyList<int> triangles)
    {
        var (vertices, indices) = GetBlock(corners[0].Position);
        var first = vertices.Count;
        vertices.AddRange(corners);
        indices.AddRange(triangles.Select(index => first + index));
    }

    public void AddSide(
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normalA, Vector3 normalB, Vector3 normalC, Vector3 normalD, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
    {
        var (vertices, indices) = GetBlock(Vector3.Transform(a, Place));
        var first = vertices.Count;
        Add(a, normalA, uvA);
        Add(b, normalB, uvB);
        Add(c, normalC, uvC);
        Add(d, normalD, uvD);
        indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);

        void Add(Vector3 position, Vector3 normal, Vector2 uv)
        {
            vertices.Add(new StoneVertex(Vector3.Transform(position, Place), Vector3.Normalize(Vector3.TransformNormal(normal, Place)), uv, Tint));
        }
    }

    /// <summary>
    /// Lays the image on a side from the direction that it faces.
    /// </summary>
    private Vector2 GetUv(Vector3 place, Vector3 normal)
    {
        var (x, y, z) = (MathF.Abs(normal.X), MathF.Abs(normal.Y), MathF.Abs(normal.Z));
        var uv = y > x && y > z ? new Vector2(place.X, place.Z) : x > z ? new Vector2(place.Z, -place.Y) : new Vector2(place.X, -place.Y);
        return uv * Scale;
    }

    private (List<StoneVertex> Vertices, List<int> Indices) GetBlock(Vector3 place)
    {
        var key = ((int)MathF.Floor(place.X / BlockSize), (int)MathF.Floor(place.Z / BlockSize));
        if (!_blocks.TryGetValue(key, out var block))
        {
            block = _blocks[key] = ([], []);
        }

        return block;
    }
}
