using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SampleKit;

/// <summary>
/// Draws simple 3D shapes with flat colors.
/// </summary>
public sealed class Shapes(GraphicsDevice device) : IDisposable
{
    // stays under the 65535 primitives of a single draw call in the Reach profile, and is a multiple of 3
    private const int MaxVertices = 60_000;

    private static readonly Vector3 s_light = Vector3.Normalize(new Vector3(0.4f, 1f, 0.6f));

    private static readonly Vector3[] s_normals =
        [Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward];

    private readonly BasicEffect _effect = new(device) { VertexColorEnabled = true };
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[MaxVertices];
    private int _count;

    /// <summary>
    /// Gets or sets the blending, to be changed between <see cref="End"/> and <see cref="Begin(Matrix, Matrix)"/>.
    /// </summary>
    public BlendState BlendState { get; set; } = BlendState.Opaque;

    public void Begin(Matrix view, Matrix projection)
    {
        _effect.View = view;
        _effect.Projection = projection;
        _effect.FogEnabled = false;
        _count = 0;
    }

    public void Begin(Matrix view, Matrix projection, Color fogColor, float fogStart, float fogEnd)
    {
        Begin(view, projection);
        _effect.FogEnabled = true;
        _effect.FogColor = fogColor.ToVector3();
        _effect.FogStart = fogStart;
        _effect.FogEnd = fogEnd;
    }

    public void End()
    {
        Flush();
    }

    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        Triangle(a, b, c, color, color, color);
    }

    /// <summary>
    /// Draws a triangle whose color goes softly from one corner to the next.
    /// </summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colorA, Color colorB, Color colorC)
    {
        if (_count + 3 > MaxVertices)
        {
            Flush();
        }

        _vertices[_count++] = new VertexPositionColor(a, colorA);
        _vertices[_count++] = new VertexPositionColor(b, colorB);
        _vertices[_count++] = new VertexPositionColor(c, colorC);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        Triangle(a, b, c, color);
        Triangle(a, c, d, color);
    }

    public void Box(Vector3 center, Vector3 size, Color color, float yaw = 0)
    {
        Box(Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(center), size, color);
    }

    public void Box(Matrix world, Vector3 size, Color color)
    {
        var half = size / 2;
        foreach (var normal in s_normals)
        {
            var side = new Vector3(normal.Y, normal.Z, normal.X);
            var other = Vector3.Cross(normal, side);
            var shade = Shade(color, Vector3.TransformNormal(normal, world));
            Quad(
                Vector3.Transform((normal + side + other) * half, world),
                Vector3.Transform((normal + side - other) * half, world),
                Vector3.Transform((normal - side - other) * half, world),
                Vector3.Transform((normal - side + other) * half, world),
                shade);
        }
    }

    /// <summary>
    /// Draws a horizontal disc that fades from its center to its border.
    /// </summary>
    public void Disc(Vector3 center, float radius, Color color, Color border)
    {
        Disc(center, Vector3.Right * radius, Vector3.Backward * radius, color, border);
    }

    /// <summary>
    /// Draws a disc on the plane of two axes, such as the ones of the camera.
    /// </summary>
    public void Disc(Vector3 center, Vector3 right, Vector3 up, Color color, Color border)
    {
        const int sides = 16;
        for (var i = 0; i < sides; i++)
        {
            Triangle(center, GetPoint(i), GetPoint(i + 1), color);
            _vertices[_count - 1].Color = border;
            _vertices[_count - 2].Color = border;
        }

        Vector3 GetPoint(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return center + (right * MathF.Cos(angle)) + (up * MathF.Sin(angle));
        }
    }

    /// <summary>
    /// Draws a pyramid that stands on the center of its base.
    /// </summary>
    public void Pyramid(Vector3 center, Vector3 size, Color color, float yaw = 0)
    {
        Pyramid(Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(center), size, color);
    }

    public void Pyramid(Matrix world, Vector3 size, Color color)
    {
        var top = Vector3.Transform(new Vector3(0, size.Y, 0), world);
        for (var i = 0; i < 4; i++)
        {
            var angle = i * MathHelper.PiOver2;
            var normal = new Vector3(MathF.Round(MathF.Cos(angle)), 0, MathF.Round(MathF.Sin(angle)));
            var side = new Vector3(-normal.Z, 0, normal.X);
            var left = Vector3.Transform((normal + side) * size / 2 * new Vector3(1, 0, 1), world);
            var right = Vector3.Transform((normal - side) * size / 2 * new Vector3(1, 0, 1), world);
            Triangle(left, right, top, Shade(color, Vector3.TransformNormal(normal + (Vector3.Up * 0.5f), world)));
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
    }

    private static Color Shade(Color color, Vector3 normal)
    {
        var light = 0.55f + (0.45f * MathF.Max(0, Vector3.Dot(Vector3.Normalize(normal), s_light)));
        return new Color(color.ToVector3() * light);
    }

    private void Flush()
    {
        if (_count == 0)
        {
            return;
        }

        // sets every state, because SpriteBatch changes them
        device.BlendState = BlendState;
        // lets the transparent shapes overlap, although they are not sorted
        device.DepthStencilState = BlendState == BlendState.Opaque ? DepthStencilState.Default : DepthStencilState.DepthRead;
        device.RasterizerState = RasterizerState.CullNone;
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _count / 3);
        }

        _count = 0;
    }
}
