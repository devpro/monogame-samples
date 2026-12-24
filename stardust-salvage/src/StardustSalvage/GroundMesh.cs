using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardustSalvage;

/// <summary>
/// The matter of a floor.
/// </summary>
public enum Floor
{
    Earth,
    Sand,
    Snow,
    Plates
}

/// <summary>
/// Keeps the triangles of a floor, with a fine picture of its matter over their colors.
/// Mixes a small picture with a large one, so that the eye finds no repetition.
/// </summary>
public sealed class GroundMesh : IDisposable
{
    private const int Size = 512;

    private readonly GraphicsDevice _device;
    private readonly DualTextureEffect _effect;
    private readonly List<Vertex> _vertices = [];
    private VertexBuffer? _buffer;

    public GroundMesh(GraphicsDevice device, Floor floor)
    {
        _device = device;
        _effect = new DualTextureEffect(device)
        {
            VertexColorEnabled = true,
            Texture = CreateTexture(Floors.GetGrain(floor, Size)),
            Texture2 = CreateTexture(Floors.GetStains(Size, floor == Floor.Snow ? 0.05f : 0.13f))
        };
    }

    public void Add(Vector3 a, Color colorA, Vector2 gridA, Vector3 b, Color colorB, Vector2 gridB, Vector3 c, Color colorC, Vector2 gridC)
    {
        _vertices.Add(new(a, colorA, gridA, gridA * 0.137f));
        _vertices.Add(new(b, colorB, gridB, gridB * 0.137f));
        _vertices.Add(new(c, colorC, gridC, gridC * 0.137f));
    }

    public void Close(Look look)
    {
        (_effect.FogEnabled, _effect.FogColor, _effect.FogStart, _effect.FogEnd) = (true, look.Horizon.ToVector3(), look.FogStart, look.FogEnd);
        if (_vertices.Count == 0)
        {
            return;
        }

        _buffer = new VertexBuffer(_device, Vertex.Declaration, _vertices.Count, BufferUsage.WriteOnly);
        _buffer.SetData(_vertices.ToArray());
        _vertices.Clear();
    }

    public void Draw(Matrix view, Matrix projection)
    {
        if (_buffer is null)
        {
            return;
        }

        (_effect.World, _effect.View, _effect.Projection) = (Matrix.Identity, view, projection);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        // reads the smaller copies in the distance, because fine grains would flicker there
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;
        _device.SamplerStates[1] = SamplerState.AnisotropicWrap;
        _device.SetVertexBuffer(_buffer);
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawPrimitives(PrimitiveType.TriangleList, 0, _buffer.VertexCount / 3);
        }

        // forgets the pictures, because a model that loads its own one later would else take their place
        (_device.Textures[0], _device.Textures[1]) = (null, null);
    }

    public void Dispose()
    {
        _buffer?.Dispose();
        _effect.Texture.Dispose();
        _effect.Texture2.Dispose();
        _effect.Dispose();
    }

    private Texture2D CreateTexture(float[] shades)
    {
        var texture = new Texture2D(_device, Size, Size, true, SurfaceFormat.Color);
        for (var (level, size) = (0, Size); size > 0; level++, size /= 2)
        {
            texture.SetData(level, null, [.. shades.Select(shade => new Color(shade, shade, shade))], 0, size * size);
            shades = Halve(shades, size);
        }

        return texture;
    }

    private static float[] Halve(float[] shades, int size)
    {
        var half = size / 2;
        var result = new float[half * half];
        for (var i = 0; i < result.Length; i++)
        {
            var start = (i / half * 2 * size) + (i % half * 2);
            result[i] = (shades[start] + shades[start + 1] + shades[start + size] + shades[start + size + 1]) / 4;
        }

        return result;
    }

    private readonly record struct Vertex(Vector3 Position, Color Color, Vector2 Grain, Vector2 Stain) : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }
}
