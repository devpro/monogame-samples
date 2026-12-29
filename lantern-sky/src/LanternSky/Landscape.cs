using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace LanternSky;

/// <summary>
/// The ground, the water, the trees and the towers of a region, on the video card.
/// </summary>
public sealed partial class Landscape : IDisposable
{
    // makes 16 tiles of 50 cells on each side
    private const int TileCount = 16;
    private const int TileCells = 50;
    private const float Cell = 7;
    private const int Side = (TileCount * TileCells) + 1;
    private const float Half = (Side - 1) * Cell / 2;

    // goes on behind the border with larger cells, up to where the haze hides everything
    private const float FarCell = 70;
    private const float FarHalf = 7000;

    // throws no shadow by itself farther than this, because the picture of the shadows ends before
    private const float ShadowRange = 420;

    private readonly GraphicsDevice _device;
    private readonly SceneEffect _ground;
    private readonly SceneEffect _water;
    private readonly SceneEffect _light;
    private readonly List<(VertexBuffer Buffer, BoundingBox Box)> _tiles = [];
    private readonly List<(VertexBuffer Buffer, BoundingBox Box)> _things = [];
    private readonly IndexBuffer _tileIndexes;
    private readonly (VertexBuffer Buffer, IndexBuffer Indexes) _far;
    private readonly (VertexBuffer Buffer, IndexBuffer Indexes)? _surface;
    private readonly bool _isCloud;
    private readonly Land _land;
    private readonly Look _look;
    private readonly float[] _heights = new float[Side * Side];

    public Landscape(GraphicsDevice device, Voyage voyage, Look look)
    {
        (_device, _land, _look) = (device, voyage.Land, look);
        _isCloud = voyage.Region.Kind == RegionKind.Clouds;
        _ground = CreateEffect(MeshKind.Ground);
        _ground.Shine = voyage.Region.Kind == RegionKind.Snow ? 0.55f : 1.1f;
        _ground.Grain = voyage.Region.Kind == RegionKind.Snow ? 0.12f : 0.3f;
        _water = CreateEffect(_isCloud ? MeshKind.Ground : voyage.Region.Kind == RegionKind.Ember ? MeshKind.Lava : MeshKind.Water);
        _water.Shine = 0.35f;
        _water.EmissiveColor = look.Shine;
        _ground.Wet = look.Wet;
        _light = CreateEffect(MeshKind.Color);
        Parallel.For(0, Side, row =>
        {
            for (var column = 0; column < Side; column++)
            {
                _heights[(row * Side) + column] = _land.GetHeight(new Vector2((column * Cell) - Half, (row * Cell) - Half));
            }
        });

        _tileIndexes = CreateIndexes(TileCells, TileCells, null);
        AddTiles();
        _far = CreateSheet(FarCell, FarHalf, GetFarGround, (x, z) => MathF.Max(MathF.Abs(x), MathF.Abs(z)) < Half - FarCell);
        _surface = voyage.Region.Kind == RegionKind.Snow ? null
            : _isCloud ? CreateSheet(26, FarHalf, GetCloud, (_, _) => false) : CreateSheet(20, FarHalf, GetWater, (_, _) => false);
        AddThings(voyage);
    }

    public void Draw(Matrix view, Matrix projection, Voyage voyage, float time)
    {
        var focus = voyage.Flight.Position;
        var isShadow = Stage.Current is { IsShadow: true };
        var frustum = Stage.GetFrustum(view, projection);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        (_ground.View, _ground.Projection, _water.View, _water.Projection) = (view, projection, view, projection);
        _water.Sky = _look.Sky with { Time = time };
        PlaceLamps(voyage);
        _ground.CurrentTechnique.Passes[0].Apply();
        foreach (var (buffer, box) in _things)
        {
            if (frustum.Intersects(box) && (!isShadow || box.Intersects(new BoundingSphere(focus, ShadowRange))))
            {
                _device.SetVertexBuffer(buffer);
                _device.DrawPrimitives(PrimitiveType.TriangleList, 0, buffer.VertexCount / 3);
            }
        }

        // leaves the ground out of the shadow picture, because its colors hold the shadows of the mountains already
        if (isShadow)
        {
            return;
        }

        _device.Indices = _tileIndexes;
        foreach (var (buffer, box) in _tiles)
        {
            if (frustum.Intersects(box))
            {
                _device.SetVertexBuffer(buffer);
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, _tileIndexes.IndexCount / 3);
            }
        }

        DrawSheet(_far);
        if (_surface is { } surface)
        {
            _water.CurrentTechnique.Passes[0].Apply();
            DrawSheet(surface);
        }

        DrawGlows(voyage, view, projection, frustum);
    }

    public void Dispose()
    {
        foreach (var (buffer, _) in _tiles.Concat(_things).Concat(_glows))
        {
            buffer.Dispose();
        }

        foreach (var windows in _windows)
        {
            windows?.Dispose();
        }

        _tileIndexes.Dispose();
        _far.Buffer.Dispose();
        _far.Indexes.Dispose();
        _surface?.Buffer.Dispose();
        _surface?.Indexes.Dispose();
        _ground.Dispose();
        _water.Dispose();
        _light.Dispose();
    }

    /// <summary>
    /// Draws what shines by itself. The windows get warm with the lantern of their village.
    /// </summary>
    private void DrawGlows(Voyage voyage, Matrix view, Matrix projection, BoundingFrustum frustum)
    {
        (_light.View, _light.Projection, _light.DiffuseColor) = (view, projection, Vector3.One);
        _light.CurrentTechnique.Passes[0].Apply();
        foreach (var (buffer, box) in _glows.Where(glow => frustum.Intersects(glow.Box)))
        {
            _device.SetVertexBuffer(buffer);
            _device.DrawPrimitives(PrimitiveType.TriangleList, 0, buffer.VertexCount / 3);
        }

        for (var i = 0; i < _windows.Count; i++)
        {
            if (_windows[i] is { } windows)
            {
                _light.DiffuseColor = Vector3.Lerp(new Vector3(0.13f, 0.17f, 0.28f), Vector3.One, Noise.Smooth(voyage.Lanterns[i].Warmth));
                _light.CurrentTechnique.Passes[0].Apply();
                _device.SetVertexBuffer(windows);
                _device.DrawPrimitives(PrimitiveType.TriangleList, 0, windows.VertexCount / 3);
            }
        }
    }

    /// <summary>
    /// Lets the lanterns that burn, and the ship a little, light the ground around them.
    /// </summary>
    private void PlaceLamps(Voyage voyage)
    {
        var flight = voyage.Flight;
        for (var i = 0; i < _ground.Lamps.Length; i++)
        {
            var lamp = i == 0 ? new Vector4(flight.Position + (flight.Forward * 12) + new Vector3(0, 6, 0), 62)
                : i <= voyage.Lanterns.Count ? new Vector4(voyage.Lanterns[i - 1].Flame, 460 * voyage.Lanterns[i - 1].Warmth) : Vector4.Zero;
            (_ground.Lamps[i], _water.Lamps[i]) = (lamp, lamp);
        }

        _ground.LampColor = _water.LampColor = new Vector3(1, 0.68f, 0.36f) * _look.Lamp;
    }

    private SceneEffect CreateEffect(MeshKind kind)
    {
        return new SceneEffect(_device, kind)
        {
            Sky = _look.Sky,
            FogEnabled = true,
            FogColor = _look.Sky.Low.ToVector3(),
            FogStart = _look.FogStart,
            FogEnd = _look.FogEnd,
            LightColor = _look.SunColor,
            AmbientLightColor = _look.Ambient,
            LightDirection = -_look.Sky.SunWay
        };
    }

    private void DrawSheet((VertexBuffer Buffer, IndexBuffer Indexes) sheet)
    {
        _device.SetVertexBuffer(sheet.Buffer);
        _device.Indices = sheet.Indexes;
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, sheet.Indexes.IndexCount / 3);
    }

    private float GetHeight(int column, int row)
    {
        return _heights[(Math.Clamp(row, 0, Side - 1) * Side) + Math.Clamp(column, 0, Side - 1)];
    }

    /// <summary>
    /// Follows the light from a place to the sun, and tells how much of it the mountains let through.
    /// </summary>
    private float GetSunShare(Vector3 place)
    {
        var way = Vector3.Normalize(_look.Sky.SunWay);
        var light = 1f;
        var length = 12f;
        for (var i = 0; i < 26; i++)
        {
            var spot = place + (way * length);
            var (column, row) = ((int)MathF.Round((spot.X + Half) / Cell), (int)MathF.Round((spot.Z + Half) / Cell));
            if (column < 0 || row < 0 || column >= Side || row >= Side)
            {
                break;
            }

            // makes the border of a shadow wider with the distance, as the sky does
            light = MathF.Min(light, 0.5f + ((spot.Y - GetHeight(column, row)) / (length * 0.09f)));
            length *= 1.17f;
            if (light <= 0)
            {
                return 0;
            }
        }

        return Noise.Smooth(light);
    }

    private void AddTiles()
    {
        var vertices = new GroundVertex[Side * Side];
        Parallel.For(0, Side, row =>
        {
            for (var column = 0; column < Side; column++)
            {
                var place = new Vector3((column * Cell) - Half, GetHeight(column, row), (row * Cell) - Half);
                var normal = Vector3.Normalize(new Vector3(
                    GetHeight(column - 1, row) - GetHeight(column + 1, row), 2 * Cell, GetHeight(column, row - 1) - GetHeight(column, row + 1)));
                var color = Look.GetGround(_land.Region.Kind, place, normal, Noise.Get(place.X / 17, (place.Z + place.Y) / 17));
                vertices[(row * Side) + column] = new GroundVertex(place, normal, new Color(color, GetSunShare(place)));
            }
        });

        const int points = TileCells + 1;
        for (var tile = 0; tile < TileCount * TileCount; tile++)
        {
            var (left, top) = (tile % TileCount * TileCells, tile / TileCount * TileCells);
            var part = new GroundVertex[points * points];
            for (var i = 0; i < part.Length; i++)
            {
                part[i] = vertices[((top + (i / points)) * Side) + left + (i % points)];
            }

            _tiles.Add((CreateBuffer(part), BoundingBox.CreateFromPoints(part.Select(vertex => vertex.Position))));
        }
    }

    private GroundVertex GetFarGround(float x, float z)
    {
        var height = _land.GetHeight(new Vector2(x, z));
        var normal = Vector3.Normalize(new Vector3(
            _land.GetHeight(new Vector2(x - 20, z)) - _land.GetHeight(new Vector2(x + 20, z)), 40,
            _land.GetHeight(new Vector2(x, z - 20)) - _land.GetHeight(new Vector2(x, z + 20))));
        // hides the joint under the fine ground
        var sinks = MathF.Max(MathF.Abs(x), MathF.Abs(z)) < Half + 1 ? 14 : 0;
        var place = new Vector3(x, height - sinks, z);
        return new GroundVertex(place, normal, new Color(Look.GetGround(_land.Region.Kind, place, normal, 0.5f), 0.9f));
    }

    private GroundVertex GetWater(float x, float z)
    {
        var depth = -_land.GetHeight(new Vector2(x, z));
        var color = Color.Lerp(_look.Shallow, _look.Water, Noise.Smooth(depth / 26));
        return new GroundVertex(new Vector3(x, 0, z), Vector3.Up, new Color(color, Noise.Smooth(1 - (depth / 11))));
    }

    private GroundVertex GetCloud(float x, float z)
    {
        var (here, right, down) = (GetCloudHeight(x, z), GetCloudHeight(x + 18, z), GetCloudHeight(x, z + 18));
        var normal = Vector3.Normalize(new Vector3(here - right, 18, here - down));
        var tone = 0.72f + (0.28f * Noise.Smooth((here + 70) / 70));
        return new GroundVertex(new Vector3(x, here, z), normal, new Color(new Color(new Vector3(tone, tone * 0.95f, tone)), 1f));
    }

    private static float GetCloudHeight(float x, float z)
    {
        // stays under zero, which is the level that the ship keeps above
        var billow = 1 - MathF.Abs((Noise.Sum(new Vector2(x, z) / 330, 4) * 2) - 1);
        return -110 + (billow * billow * 108);
    }

    private (VertexBuffer Buffer, IndexBuffer Indexes) CreateSheet(float cell, float half, Func<float, float, GroundVertex> getVertex, Func<float, float, bool> isHole)
    {
        var cells = (int)(half * 2 / cell);
        var vertices = new GroundVertex[(cells + 1) * (cells + 1)];
        Parallel.For(0, cells + 1, row =>
        {
            for (var column = 0; column <= cells; column++)
            {
                vertices[(row * (cells + 1)) + column] = getVertex((column * cell) - half, (row * cell) - half);
            }
        });

        return (CreateBuffer(vertices), CreateIndexes(cells, cells, (column, row) =>
            isHole((column * cell) - half, (row * cell) - half) && isHole(((column + 1) * cell) - half, ((row + 1) * cell) - half)));
    }

    private VertexBuffer CreateBuffer(GroundVertex[] vertices)
    {
        var buffer = new VertexBuffer(_device, GroundVertex.Declaration, vertices.Length, BufferUsage.WriteOnly);
        buffer.SetData(vertices);
        return buffer;
    }

    private IndexBuffer CreateIndexes(int columns, int rows, Func<int, int, bool>? isHole)
    {
        var indexes = new List<int>(columns * rows * 6);
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                if (isHole?.Invoke(column, row) == true)
                {
                    continue;
                }

                var first = (row * (columns + 1)) + column;
                var under = first + columns + 1;
                indexes.AddRange([first, first + 1, under, first + 1, under + 1, under]);
            }
        }

        var buffer = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, indexes.Count, BufferUsage.WriteOnly);
        buffer.SetData(indexes.ToArray());
        return buffer;
    }
}
