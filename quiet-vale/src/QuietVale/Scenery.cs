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

    private static readonly Vector3 s_cold = new(0.3f, 0.36f, 0.5f);

    // keeps the snow away from what gives light, or what the player looks for
    private static readonly string[] s_bare = ["shrine", "chest", "lantern", "candle", "resource_lumber"];

    private readonly GraphicsDevice _device;
    private readonly ModelRenderer _renderer;
    private readonly Func<string, GltfModel> _getModel;
    private readonly BasicEffect _groundEffect;
    private readonly BasicEffect _propEffect;
    private readonly VertexBuffer _ground;
    private readonly IndexBuffer _groundIndices;
    private readonly VertexBuffer _grass;
    private readonly Dictionary<string, Piece> _pieces = [];
    private readonly List<Texture2D> _paints = [];
    private readonly bool _isSnowy;
    private Texture2D? _snow;
    private Texture2D? _white;
    private readonly List<(Prop Prop, Matrix World, Vector3 Center, float Radius)> _props = [];
    private readonly Dictionary<Prop, float> _strengths = [];
    private readonly List<(Prop Prop, Matrix World, float Strength)> _faded = [];

    public Scenery(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Land land)
    {
        _device = device;
        _renderer = renderer;
        _getModel = getModel;
        _isSnowy = land.IsSnowy;
        _groundEffect = new BasicEffect(device) { VertexColorEnabled = true, FogEnabled = true };
        _propEffect = new BasicEffect(device) { TextureEnabled = true, LightingEnabled = true, SpecularColor = Vector3.Zero, FogEnabled = true };
        _propEffect.DirectionalLight0.Enabled = true;
        _propEffect.DirectionalLight0.Direction = SunDirection;
        (_ground, _groundIndices) = CreateGround(land);
        _grass = CreateGrass(land);
        foreach (var prop in land.Props)
        {
            var piece = GetPiece(prop.Model);
            var height = prop.Lift == Land.WaterLevel ? Land.WaterLevel : land.GetHeight(prop.Position) - (prop.Model.Contains("mountain") ? prop.Lift : -prop.Lift);
            var place = new Vector3(prop.Position.X, height, prop.Position.Y);
            _props.Add((prop, Matrix.CreateScale(prop.Scale) * Matrix.CreateRotationY(prop.Turn) * Matrix.CreateTranslation(place),
                place + (Vector3.Up * piece.Height * prop.Scale / 2), piece.Reach * prop.Scale));
        }
    }

    /// <summary>
    /// Gets or sets what tells if a model is a lamp that does not burn.
    /// </summary>
    public Func<Prop, bool>? IsDim { get; set; }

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
                DrawPiece(GetPiece(prop.Model), world, 1, IsDim?.Invoke(prop) == true);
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
            DrawPiece(GetPiece(prop.Model), world, strength, IsDim?.Invoke(prop) == true);
        }

        _device.BlendState = BlendState.Opaque;
    }

    public void DrawModel(string model, Matrix world, bool isDim = false)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        DrawPiece(GetPiece(model), world, 1, isDim);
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

        foreach (var paint in _paints)
        {
            paint.Dispose();
        }
    }

    private static float GetLight(Land land, Vector2 place)
    {
        const float reach = 0.8f;
        var normal = Vector3.Normalize(new Vector3(
            land.GetHeight(place - new Vector2(reach, 0)) - land.GetHeight(place + new Vector2(reach, 0)), 2 * reach,
            land.GetHeight(place - new Vector2(0, reach)) - land.GetHeight(place + new Vector2(0, reach))));
        return 0.56f + (0.56f * MathF.Max(0, Vector3.Dot(normal, -SunDirection)));
    }

    private (VertexBuffer Vertices, IndexBuffer Indices) CreateGround(Land land)
    {
        var columns = (int)(((2 * (Land.HalfWidth + Margin)) / Step) + 1);
        var rows = (int)(((Land.South - Land.North + (2 * Margin)) / Step) + 1);
        var vertices = new VertexPositionColor[columns * rows];
        var shades = new float[vertices.Length];
        Array.Fill(shades, 1);
        foreach (var prop in land.Props.Where(prop => prop.Solid > 0))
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
                    shades[(y * columns) + x] = MathF.Min(shades[(y * columns) + x], 0.62f + (0.38f * Land.Smooth((distance - 0.35f) / 0.65f)));
                }
            }
        }

        for (var y = 0; y < rows; y++)
        {
            for (var x = 0; x < columns; x++)
            {
                var place = ToPlace(x, y);
                var index = (y * columns) + x;
                var color = land.GetGroundColor(place).ToVector3() * GetLight(land, place) * shades[index];
                vertices[index] = new VertexPositionColor(new Vector3(place.X, land.GetHeight(place), place.Y), new Color(color));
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
            return new Point((int)((place.X + Land.HalfWidth + Margin) / Step), (int)((place.Y - Land.North + Margin) / Step));
        }

        static Vector2 ToPlace(int x, int y)
        {
            return new Vector2((x * Step) - Land.HalfWidth - Margin, (y * Step) + Land.North - Margin);
        }
    }

    private VertexBuffer CreateGrass(Land land)
    {
        var random = new Random(5);
        var vertices = new List<VertexPositionColor>();
        for (var i = 0; i < 26000; i++)
        {
            var place = new Vector2(((random.NextSingle() * 2) - 1) * Land.HalfWidth, Land.North + (random.NextSingle() * (Land.South - Land.North)));
            if (land.GetPathDistance(place) < 2.2f || !land.IsFree(place, 0.2f) || Vector2.Distance(place, land.Square) < 8
                || land.GetHeight(place) < Land.WaterLevel + 0.7f || Land.Noise(place / 7) < 0.35f)
            {
                continue;
            }

            var root = new Vector3(place.X, land.GetHeight(place) - 0.05f, place.Y);
            var color = land.GetGroundColor(place).ToVector3() * GetLight(land, place);
            var isFlower = place.Y > -10 && random.Next(9) == 0;
            if (land.HasWalls)
            {
                // grows no grass, because no sun comes down there
                break;
            }

            if (land.IsRainy && place.Y < 72)
            {
                // keeps the stones of the quays bare
                continue;
            }

            if (land.IsSnowy && (land.IsIce(place) || random.Next(5) != 0))
            {
                // lets only a few dry blades through the snow
                continue;
            }

            var tip = land.IsSnowy ? new Vector3(0.5f, 0.46f, 0.4f) : isFlower ? s_flowers[(int)(Land.Noise(place / 9) * 2.99f)] : color * 1.35f;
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

        if (vertices.Count == 0)
        {
            // keeps one flat triangle, because the video card refuses an empty list
            vertices.AddRange([default, default, default]);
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

    private void DrawPiece(Piece piece, Matrix world, float strength, bool isDim = false)
    {
        _propEffect.World = world;
        _propEffect.Alpha = strength;
        _propEffect.EmissiveColor = piece.Light;
        foreach (var part in piece.Parts)
        {
            _propEffect.Texture = part.Texture;
            _propEffect.DiffuseColor = isDim ? part.Color * s_cold : part.Color;
            _device.SetVertexBuffer(part.Vertices);
            foreach (var pass in _propEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.SamplerStates[0] = SamplerState.LinearWrap;
                _device.DrawPrimitives(PrimitiveType.TriangleList, 0, part.Vertices.VertexCount / 3);
            }
        }
    }

    /// <summary>
    /// Gets the color of a crystal, or nothing for the other models.
    /// </summary>
    public static Vector3? FindCrystal(string name)
    {
        var index = Array.FindIndex(Tunes.Names, note => name == $"crystal/{note}");
        return index >= 0 ? Tunes.Colors[index] : name switch
        {
            "crystal/teal" => new Vector3(0.3f, 0.78f, 0.72f),
            "crystal/sky" => new Vector3(0.4f, 0.64f, 0.92f),
            "crystal/lilac" => new Vector3(0.64f, 0.5f, 0.9f),
            "crystal/pale" => new Vector3(0.84f, 0.86f, 0.94f),
            _ => null
        };
    }

    /// <summary>
    /// Grows a crystal with a few sides that lean outward. The code makes it, because no pack has one that gives light.
    /// </summary>
    private Piece CreateCrystal(Vector3 color)
    {
        var vertices = new List<VertexPositionNormalTexture>();
        foreach (var (x, z, height, width, lean) in new[]
        {
            (0f, 0f, 2.5f, 0.36f, 0.06f), (0.42f, 0.16f, 1.5f, 0.24f, 0.34f), (-0.36f, 0.26f, 1.2f, 0.22f, 0.36f),
            (-0.12f, -0.42f, 1.7f, 0.25f, 0.3f), (0.3f, -0.36f, 0.8f, 0.17f, 0.5f)
        })
        {
            var way = new Vector3(x, 0, z);
            var side = way.LengthSquared() > 0 ? Vector3.Normalize(way) : Vector3.UnitX;
            var axis = Vector3.Normalize(Vector3.Up + (side * lean));
            var right = Vector3.Normalize(Vector3.Cross(axis, new Vector3(0.3f, 0, 1)));
            var front = Vector3.Cross(right, axis);
            var foot = way - (axis * 0.3f);
            for (var i = 0; i < 6; i++)
            {
                var (a, b) = (GetSide(i), GetSide(i + 1));
                var (low, high) = (foot, foot + (axis * height * 0.74f));
                var top = foot + (axis * height);
                AddFace(low + (a * 0.8f), low + (b * 0.8f), high + b, axis, foot);
                AddFace(low + (a * 0.8f), high + b, high + a, axis, foot);
                AddFace(high + a, high + b, top, axis, foot);
            }

            Vector3 GetSide(int index)
            {
                var angle = index * MathHelper.TwoPi / 6;
                return ((right * MathF.Cos(angle)) + (front * MathF.Sin(angle))) * width;
            }
        }

        var buffer = new VertexBuffer(_device, VertexPositionNormalTexture.VertexDeclaration, vertices.Count, BufferUsage.WriteOnly);
        buffer.SetData(vertices.ToArray());
        return new Piece([(GetSnow(), color, buffer)], 1.1f, 2.4f, color * 0.34f);

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 axis, Vector3 foot)
        {
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            var middle = ((a + b + c) / 3) - foot;
            normal *= Vector3.Dot(normal, middle - (axis * Vector3.Dot(middle, axis))) < 0 ? -1 : 1;
            foreach (var corner in new[] { a, b, c })
            {
                vertices.Add(new VertexPositionNormalTexture(corner, normal, Vector2.Zero));
            }
        }
    }

    private Piece GetPiece(string name)
    {
        if (_pieces.TryGetValue(name, out var known))
        {
            return known;
        }

        if (FindCrystal(name) is { } light)
        {
            return _pieces[name] = CreateCrystal(light);
        }

        var parts = new List<(Texture2D, Vector3, VertexBuffer)>();
        var (reach, height) = (0f, 0f);
        if (Craft.IsCraft(name))
        {
            foreach (var (color, vertices) in Craft.Build(name))
            {
                height = MathF.Max(height, vertices.Max(vertex => vertex.Position.Y));
                reach = MathF.Max(reach, vertices.Max(vertex => new Vector2(vertex.Position.X, vertex.Position.Z).Length()));
                AddPart(GetWhite(), color, vertices);
            }

            return _pieces[name] = new Piece([.. parts.Select(part => (part.Item1, part.Item2, part.Item3))], MathF.Max(reach, height / 2), height);
        }

        var model = _getModel(name);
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
            var texture = _renderer.GetTexture(part.Image);
            var color = part.Emissive == Vector3.Zero ? part.Color : Vector3.One;
            if (!_isSnowy || s_bare.Any(name.Contains))
            {
                AddPart(texture, color, vertices);
                continue;
            }

            // puts the snow on each side that looks up, which needs no other model
            var isPine = name.Contains("tree_pine");
            var sides = vertices.Chunk(3).ToLookup(side => side.Average(vertex => vertex.Normal.Y) > (isPine ? 0.3f : 0.5f));
            if (isPine)
            {
                texture = Paint.Apply(_device, texture, new Vector3(0.5f, 0.68f, 0.72f), 0.12f);
                _paints.Add(texture);
            }

            AddPart(texture, color, [.. sides[false].SelectMany(side => side)]);
            AddPart(GetSnow(), Vector3.One, [.. sides[true].SelectMany(side => side)]);
        }

        return _pieces[name] = new Piece([.. parts.Select(part => (part.Item1, part.Item2, part.Item3))], MathF.Max(reach, height / 2), height);

        void AddPart(Texture2D texture, Vector3 color, VertexPositionNormalTexture[] vertices)
        {
            if (vertices.Length == 0)
            {
                return;
            }

            var buffer = new VertexBuffer(_device, VertexPositionNormalTexture.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
            buffer.SetData(vertices);
            parts.Add((texture, color, buffer));
        }
    }

    private Texture2D GetSnow()
    {
        if (_snow is null)
        {
            _snow = new Texture2D(_device, 1, 1);
            _snow.SetData([new Color(204, 214, 232)]);
            _paints.Add(_snow);
        }

        return _snow;
    }

    private Texture2D GetWhite()
    {
        if (_white is null)
        {
            _white = new Texture2D(_device, 1, 1);
            _white.SetData([Color.White]);
            _paints.Add(_white);
        }

        return _white;
    }

    private sealed record Piece(IReadOnlyList<(Texture2D Texture, Vector3 Color, VertexBuffer Vertices)> Parts, float Reach, float Height, Vector3 Light = default);
}
