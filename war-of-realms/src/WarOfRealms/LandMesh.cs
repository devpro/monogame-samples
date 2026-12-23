using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace WarOfRealms;

/// <summary>
/// Keeps the ground, the trees and the mountains of each region on the video card, so that the whole map costs a few draw calls.
/// </summary>
public sealed class LandMesh : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly List<(int Region, Texture2D Texture, VertexBuffer Vertices)> _parts = [];

    public LandMesh(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Board board)
    {
        _device = device;
        _effect = new BasicEffect(device) { TextureEnabled = true, LightingEnabled = true, SpecularColor = Vector3.Zero, AmbientLightColor = MapView.Ambient };
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight0.DiffuseColor = MapView.Sun;
        _effect.DirectionalLight0.Direction = Vector3.Normalize(MapView.SunDirection);
        foreach (var region in board.Regions)
        {
            var vertices = new Dictionary<Texture2D, List<VertexPositionNormalTexture>>();
            foreach (var hex in Board.GetHexes().Where(hex => board.GetRegion(hex) == region.Index))
            {
                foreach (var (name, place) in GetPieces(board, region, hex))
                {
                    Add(vertices, renderer, getModel(name), place);
                }
            }

            foreach (var (texture, list) in vertices)
            {
                var buffer = new VertexBuffer(device, VertexPositionNormalTexture.VertexDeclaration, list.Count, BufferUsage.WriteOnly);
                buffer.SetData(list.ToArray());
                _parts.Add((region.Index, texture, buffer));
            }
        }
    }

    public void Draw(Matrix view, Matrix projection, Func<int, Vector3> getTint, Func<int, Texture2D, Texture2D> getTexture)
    {
        _effect.View = view;
        _effect.Projection = projection;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        foreach (var (region, texture, vertices) in _parts)
        {
            _effect.Texture = getTexture(region, texture);
            _effect.DiffuseColor = getTint(region);
            _device.SetVertexBuffer(vertices);
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.SamplerStates[0] = SamplerState.LinearClamp;
                _device.DrawPrimitives(PrimitiveType.TriangleList, 0, vertices.VertexCount / 3);
            }
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
        foreach (var part in _parts)
        {
            part.Vertices.Dispose();
        }
    }

    private static IEnumerable<(string Name, Matrix Place)> GetPieces(Board board, Region region, Point hex)
    {
        // varies the models from the position, so that the map always looks the same
        var random = new Random((hex.X * 7919) + hex.Y);
        var position = Board.GetPosition(hex);
        var center = Matrix.CreateTranslation(position.X, 0, position.Y);
        yield return ("medieval/hex_grass.gltf", center);

        // leaves room for the town, the building, the army and the company
        if (hex == region.Center || MapView.UsedSides.Any(side => Board.GetNeighbor(region.Center, side) == hex))
        {
            yield break;
        }

        var turn = Matrix.CreateRotationY(random.Next(6) * MathHelper.Pi / 3) * center;
        var isDark = region.Home == RealmKind.Hollow;
        switch (board.GetGround(hex))
        {
            case Ground.Mountain:
                yield return ($"medieval/mountain_{"ABC"[random.Next(3)]}.gltf", turn);
                break;
            case Ground.Hill:
                yield return (isDark || random.Next(3) > 0 ? $"medieval/hills_{"ABC"[random.Next(3)]}.gltf" : "medieval/hills_A_trees.gltf", turn);
                break;
            case Ground.Forest when isDark:
                for (var i = 0; i < 4; i++)
                {
                    var angle = (i * MathHelper.PiOver2) + random.NextSingle();
                    yield return (i % 2 == 0 ? "halloween/tree_dead_large.gltf" : "halloween/tree_dead_medium.gltf",
                        Matrix.CreateScale(0.24f + (0.08f * random.NextSingle())) * Matrix.CreateRotationY(random.NextSingle() * MathHelper.TwoPi)
                        * Matrix.CreateTranslation(MathF.Cos(angle) * 0.55f, 0, MathF.Sin(angle) * 0.55f) * center);
                }

                break;
            case Ground.Forest:
                yield return ($"medieval/trees_{"AB"[random.Next(2)]}_{(random.Next(3) == 0 ? "small" : "medium")}.gltf", turn);
                break;
            case Ground.Plain when isDark && random.Next(3) == 0:
                for (var i = 0; i < 3; i++)
                {
                    yield return (i == 1 ? "halloween/grave_A.gltf" : "halloween/gravestone.gltf",
                        Matrix.CreateScale(0.26f) * Matrix.CreateTranslation((i - 1) * 0.55f, 0, (random.NextSingle() - 0.5f) * 0.5f) * center);
                }

                break;
            case Ground.Plain when !isDark && random.Next(5) == 0:
                yield return ("medieval/building_grain.gltf", turn);
                break;
            case Ground.Plain when random.Next(4) == 0:
                yield return ("medieval/rock_single_E.gltf", turn);
                break;
        }
    }

    private static void Add(Dictionary<Texture2D, List<VertexPositionNormalTexture>> vertices, ModelRenderer renderer, GltfModel model, Matrix place)
    {
        foreach (var part in model.Parts)
        {
            var texture = renderer.GetTexture(part.Image);
            if (!vertices.TryGetValue(texture, out var list))
            {
                vertices[texture] = list = [];
            }

            var world = model.RestMatrices[part.Node] * place;
            foreach (var index in part.Indices)
            {
                var vertex = part.Vertices[index];
                list.Add(new VertexPositionNormalTexture(Vector3.Transform(vertex.Position, world),
                    Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, world)), vertex.TextureCoordinate));
            }
        }
    }
}
