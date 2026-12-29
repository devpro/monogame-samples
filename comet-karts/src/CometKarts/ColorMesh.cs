using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace CometKarts;

/// <summary>
/// Keeps many colored triangles on the video card, so that a whole world costs one draw call.
/// </summary>
public sealed class ColorMesh(GraphicsDevice device) : IDisposable
{
    private readonly SceneEffect _effect = new(device, MeshKind.Color);
    private readonly List<VertexPositionColor> _vertices = [];
    private VertexBuffer? _buffer;

    public void Add(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        Add(a, color, b, color, c, color);
    }

    public void Add(Vector3 a, Color colorA, Vector3 b, Color colorB, Vector3 c, Color colorC)
    {
        _vertices.Add(new VertexPositionColor(a, colorA));
        _vertices.Add(new VertexPositionColor(b, colorB));
        _vertices.Add(new VertexPositionColor(c, colorC));
    }

    /// <summary>
    /// Gets or sets if the mesh is the sky around the camera.
    /// </summary>
    public bool IsSky
    {
        get => _effect.IsSky;
        set => _effect.IsSky = value;
    }

    /// <summary>
    /// Sends the triangles to the video card.
    /// </summary>
    public void Close()
    {
        _buffer = new VertexBuffer(device, VertexPositionColor.VertexDeclaration, _vertices.Count, BufferUsage.WriteOnly);
        _buffer.SetData(_vertices.ToArray());
        _vertices.Clear();
    }

    /// <summary>
    /// Gets or sets how uneven the tones of the triangles are, for a plain ground that would look empty.
    /// </summary>
    public float Grain
    {
        get => _effect.Grain;
        set => _effect.Grain = value;
    }

    public void SetFog(Color color, float start, float end)
    {
        _effect.FogEnabled = true;
        _effect.FogColor = color.ToVector3();
        _effect.FogStart = start;
        _effect.FogEnd = end;
    }

    public void Draw(Matrix world, Matrix view, Matrix projection, DepthStencilState depth)
    {
        _effect.World = world;
        _effect.View = view;
        _effect.Projection = projection;
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = depth;
        device.RasterizerState = RasterizerState.CullNone;
        device.SetVertexBuffer(_buffer);
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawPrimitives(PrimitiveType.TriangleList, 0, _buffer!.VertexCount / 3);
        }
    }

    public void Dispose()
    {
        _buffer?.Dispose();
        _effect.Dispose();
    }
}
