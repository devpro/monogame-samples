using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// A corner of the city. The style tells the shader what the surface is, see City.fx.
/// </summary>
public readonly record struct CityVertex(Vector3 Position, Vector3 Normal, Vector2 TextureCoordinate, Color Color, Vector4 Style) : IVertexType
{
    private static readonly VertexDeclaration s_declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(36, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1));

    VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
}

/// <summary>
/// Triangles on the graphics card, with the box that holds them.
/// </summary>
public sealed record Mesh(VertexBuffer Vertices, IndexBuffer Indices, BoundingBox Bounds) : IDisposable
{
    public void Draw()
    {
        Vertices.GraphicsDevice.SetVertexBuffer(Vertices);
        Vertices.GraphicsDevice.Indices = Indices;
        Vertices.GraphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Indices.IndexCount / 3);
    }

    public void Dispose()
    {
        Vertices.Dispose();
        Indices.Dispose();
    }
}

/// <summary>
/// Collects shapes, and joins them into one mesh for each square of the city, so that what is behind the camera is left out.
/// </summary>
/// <param name="cell">The size of a square, in meters.</param>
public sealed class MeshBuilder(float cell = 200)
{
    private readonly Dictionary<Point, (List<CityVertex> Vertices, List<int> Indices)> _cells = [];

    /// <summary>
    /// Makes the style of a plain surface.
    /// </summary>
    public static Vector4 Plain(float roughness = 0.85f, float metal = 0, float glow = 0)
    {
        return new Vector4(0, metal, roughness, glow);
    }

    /// <summary>
    /// Places a point of the map in the world.
    /// </summary>
    public static Vector3 At(Vector2 place, float height = 0)
    {
        return new Vector3(place.X, height, place.Y);
    }

    /// <summary>
    /// Adds a face with four corners, in order around it. The first corner has the first coordinates, and the third one the last.
    /// </summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color, Vector4 style, Vector2 from = default, Vector2 to = default)
    {
        var (vertices, indices) = GetCell((a + c) / 2);
        var first = vertices.Count;
        vertices.Add(new CityVertex(a, normal, from, color, style));
        vertices.Add(new CityVertex(b, normal, new Vector2(to.X, from.Y), color, style));
        vertices.Add(new CityVertex(c, normal, to, color, style));
        vertices.Add(new CityVertex(d, normal, new Vector2(from.X, to.Y), color, style));
        indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    /// <summary>
    /// Adds a part of a model, placed in the world.
    /// </summary>
    public void Add(ModelPart part, Matrix world, Color color, Vector4 style)
    {
        var (vertices, indices) = GetCell(Vector3.Transform(part.Vertices[0].Position, world));
        var first = vertices.Count;
        // turns the normals without the stretch, which would lean them
        var turn = Matrix.Transpose(Matrix.Invert(world));
        vertices.AddRange(part.Vertices.Select(vertex => new CityVertex(
            Vector3.Transform(vertex.Position, world), Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, turn)), vertex.TextureCoordinate, color, style)));
        indices.AddRange(part.Indices.Select(index => first + index));
    }

    /// <summary>
    /// Adds a flat surface with any outline.
    /// </summary>
    public void Flat(IReadOnlyList<Vector2> outline, float height, Color color, Vector4 style)
    {
        var triangles = Polygon.Triangulate(outline);
        var (vertices, indices) = GetCell(At(outline[0]));
        var first = vertices.Count;
        vertices.AddRange(outline.Select(point => new CityVertex(At(point, height), Vector3.Up, point, color, style)));
        indices.AddRange(triangles.Select(index => first + index));
    }

    /// <summary>
    /// Adds a beam between two points, as wide and as high as told, under the line.
    /// </summary>
    public void Beam(Vector3 from, Vector3 to, float width, float height, Color color, Vector4 style)
    {
        var way = to - from;
        var side = new Vector3(-way.Z, 0, way.X);
        // turns a beam that stands to the east
        side = (side.LengthSquared() < 0.0001f ? Vector3.UnitX : Vector3.Normalize(side)) * width / 2;
        var forward = Vector3.Normalize(way);
        var up = Vector3.Normalize(Vector3.Cross(side, forward)) * height;
        up = up.Y < 0 || (up.Y == 0 && up.Z < 0) ? -up : up;
        // centers a beam that stands, and hangs the others under their line
        var low = MathF.Abs(forward.Y) > 0.9f ? -up / 2 : -up;
        var length = new Vector2(0, way.Length());
        var normal = Vector3.Normalize(side);
        var top = Vector3.Normalize(up);
        Quad(from + low + side, from + low + up + side, to + low + up + side, to + low + side, normal, color, style, default, length);
        Quad(from + low - side, from + low + up - side, to + low + up - side, to + low - side, -normal, color, style, default, length);
        Quad(from + low - side + up, from + low + side + up, to + low + side + up, to + low - side + up, top, color, style, default, length);
        Quad(from + low - side, from + low + side, to + low + side, to + low - side, -top, color, style, default, length);
        Quad(from + low - side, from + low + side, from + low + side + up, from + low - side + up, -forward, color, style);
        Quad(to + low - side, to + low + side, to + low + side + up, to + low - side + up, forward, color, style);
    }

    /// <summary>
    /// Adds a ribbon on the ground along a line, with the distance from its middle and the way along it as coordinates.
    /// </summary>
    public void Ribbon(IReadOnlyList<Vector2> points, Func<int, float> getHalfWidth, float height, Color color, Vector4 style, bool isClosed = false)
    {
        var walked = 0f;
        for (var i = 0; i < (isClosed ? points.Count : points.Count - 1); i++)
        {
            var next = (i + 1) % points.Count;
            var (a, b) = (points[i], points[next]);
            var (sideA, sideB) = (GetSide(i) * getHalfWidth(i), GetSide(next) * getHalfWidth(next));
            var length = Vector2.Distance(a, b);
            Quad(
                At(a - sideA, height), At(a + sideA, height), At(b + sideB, height), At(b - sideB, height), Vector3.Up, color, style,
                new Vector2(-getHalfWidth(i), walked), new Vector2(getHalfWidth(i), walked + length));
            walked += length;
        }

        Vector2 GetSide(int index)
        {
            var before = isClosed ? points[(index + points.Count - 1) % points.Count] : points[Math.Max(index - 1, 0)];
            var after = isClosed ? points[(index + 1) % points.Count] : points[Math.Min(index + 1, points.Count - 1)];
            var way = after - before;
            return way == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(new Vector2(-way.Y, way.X));
        }
    }

    /// <summary>
    /// Finds the lines where the shapes cross a height, to compare what is seen with what stops a car.
    /// </summary>
    public IEnumerable<(Vector2 From, Vector2 To)> GetOutline(float height)
    {
        foreach (var (vertices, indices) in _cells.Values)
        {
            for (var i = 0; i < indices.Count; i += 3)
            {
                Vector3[] corners = [vertices[indices[i]].Position, vertices[indices[i + 1]].Position, vertices[indices[i + 2]].Position];
                Vector2[] cuts =
                [
                    .. Enumerable.Range(0, 3).Select(j => (A: corners[j], B: corners[(j + 1) % 3])).Where(side => side.A.Y < height != side.B.Y < height)
                        .Select(side => Vector3.Lerp(side.A, side.B, (height - side.A.Y) / (side.B.Y - side.A.Y))).Select(cut => new Vector2(cut.X, cut.Z))
                ];
                if (cuts.Length == 2)
                {
                    yield return (cuts[0], cuts[1]);
                }
            }
        }
    }

    public List<Mesh> Build(GraphicsDevice device)
    {
        return
        [
            .. _cells.Values.Where(part => part.Indices.Count > 0).Select(part =>
            {
                var vertices = new VertexBuffer(device, typeof(CityVertex), part.Vertices.Count, BufferUsage.WriteOnly);
                var indices = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, part.Indices.Count, BufferUsage.WriteOnly);
                vertices.SetData(part.Vertices.ToArray());
                indices.SetData(part.Indices.ToArray());
                return new Mesh(vertices, indices, BoundingBox.CreateFromPoints(part.Vertices.Select(vertex => vertex.Position)));
            })
        ];
    }

    private (List<CityVertex> Vertices, List<int> Indices) GetCell(Vector3 place)
    {
        var key = new Point((int)MathF.Floor(place.X / cell), (int)MathF.Floor(place.Z / cell));
        if (!_cells.TryGetValue(key, out var found))
        {
            _cells[key] = found = ([], []);
        }

        return found;
    }
}
