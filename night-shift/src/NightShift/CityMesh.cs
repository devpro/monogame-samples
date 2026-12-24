using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace NightShift;

/// <summary>
/// Joins the models that never move into large blocks, with their light already in the colors.
/// A street has hundreds of models, and one draw call for each would cost too much.
/// </summary>
public sealed class CityMesh(GraphicsDevice device, Func<Vector3, Vector3, Color> light) : IDisposable
{
    private const float BlockSize = 110;

    // finds the glass of the houses in the image of the pack
    private const float GlassRight = 0.25f;
    private const float GlassTop = 0.75f;

    // points at a cream color of the same image
    private static readonly Vector2 s_litGlass = new(0.66f, 0.55f);

    private readonly BasicEffect _effect = new(device) { VertexColorEnabled = true, TextureEnabled = true };
    private readonly Dictionary<Point, (List<VertexPositionColorTexture> Vertices, List<int> Indices)> _open = [];
    private readonly List<(VertexBuffer Vertices, IndexBuffer Indices, BoundingBox Bounds)> _blocks = [];

    public void Add(GltfModel model, Prop prop, Random? windows, float height = 0)
    {
        var world = Matrix.CreateScale(prop.Scale) * Matrix.CreateRotationY(prop.Yaw) * Matrix.CreateTranslation(prop.Position.X, height, prop.Position.Y);
        var key = new Point((int)MathF.Floor(prop.Position.X / BlockSize), (int)MathF.Floor(prop.Position.Y / BlockSize));
        if (!_open.TryGetValue(key, out var block))
        {
            _open[key] = block = ([], []);
        }

        foreach (var part in model.Parts)
        {
            var place = model.RestMatrices[part.Node] * world;
            var lit = windows is null ? [] : FindLitWindows(part, windows);
            var first = block.Vertices.Count;
            for (var i = 0; i < part.Vertices.Length; i++)
            {
                var vertex = part.Vertices[i];
                var position = Vector3.Transform(vertex.Position, place);
                var normal = Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, place));
                block.Vertices.Add(lit.Contains(i)
                    ? new VertexPositionColorTexture(position, new Color(255, 214, 150), s_litGlass)
                    : new VertexPositionColorTexture(position, light(position, normal), vertex.TextureCoordinate));
            }

            block.Indices.AddRange(part.Indices.Select(index => first + index));
        }
    }

    public void Close()
    {
        foreach (var (vertices, indices) in _open.Values)
        {
            var vertexBuffer = new VertexBuffer(device, VertexPositionColorTexture.VertexDeclaration, vertices.Count, BufferUsage.WriteOnly);
            vertexBuffer.SetData(vertices.ToArray());
            var indexBuffer = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indices.Count, BufferUsage.WriteOnly);
            indexBuffer.SetData(indices.ToArray());
            _blocks.Add((vertexBuffer, indexBuffer, BoundingBox.CreateFromPoints(vertices.Select(vertex => vertex.Position))));
        }

        _open.Clear();
    }

    public void SetFog(Color color, float start, float end)
    {
        (_effect.FogEnabled, _effect.FogColor, _effect.FogStart, _effect.FogEnd) = (true, color.ToVector3(), start, end);
    }

    public void Draw(Matrix view, Matrix projection, Texture2D texture)
    {
        var frustum = new BoundingFrustum(view * projection);
        (_effect.View, _effect.Projection, _effect.Texture) = (view, projection, texture);
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullNone;
        device.SamplerStates[0] = SamplerState.LinearClamp;
        foreach (var (vertices, indices, bounds) in _blocks)
        {
            if (!frustum.Intersects(bounds))
            {
                continue;
            }

            device.SetVertexBuffer(vertices);
            device.Indices = indices;
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, indices.IndexCount / 3);
            }
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
        foreach (var (vertices, indices, _) in _blocks)
        {
            vertices.Dispose();
            indices.Dispose();
        }
    }

    /// <summary>
    /// Chooses the windows with a light behind them. The triangles that share a corner are one window.
    /// </summary>
    private static HashSet<int> FindLitWindows(ModelPart part, Random random)
    {
        var groups = Enumerable.Range(0, part.Vertices.Length).ToArray();
        for (var i = 0; i < part.Indices.Length; i += 3)
        {
            var root = Find(part.Indices[i]);
            groups[Find(part.Indices[i + 1])] = root;
            groups[Find(part.Indices[i + 2])] = root;
        }

        var states = new Dictionary<int, bool>();
        var lit = new HashSet<int>();
        for (var i = 0; i < part.Vertices.Length; i++)
        {
            var place = part.Vertices[i].TextureCoordinate;
            if (place.X >= GlassRight || place.Y < GlassTop)
            {
                continue;
            }

            var root = Find(i);
            if (!states.TryGetValue(root, out var isLit))
            {
                states[root] = isLit = random.NextSingle() < 0.45f;
            }

            if (isLit)
            {
                lit.Add(i);
            }
        }

        return lit;

        int Find(int index)
        {
            while (groups[index] != index)
            {
                index = groups[index] = groups[groups[index]];
            }

            return index;
        }
    }
}
