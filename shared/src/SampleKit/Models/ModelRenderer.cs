using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SampleKit.Models;

public sealed class ModelRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly SkinnedEffect _effect;
    private readonly Texture2D _white;
    private readonly Dictionary<byte[], string> _imageKeys = [];
    private readonly Dictionary<string, Texture2D> _textures = [];
    private readonly Dictionary<ModelPart, (VertexBuffer Vertices, IndexBuffer Indices)> _buffers = new(ReferenceEqualityComparer.Instance);
    private readonly Matrix[] _bones = new Matrix[SkinnedEffect.MaxBones];

    /// <summary>
    /// Gets or sets how solid the models are, from 0 to 1. A model that fades needs the blend state of the device.
    /// </summary>
    public float Alpha { get; set; } = 1;

    /// <summary>
    /// Gets or sets a texture that replaces the one of the models, for example to give the ground another color.
    /// </summary>
    public Texture2D? Replacement { get; set; }

    public ModelRenderer(GraphicsDevice device)
    {
        _device = device;
        _effect = new SkinnedEffect(device) { SpecularColor = Vector3.Zero };
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight1.Enabled = false;
        _effect.DirectionalLight2.Enabled = false;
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
        _effect.DirectionalLight0.DiffuseColor = color;
        _effect.DirectionalLight0.Direction = Vector3.Normalize(direction);
    }

    /// <summary>
    /// Draws a model with the matrices of its nodes, except the parts whose name is hidden.
    /// </summary>
    public void Draw(GltfModel model, Matrix[] nodes, Matrix world, IReadOnlySet<string>? hidden = null)
    {
        _effect.World = world;
        foreach (var part in model.Parts)
        {
            if (hidden?.Contains(part.Name) == true)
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
            _effect.DiffuseColor = part.Emissive == Vector3.Zero ? part.Color : Vector3.Zero;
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
            _textures[key] = Texture2D.FromStream(_device, stream);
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
