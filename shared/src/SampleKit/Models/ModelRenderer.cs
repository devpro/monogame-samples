using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace SampleKit.Models;

public sealed class ModelRenderer : IDisposable
{
    // is larger than the images of the low-poly packs, which stay as sharp as they are
    private const int LargeImage = 1024;

    private readonly GraphicsDevice _device;
    private readonly SceneEffect _effect;
    private readonly Texture2D _white;
    private readonly Dictionary<byte[], string> _imageKeys = [];
    private readonly Dictionary<string, Texture2D> _textures = [];
    private readonly Dictionary<ModelPart, (VertexBuffer Vertices, IndexBuffer Indices)> _buffers = new(ReferenceEqualityComparer.Instance);
    private readonly Matrix[] _bones = new Matrix[SceneEffect.MaxBones];

    /// <summary>
    /// Gets or sets how solid the models are, from 0 to 1. A model that fades needs the blend state of the device.
    /// </summary>
    public float Alpha { get; set; } = 1;

    /// <summary>
    /// Gets or sets a texture that replaces the one of the models, for example to give the ground another color.
    /// </summary>
    public Texture2D? Replacement { get; set; }

    /// <summary>
    /// Gets or sets a function that gives another color to the parts of a model, for example to tell two robots apart.
    /// </summary>
    public Func<ModelPart, Vector3>? Paint { get; set; }

    /// <summary>
    /// Gets or sets how uneven the tones of the next models are, for a plain ground that would look empty.
    /// </summary>
    public float Grain
    {
        get => _effect.Grain;
        set => _effect.Grain = value;
    }

    /// <summary>
    /// Gets or sets the strength of the highlight, for metal and paint.
    /// </summary>
    public float Shine
    {
        get => _effect.Shine;
        set => _effect.Shine = value;
    }

    public ModelRenderer(GraphicsDevice device)
    {
        _device = device;
        _effect = new SceneEffect(device, MeshKind.Skinned);
        _white = new Texture2D(device, 1, 1);
        _white.SetData([Color.White]);
    }

    public void Begin(Matrix view, Matrix projection)
    {
        _effect.View = view;
        _effect.Projection = projection;
        // sets every state, because SpriteBatch changes them
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearWrap;
    }

    public void SetFog(Color color, float start, float end)
    {
        _effect.FogEnabled = true;
        _effect.FogColor = color.ToVector3();
        _effect.FogStart = start;
        _effect.FogEnd = end;
    }

    public void SetLight(Vector3 ambient, Vector3 color, Vector3 direction)
    {
        _effect.AmbientLightColor = ambient;
        _effect.LightColor = color;
        _effect.LightDirection = Vector3.Normalize(direction);
    }

    /// <summary>
    /// Draws a model with the matrices of its nodes, except the parts whose name or material is hidden.
    /// </summary>
    public void Draw(GltfModel model, Matrix[] nodes, Matrix world, IReadOnlySet<string>? hidden = null)
    {
        _effect.World = world;
        var blend = _device.BlendState;
        if (Alpha >= 1)
        {
            // draws a whole model as a solid one, because only a solid one has a shadow and a soft shade
            _device.BlendState = BlendState.Opaque;
        }

        foreach (var part in model.Parts)
        {
            if (hidden is not null && (hidden.Contains(part.Name) || hidden.Contains(part.Material)))
            {
                continue;
            }

            if (part.Skin is { } skin)
            {
                for (var i = 0; i < skin.Joints.Length; i++)
                {
                    _bones[i] = skin.InverseBinds[i] * nodes[skin.Joints[i]];
                }
            }
            else
            {
                _bones[0] = nodes[part.Node];
            }

            _effect.SetBoneTransforms(_bones);
            // shows a glowing part with its own light only
            _effect.DiffuseColor = part.Emissive == Vector3.Zero ? Paint?.Invoke(part) ?? part.Color : Vector3.Zero;
            _effect.EmissiveColor = part.Emissive;
            _effect.Alpha = Alpha;
            _effect.Texture = Replacement ?? GetTexture(part.Image);
            var (vertices, indices) = GetBuffers(part);
            _device.SetVertexBuffer(vertices);
            _device.Indices = indices;
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, part.Indices.Length / 3);
            }
        }

        _device.BlendState = blend;
    }

    /// <summary>
    /// Gets the texture of an image. The models of a pack each hold a copy of the same image, which is loaded once.
    /// </summary>
    public Texture2D GetTexture(byte[]? image)
    {
        if (image is null)
        {
            return _white;
        }

        if (_imageKeys.TryGetValue(image, out var known))
        {
            return _textures[known];
        }

        var key = Convert.ToHexString(SHA256.HashData(image));
        if (!_textures.ContainsKey(key))
        {
            using var stream = new MemoryStream(image);
            var texture = Texture2D.FromStream(_device, stream);
            _textures[key] = texture.Width > LargeImage ? AddSmallCopies(texture) : texture;
        }

        _imageKeys[image] = key;
        return _textures[key];
    }

    public void Dispose()
    {
        _effect.Dispose();
        _white.Dispose();
        foreach (var texture in _textures.Values)
        {
            texture.Dispose();
        }

        foreach (var (vertices, indices) in _buffers.Values)
        {
            vertices.Dispose();
            indices.Dispose();
        }
    }

    /// <summary>
    /// Gives a large texture its smaller copies, because its fine details would flicker on a model that is far away.
    /// </summary>
    private Texture2D AddSmallCopies(Texture2D source)
    {
        var (width, height) = (source.Width, source.Height);
        var pixels = new Color[width * height];
        source.GetData(pixels);
        source.Dispose();
        var texture = new Texture2D(_device, width, height, true, SurfaceFormat.Color);
        for (var level = 0; level < texture.LevelCount; level++)
        {
            texture.SetData(level, null, pixels, 0, width * height);
            var (nextWidth, nextHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            var next = new Color[nextWidth * nextHeight];
            for (var y = 0; y < nextHeight; y++)
            {
                for (var x = 0; x < nextWidth; x++)
                {
                    var (right, bottom) = (Math.Min((x * 2) + 1, width - 1), Math.Min((y * 2) + 1, height - 1));
                    var (a, b, c, d) = (pixels[(y * 2 * width) + (x * 2)], pixels[(y * 2 * width) + right], pixels[(bottom * width) + (x * 2)], pixels[(bottom * width) + right]);
                    next[(y * nextWidth) + x] = new Color((a.R + b.R + c.R + d.R) / 4, (a.G + b.G + c.G + d.G) / 4, (a.B + b.B + c.B + d.B) / 4, (a.A + b.A + c.A + d.A) / 4);
                }
            }

            (pixels, width, height) = (next, nextWidth, nextHeight);
        }

        return texture;
    }

    private (VertexBuffer Vertices, IndexBuffer Indices) GetBuffers(ModelPart part)
    {
        if (!_buffers.TryGetValue(part, out var buffers))
        {
            buffers = (
                new VertexBuffer(_device, typeof(ModelVertex), part.Vertices.Length, BufferUsage.WriteOnly),
                new IndexBuffer(_device, IndexElementSize.SixteenBits, part.Indices.Length, BufferUsage.WriteOnly));
            buffers.Vertices.SetData(part.Vertices);
            buffers.Indices.SetData(part.Indices);
            _buffers[part] = buffers;
        }

        return buffers;
    }
}
