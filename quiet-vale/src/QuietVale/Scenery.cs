using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace QuietVale;

/// <summary>
/// Draws the ground, the grass and the models of the landscape. Everything stays on the video card.
/// </summary>
public sealed class Scenery : IDisposable
{
    public static readonly Vector3 SunDirection = Vector3.Normalize(new Vector3(-0.5f, -1, -0.35f));

    private const float Step = 1.25f;
    private const float Margin = 44;

    private static readonly Vector3[] s_flowers = [new(0.78f, 0.7f, 0.42f), new(0.72f, 0.5f, 0.56f), new(0.7f, 0.72f, 0.78f)];

    private readonly GraphicsDevice _device;
    private readonly ModelRenderer _renderer;
    private readonly Func<string, GltfModel> _getModel;
    private readonly BasicEffect _groundEffect;
    private readonly BasicEffect _propEffect;
    private readonly VertexBuffer _ground;
    private readonly IndexBuffer _groundIndices;
    private readonly VertexBuffer _grass;
    private readonly Dictionary<string, Piece> _pieces = [];
    private readonly List<(Prop Prop, Matrix World, Vector3 Center, float Radius)> _props = [];
    private readonly Dictionary<Prop, float> _strengths = [];
    private readonly List<(Prop Prop, Matrix World, float Strength)> _faded = [];

    public Scenery(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Valley valley)
    {
        _device = device;
        _renderer = renderer;
        _getModel = getModel;
        _groundEffect = new BasicEffect(device) { VertexColorEnabled = true, FogEnabled = true };
        _propEffect = new BasicEffect(device) { TextureEnabled = true, LightingEnabled = true, SpecularColor = Vector3.Zero, FogEnabled = true };
        _propEffect.DirectionalLight0.Enabled = true;
        _propEffect.DirectionalLight0.Direction = SunDirection;
        (_ground, _groundIndices) = CreateGround(valley);
        _grass = CreateGrass(valley);
        foreach (var prop in valley.Props)
        {
            var piece = GetPiece(prop.Model);
            var height = prop.Lift == Valley.WaterLevel ? Valley.WaterLevel : Valley.GetHeight(prop.Position) - (prop.Model.Contains("mountain") ? prop.Lift : -prop.Lift);
            var place = new Vector3(prop.Position.X, height, prop.Position.Y);
            _props.Add((prop, Matrix.CreateScale(prop.Scale) * Matrix.CreateRotationY(prop.Turn) * Matrix.CreateTranslation(place),
                place + (Vector3.Up * piece.Height * prop.Scale / 2), piece.Reach * prop.Scale));
        }
    }

    public void Draw(Matrix view, Matrix projection, Look look, Vector3 camera, Vector3 hero, float elapsed)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        foreach (var effect in new[] { _groundEffect, _propEffect })
        {
            effect.View = view;
            effect.Projection = projection;
            effect.FogColor = look.Horizon;
            effect.FogStart = look.FogStart;
            effect.FogEnd = look.FogEnd;
        }

        _groundEffect.World = Matrix.Identity;
        _groundEffect.DiffuseColor = look.Ground;
        foreach (var pass in _groundEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.SetVertexBuffer(_ground);
            _device.Indices = _groundIndices;
            _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, _groundIndices.IndexCount / 3);
            _device.SetVertexBuffer(_grass);
            _device.DrawPrimitives(PrimitiveType.TriangleList, 0, _grass.VertexCount / 3);
        }

        _propEffect.AmbientLightColor = look.Ambient;
        _propEffect.DirectionalLight0.DiffuseColor = look.Sun;
        var frustum = new BoundingFrustum(view * projection);
        _faded.Clear();
        foreach (var (prop, world, center, radius) in _props)
        {
            if (Vector3.Distance(center, camera) - radius > look.FogEnd || !frustum.Intersects(new BoundingSphere(center, radius)))
            {
                continue;
            }

            var strength = GetStrength(prop, world.Translation.Y, center, radius, camera, hero, elapsed);
            if (strength > 0.98f)
            {
                DrawPiece(GetPiece(prop.Model), world, 1);
            }
            else
            {
                _faded.Add((prop, world, strength));
            }
        }

    }

    /// <summary>
    /// Draws what stands before the hero. It comes after the actors, because it would hide them, even when it lets them be seen.
    /// </summary>
    public void DrawFaded(Vector3 camera)
    {
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        foreach (var (prop, world, strength) in _faded.OrderByDescending(entry => Vector3.Distance(entry.World.Translation, camera)))
        {
            DrawPiece(GetPiece(prop.Model), world, strength);
        }

        _device.BlendState = BlendState.Opaque;
    }

    public void DrawModel(string model, Matrix world)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        DrawPiece(GetPiece(model), world, 1);
    }

    public void Dispose()
    {
        _groundEffect.Dispose();
        _propEffect.Dispose();
        _ground.Dispose();
        _groundIndices.Dispose();
        _grass.Dispose();
        foreach (var part in _pieces.Values.SelectMany(piece => piece.Parts))
        {
            part.Vertices.Dispose();
        }
    }

    /// <summary>
    /// Gets the color of the ground, for the ground itself and for the map.
    /// </summary>
    public static Color GetGroundColor(Vector2 place)
    {
        var height = Valley.GetHeight(place);
        var noise = Valley.Noise(place / 5);
        var meadow = Vector3.Lerp(new Vector3(0.36f, 0.47f, 0.24f), new Vector3(0.45f, 0.53f, 0.28f), noise);
        var leaves = Vector3.Lerp(new Vector3(0.5f, 0.38f, 0.2f), new Vector3(0.6f, 0.45f, 0.22f), noise);
        var ashes = Vector3.Lerp(new Vector3(0.33f, 0.34f, 0.31f), new Vector3(0.4f, 0.39f, 0.35f), noise);
        var color = Vector3.Lerp(meadow, leaves, Valley.Smooth((-place.Y - 8) / 16) * (1 - (0.4f * Valley.Noise(place / 11))));
        color = Vector3.Lerp(color, ashes, Valley.Smooth((Valley.RidgeY + 5 - place.Y) / 10));
        var square = 1 - Valley.Smooth((Vector2.Distance(place, Valley.Well) - 5.5f) / 3);
        var path = MathF.Max(square, 1 - Valley.Smooth((Valley.GetPathDistance(place) - 1.1f) / 1.3f));
        color = Vector3.Lerp(color, new Vector3(0.6f, 0.51f, 0.38f) * (0.9f + (0.15f * noise)), path * 0.85f);
        color = Vector3.Lerp(color, new Vector3(0.62f, 0.56f, 0.42f), 1 - Valley.Smooth((height - Valley.WaterLevel - 0.15f) / 0.9f));
        // shows the bare rock where it is steep
        return new Color(Vector3.Lerp(color, new Vector3(0.45f, 0.43f, 0.42f), Valley.Smooth((height - 7.5f) / 5)));
    }

    private static float GetLight(Vector2 place)
    {
        const float reach = 0.8f;
        var normal = Vector3.Normalize(new Vector3(
            Valley.GetHeight(place - new Vector2(reach, 0)) - Valley.GetHeight(place + new Vector2(reach, 0)), 2 * reach,
            Valley.GetHeight(place - new Vector2(0, reach)) - Valley.GetHeight(place + new Vector2(0, reach))));
        return 0.56f + (0.56f * MathF.Max(0, Vector3.Dot(normal, -SunDirection)));
    }

    private (VertexBuffer Vertices, IndexBuffer Indices) CreateGround(Valley valley)
    {
        var columns = (int)(((2 * (Valley.HalfWidth + Margin)) / Step) + 1);
        var rows = (int)(((Valley.South - Valley.North + (2 * Margin)) / Step) + 1);
        var vertices = new VertexPositionColor[columns * rows];
        var shades = new float[vertices.Length];
        Array.Fill(shades, 1);
        foreach (var prop in valley.Props.Where(prop => prop.Solid > 0))
        {
            // darkens the ground under the trees and the houses, away from the sun
            var radius = prop.Model.Contains("tree") ? 2.5f * prop.Scale * (prop.Model.Contains("medieval") ? 0.2f : 0.7f) : prop.Solid + 1.1f;
            var center = prop.Position + new Vector2(-0.35f, -0.25f);
            var first = ToCell(center - new Vector2(radius));
            var last = ToCell(center + new Vector2(radius));
            for (var x = Math.Max(0, first.X); x <= Math.Min(columns - 1, last.X + 1); x++)
            {
                for (var y = Math.Max(0, first.Y); y <= Math.Min(rows - 1, last.Y + 1); y++)
                {
                    var distance = Vector2.Distance(ToPlace(x, y), center) / radius;
                    shades[(y * columns) + x] = MathF.Min(shades[(y * columns) + x], 0.62f + (0.38f * Valley.Smooth((distance - 0.35f) / 0.65f)));
                }
            }
        }

        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < columns; x++)
            {
                var place = ToPlace(x, y);
                var index = (y * columns) + x;
                var color = GetGroundColor(place).ToVector3() * GetLight(place) * shades[index];
                vertices[index] = new VertexPositionColor(new Vector3(place.X, Valley.GetHeight(place), place.Y), new Color(color));
            }
        }

        var indices = new int[(columns - 1) * (rows - 1) * 6];
        var count = 0;
        for (var y = 0; y < rows - 1; y++)
        {
            for (var x = 0; x < columns - 1; x++)
            {
                var corner = (y * columns) + x;
                foreach (var shift in new[] { 0, 1, columns, 1, columns + 1, columns })
                {
                    indices[count++] = corner + shift;
                }
            }
        }

        var buffer = new VertexBuffer(_device, VertexPositionColor.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
        buffer.SetData(vertices);
        var indexBuffer = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, indices.Length, BufferUsage.WriteOnly);
        indexBuffer.SetData(indices);
        return (buffer, indexBuffer);

        static Point ToCell(Vector2 place)
        {
            return new Point((int)((place.X + Valley.HalfWidth + Margin) / Step), (int)((place.Y - Valley.North + Margin) / Step));
        }

        static Vector2 ToPlace(int x, int y)
        {
            return new Vector2((x * Step) - Valley.HalfWidth - Margin, (y * Step) + Valley.North - Margin);
        }
    }

    private VertexBuffer CreateGrass(Valley valley)
    {
        var random = new Random(5);
        var vertices = new List<VertexPositionColor>();
        for (var i = 0; i < 26000; i++)
        {
            var place = new Vector2(((random.NextSingle() * 2) - 1) * Valley.HalfWidth, Valley.North + (random.NextSingle() * (Valley.South - Valley.North)));
            if (Valley.GetPathDistance(place) < 2.2f || !valley.IsFree(place, 0.2f) || Vector2.Distance(place, Valley.Well) < 8
                || Valley.GetHeight(place) < Valley.WaterLevel + 0.7f || Valley.Noise(place / 7) < 0.35f)
            {
                continue;
            }

            var root = new Vector3(place.X, Valley.GetHeight(place) - 0.05f, place.Y);
            var color = GetGroundColor(place).ToVector3() * GetLight(place);
            var isFlower = place.Y > -10 && random.Next(9) == 0;
            var tip = isFlower ? s_flowers[(int)(Valley.Noise(place / 9) * 2.99f)] : color * 1.35f;
            for (var blade = 0; blade < 3; blade++)
            {
                var angle = random.NextSingle() * MathHelper.TwoPi;
                var side = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
                var foot = root + (new Vector3(random.NextSingle() - 0.5f, 0, random.NextSingle() - 0.5f) * 0.5f);
                vertices.Add(new VertexPositionColor(foot - (side * 0.07f), new Color(color * 0.95f)));
                vertices.Add(new VertexPositionColor(foot + (side * 0.07f), new Color(color * 0.95f)));
                vertices.Add(new VertexPositionColor(foot + new Vector3(side.Z * 0.12f, 0.28f + (0.25f * random.NextSingle()), side.X * 0.12f), new Color(tip)));
            }
        }

        var buffer = new VertexBuffer(_device, VertexPositionColor.VertexDeclaration, vertices.Count, BufferUsage.WriteOnly);
        buffer.SetData(vertices.ToArray());
        return buffer;
    }

    /// <summary>
    /// Gets how solid a model is drawn. The ones between the camera and the hero fade.
    /// </summary>
    private float GetStrength(Prop prop, float bottom, Vector3 center, float radius, Vector3 camera, Vector3 hero, float elapsed)
    {
        var way = new Vector2(hero.X - camera.X, hero.Z - camera.Z);
        var place = new Vector2(center.X - camera.X, center.Z - camera.Z);
        var known = _strengths.GetValueOrDefault(prop, 1);
        if (place.Length() > way.Length() + radius + 1 && known > 0.98f)
        {
            return 1;
        }

        // compares with a column as high as the model, because a ball would miss the top and the foot of a tree
        var amount = MathHelper.Clamp(Vector2.Dot(place, way) / MathF.Max(0.01f, way.LengthSquared()), 0, 0.95f);
        var top = (2 * center.Y) - bottom + 0.4f;
        var gap = camera.Y + ((hero.Y - camera.Y) * amount) < top ? Vector2.Distance(way * amount, place) : float.MaxValue;
        // also hides what the camera touches, even when it is small
        var isTouched = camera.Y < top && place.Length() < (radius * 0.9f) + 0.5f;
        var target = isTouched ? 0.04f : gap < radius * 0.75f && radius > 0.9f ? 0.2f : 1;
        var strength = MathHelper.Lerp(known, target, 1 - MathF.Exp(-9 * elapsed));
        _strengths[prop] = strength;
        return strength;
    }

    private void DrawPiece(Piece piece, Matrix world, float strength)
    {
        _propEffect.World = world;
        _propEffect.Alpha = strength;
        foreach (var part in piece.Parts)
        {
            _propEffect.Texture = part.Texture;
            _propEffect.DiffuseColor = part.Color;
            _device.SetVertexBuffer(part.Vertices);
            foreach (var pass in _propEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.SamplerStates[0] = SamplerState.LinearWrap;
                _device.DrawPrimitives(PrimitiveType.TriangleList, 0, part.Vertices.VertexCount / 3);
            }
        }
    }

    private Piece GetPiece(string name)
    {
        if (_pieces.TryGetValue(name, out var known))
        {
            return known;
        }

        var model = _getModel(name);
        var parts = new List<(Texture2D, Vector3, VertexBuffer)>();
        var (reach, height) = (0f, 0f);
        foreach (var part in model.Parts)
        {
            var place = model.RestMatrices[part.Node];
            var vertices = part.Indices.Select(index =>
            {
                var vertex = part.Vertices[index];
                return new VertexPositionNormalTexture(
                    Vector3.Transform(vertex.Position, place), Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, place)), vertex.TextureCoordinate);
            }).ToArray();
            height = MathF.Max(height, vertices.Max(vertex => vertex.Position.Y));
            reach = MathF.Max(reach, vertices.Max(vertex => new Vector2(vertex.Position.X, vertex.Position.Z).Length()));
            var buffer = new VertexBuffer(_device, VertexPositionNormalTexture.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
            buffer.SetData(vertices);
            parts.Add((_renderer.GetTexture(part.Image), part.Emissive == Vector3.Zero ? part.Color : Vector3.One, buffer));
        }

        return _pieces[name] = new Piece([.. parts.Select(part => (part.Item1, part.Item2, part.Item3))], MathF.Max(reach, height / 2), height);
    }

    private sealed record Piece(IReadOnlyList<(Texture2D Texture, Vector3 Color, VertexBuffer Vertices)> Parts, float Reach, float Height);
}
