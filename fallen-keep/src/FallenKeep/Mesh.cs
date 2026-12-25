using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FallenKeep;

/// <summary>
/// The corner of a wall, a rock or the ground. The alpha of the color tells how much moss and dirt it takes.
/// </summary>
public readonly record struct StoneVertex(Vector3 Position, Vector3 Normal, Vector2 Uv, Color Color) : IVertexType
{
    private static readonly VertexDeclaration s_declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 0));

    VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
}

/// <summary>
/// Triangles on the graphics card, with the box that holds them.
/// </summary>
public sealed class Mesh : IDisposable
{
    private readonly VertexBuffer _vertices;
    private readonly IndexBuffer _indices;

    private Mesh(VertexBuffer vertices, IndexBuffer indices, BoundingBox bounds)
    {
        (_vertices, _indices, Bounds) = (vertices, indices, bounds);
    }

    public BoundingBox Bounds { get; }

    public static Mesh Create(GraphicsDevice device, IReadOnlyList<StoneVertex> vertices, IReadOnlyList<int> indices)
    {
        var bounds = BoundingBox.CreateFromPoints(vertices.Select(vertex => vertex.Position));
        return Create(device, vertices.ToArray(), [.. indices], bounds);
    }

    public static Mesh Create<T>(GraphicsDevice device, T[] vertices, int[] indices, BoundingBox bounds)
        where T : struct, IVertexType
    {
        var vertexBuffer = new VertexBuffer(device, typeof(T), vertices.Length, BufferUsage.WriteOnly);
        vertexBuffer.SetData(vertices);
        var indexBuffer = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indices.Length, BufferUsage.WriteOnly);
        indexBuffer.SetData(indices);
        return new Mesh(vertexBuffer, indexBuffer, bounds);
    }

    public void Draw()
    {
        var device = _vertices.GraphicsDevice;
        device.SetVertexBuffer(_vertices);
        device.Indices = _indices;
        device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, _indices.IndexCount / 3);
    }

    /// <summary>
    /// Draws the triangles once for each spot of a list.
    /// </summary>
    public void DrawMany(VertexBuffer spots, int count)
    {
        var device = _vertices.GraphicsDevice;
        device.SetVertexBuffers(new VertexBufferBinding(_vertices), new VertexBufferBinding(spots, 0, 1));
        device.Indices = _indices;
        device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, _indices.IndexCount / 3, count);
    }

    public void Dispose()
    {
        _vertices.Dispose();
        _indices.Dispose();
    }
}
