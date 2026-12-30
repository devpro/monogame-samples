using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace PlanetHopper;

/// <summary>
/// The mist of a view: its color, and the distances where it starts and where it hides everything.
/// </summary>
public readonly record struct Fog(Color Color, float Start, float End);

/// <summary>
/// Draws the sea of a level, which mirrors the sky and foams at the shores, and the ground of a gorge under it.
/// </summary>
public sealed class WaterView : IDisposable
{
    // is where the sea ends, behind the mist
    private const float Far = 420;

    private readonly GraphicsDevice _device;
    private readonly SceneEffect _water;
    private readonly VertexBuffer _surface;
    private readonly IndexBuffer _surfaceOrder;
    private readonly SceneEffect? _bed;
    private readonly VertexBuffer? _bedCorners;
    private readonly IndexBuffer? _bedOrder;

    public WaterView(GraphicsDevice device, Course course, Color color)
    {
        _device = device;
        _water = new SceneEffect(device, MeshKind.Water) { FogEnabled = true };
        var end = course.Goal.Z - 40;
        var shores = course.Solids.Where(solid => solid.Max.Y > course.Depth && solid.Min.Y < course.Depth + 1 && course.Gorge is null).ToList();
        (_surface, _surfaceOrder) = Build(GetLines(-34, 34, 1), GetLines(end, 45, 1), (x, z) =>
        {
            var gap = shores.Count == 0 ? 9 : shores.Min(shore => GetGap(shore, x, z));
            return new GroundVertex(new Vector3(x, 0, z), Vector3.Up, new Color(color, MathHelper.Clamp(1 - (gap / 2.2f), 0, 1)));
        });

        if (course.Gorge is { } gorge)
        {
            _bed = new SceneEffect(device, MeshKind.Ground) { FogEnabled = true, Shine = 0.5f, Grain = 0.35f };
            (_bedCorners, _bedOrder) = Build(GetSteps(gorge.Min.X - 1, gorge.Max.X + 1), GetSteps(gorge.Min.Z - 8, gorge.Max.Z + 8), (x, z) =>
                new GroundVertex(new Vector3(x, gorge.Min.Y + 0.02f + (MathF.Sin((x * 0.9f) + (z * 0.4f)) * 0.02f), z), Vector3.Up, new Color(158, 146, 122)));
        }
    }

    public void DrawSurface(Matrix view, Matrix projection, Sky sky, Fog fog, float height)
    {
        Set(_water, view, projection, sky, fog);
        _water.World = Matrix.CreateTranslation(0, height, 0);
        Draw(_water, _surface, _surfaceOrder);
    }

    /// <summary>
    /// Draws the ground under the water, with the light of the lamps that are near.
    /// </summary>
    public void DrawBed(Matrix view, Matrix projection, Sky sky, Fog fog, IReadOnlyList<Vector3> lamps)
    {
        if (_bed is null)
        {
            return;
        }

        Set(_bed, view, projection, sky, fog);
        for (var i = 0; i < _bed.Lamps.Length; i++)
        {
            _bed.Lamps[i] = i < lamps.Count ? new Vector4(lamps[i], 11) : Vector4.Zero;
        }

        _bed.LampColor = new Vector3(0.75f, 0.6f, 0.4f);
        Draw(_bed, _bedCorners!, _bedOrder!);
    }

    public void Dispose()
    {
        _water.Dispose();
        _surface.Dispose();
        _surfaceOrder.Dispose();
        _bed?.Dispose();
        _bedCorners?.Dispose();
        _bedOrder?.Dispose();
    }

    private static void Set(SceneEffect effect, Matrix view, Matrix projection, Sky sky, Fog fog)
    {
        (effect.View, effect.Projection, effect.Sky) = (view, projection, sky);
        (effect.FogStart, effect.FogEnd, effect.FogColor) = (fog.Start, fog.End, fog.Color.ToVector3());
        effect.LightDirection = -sky.SunWay;
        effect.AmbientLightColor = new Vector3(0.6f, 0.62f, 0.72f);
        effect.LightColor = new Vector3(0.62f, 0.5f, 0.42f);
    }

    private static float GetGap(BoundingBox shore, float x, float z)
    {
        var aside = MathF.Max(0, MathF.Max(shore.Min.X - x, x - shore.Max.X));
        var ahead = MathF.Max(0, MathF.Max(shore.Min.Z - z, z - shore.Max.Z));
        return MathF.Sqrt((aside * aside) + (ahead * ahead));
    }

    /// <summary>
    /// Gives the lines of a grid that is fine near the islands and wide behind them.
    /// </summary>
    private static List<float> GetLines(float from, float to, float step)
    {
        var lines = new List<float>();
        for (var line = from - Far; line < from; line += 30)
        {
            lines.Add(line);
        }

        for (var line = from; line < to; line += step)
        {
            lines.Add(line);
        }

        for (var line = to; line <= to + Far; line += 30)
        {
            lines.Add(line);
        }

        return lines;
    }

    private static List<float> GetSteps(float from, float to)
    {
        var count = (int)MathF.Ceiling((to - from) / 2);
        return [.. Enumerable.Range(0, count + 1).Select(i => MathHelper.Lerp(from, to, i / (float)count))];
    }

    private (VertexBuffer Corners, IndexBuffer Order) Build(List<float> columns, List<float> rows, Func<float, float, GroundVertex> getCorner)
    {
        GroundVertex[] corners = [.. rows.SelectMany(z => columns.Select(x => getCorner(x, z)))];
        var order = new List<int>();
        for (var row = 0; row < rows.Count - 1; row++)
        {
            for (var column = 0; column < columns.Count - 1; column++)
            {
                var first = (row * columns.Count) + column;
                order.AddRange([first, first + 1, first + columns.Count + 1, first, first + columns.Count + 1, first + columns.Count]);
            }
        }

        var vertices = new VertexBuffer(_device, GroundVertex.Declaration, corners.Length, BufferUsage.WriteOnly);
        vertices.SetData(corners);
        var indices = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, order.Count, BufferUsage.WriteOnly);
        indices.SetData(order.ToArray());
        return (vertices, indices);
    }

    private void Draw(SceneEffect effect, VertexBuffer vertices, IndexBuffer indices)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SetVertexBuffer(vertices);
        _device.Indices = indices;
        effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, indices.IndexCount / 3);
    }
}
