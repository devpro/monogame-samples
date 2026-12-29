using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace LanternSky;

/// <summary>
/// The wedge ship of the XNA tutorials, on the video card.
/// </summary>
public sealed class ShipModel : IDisposable
{
    // makes the ship about 9 units long
    private const float Size = 0.0029f;

    private const int Hull = 0;
    private const int Glass = 1;

    private readonly GraphicsDevice _device;
    private readonly SceneEffect _effect;
    private readonly VertexBuffer[] _parts;
    private readonly Texture2D[] _liveries;
    private readonly Texture2D _white;

    public ShipModel(GraphicsDevice device, string folder, Look look)
    {
        _device = device;
        _effect = new SceneEffect(device, MeshKind.Lit) { FogEnabled = true };
        SetLook(look);
        var mesh = FbxMesh.Parse(File.ReadAllText(Path.Combine(folder, "ship.fbx")));
        _parts = [.. mesh.Parts.Select(CreateBuffer)];
        _liveries = [.. ((string[])["ship_tex.tga", "wedge_p1_diff_v2.tga", "wedge_p1_diff_v3.tga"]).Select(name => Load(Path.Combine(folder, name)))];
        _white = new Texture2D(device, 1, 1);
        _white.SetData([Color.White]);
    }

    public int LiveryCount => _liveries.Length;

    public void SetLook(Look look)
    {
        (_effect.LightColor, _effect.AmbientLightColor, _effect.LightDirection) = (look.SunColor, look.Ambient * 1.15f, -look.Sky.SunWay);
        (_effect.FogColor, _effect.FogStart, _effect.FogEnd) = (look.Sky.Low.ToVector3(), look.FogStart, look.FogEnd);
    }

    public void Draw(Matrix world, Matrix view, Matrix projection, int livery)
    {
        _effect.EmissiveColor = Vector3.Zero;
        DrawPart(Hull, world, view, projection, _liveries[livery], Vector3.One, 0.35f);
        DrawPart(Glass, world, view, projection, _white, new Vector3(0.3f, 0.5f, 0.56f), 0.6f);
        DrawPart(Glass + 1, world, view, projection, _white, new Vector3(0.62f, 0.6f, 0.6f), 0.3f);
    }

    /// <summary>
    /// Draws a copy made out of the dark. The mark goes from 0 to 1 after a hit.
    /// </summary>
    public void DrawDark(Matrix world, Matrix view, Matrix projection, float mark)
    {
        _effect.EmissiveColor = Vector3.Lerp(new Vector3(0.1f, 0.05f, 0.17f), new Vector3(0.6f, 0.42f, 0.24f), mark);
        for (var i = 0; i < _parts.Length; i++)
        {
            DrawPart(i, world, view, projection, i == Hull ? _liveries[0] : _white, new Vector3(0.1f, 0.07f, 0.14f), 0.25f);
        }

        _effect.EmissiveColor = Vector3.Zero;
    }

    public void Dispose()
    {
        foreach (var part in _parts)
        {
            part.Dispose();
        }

        foreach (var livery in _liveries.Append(_white))
        {
            livery.Dispose();
        }

        _effect.Dispose();
    }

    private void DrawPart(int part, Matrix world, Matrix view, Matrix projection, Texture2D livery, Vector3 color, float shine)
    {
        if (part >= _parts.Length)
        {
            return;
        }

        (_effect.World, _effect.View, _effect.Projection) = (Matrix.CreateScale(Size) * world, view, projection);
        (_effect.Texture, _effect.DiffuseColor, _effect.Shine) = (livery, color, shine);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearWrap;
        _device.SetVertexBuffer(_parts[part]);
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawPrimitives(PrimitiveType.TriangleList, 0, _parts[part].VertexCount / 3);
    }

    private VertexBuffer CreateBuffer(VertexPositionNormalTexture[] vertices)
    {
        var buffer = new VertexBuffer(_device, VertexPositionNormalTexture.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
        buffer.SetData(vertices);
        return buffer;
    }

    private Texture2D Load(string path)
    {
        var image = TgaImage.Parse(File.ReadAllBytes(path));
        var texture = new Texture2D(_device, image.Width, image.Height, true, SurfaceFormat.Color);
        for (var level = 0; level < texture.LevelCount; level++)
        {
            texture.SetData(level, null, image.Pixels, 0, image.Pixels.Length);
            image = image.Halve();
        }

        return texture;
    }
}
