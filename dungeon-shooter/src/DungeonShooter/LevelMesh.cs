using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace DungeonShooter;

/// <summary>
/// Builds one floor from the models of the dungeon pack, with the light of the torches stored in the vertices.
/// </summary>
public sealed class LevelMesh : IDisposable
{
    private const int BlockSize = 6;

    // makes the pieces overlap a little, because the background would show through the joints as thin black lines
    private const float Overlap = 1.012f;

    // stores half of the light, because a color stops at 1 and a torch gives more
    private const float LightRange = 2;

    // sinks the walls behind the line between two tiles, where the bodies stop
    private const float WallDepth = 0.4f;

    private static readonly string[] s_roomFloors =
        ["floor_tile_small", "floor_tile_small", "floor_tile_small", "floor_tile_small", "floor_tile_small_broken_A",
            "floor_tile_small_broken_B", "floor_tile_small_weeds_A"];

    private static readonly string[] s_corridorFloors = ["floor_dirt_small_A", "floor_dirt_small_B", "floor_dirt_small_C"];

    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly List<Block> _blocks = [];
    private readonly Func<string, GltfModel> _getModel;
    private readonly Level _level;
    private readonly Torches _torches;
    private readonly List<VertexPositionColorTexture> _vertices = [];
    private readonly List<int> _indices = [];
    private IReadOnlyList<Torch> _tileTorches = [];

    public LevelMesh(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Level level, Torches torches)
    {
        _device = device;
        _getModel = getModel;
        _level = level;
        _torches = torches;
        for (var x = 0; x < Level.Size; x += BlockSize)
        {
            for (var y = 0; y < Level.Size; y += BlockSize)
            {
                AddBlock(new Rectangle(x, y, BlockSize, BlockSize));
            }
        }

        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            TextureEnabled = true,
            DiffuseColor = new Vector3(LightRange),
            Texture = renderer.GetTexture(getModel("wall_half").Parts[0].Image),
            FogEnabled = true
        };
    }

    public void Draw(Matrix view, Matrix projection, Color fog, float fogStart, float fogEnd)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearWrap;
        (_effect.View, _effect.Projection) = (view, projection);
        (_effect.FogColor, _effect.FogStart, _effect.FogEnd) = (fog.ToVector3(), fogStart, fogEnd);
        var frustum = new BoundingFrustum(view * projection);
        foreach (var block in _blocks.Where(block => frustum.Intersects(block.Bounds)))
        {
            _device.SetVertexBuffer(block.Vertices);
            _device.Indices = block.Indices;
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, block.Indices.IndexCount / 3);
            }
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
        foreach (var block in _blocks)
        {
            block.Vertices.Dispose();
            block.Indices.Dispose();
        }
    }

    private static Matrix Place(Vector2 position, float height, float yaw, Vector3 scale)
    {
        return Matrix.CreateScale(scale) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(position.X, height, position.Y);
    }

    private void AddBlock(Rectangle area)
    {
        _vertices.Clear();
        _indices.Clear();
        for (var x = area.Left; x < area.Right; x++)
        {
            for (var y = area.Top; y < area.Bottom; y++)
            {
                var tile = new Point(x, y);
                if (!_level.IsWall(tile))
                {
                    AddTile(tile);
                }
            }
        }

        if (_indices.Count == 0)
        {
            return;
        }

        var vertices = new VertexBuffer(_device, typeof(VertexPositionColorTexture), _vertices.Count, BufferUsage.WriteOnly);
        vertices.SetData(_vertices.ToArray());
        var indices = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, _indices.Count, BufferUsage.WriteOnly);
        indices.SetData(_indices.ToArray());
        _blocks.Add(new Block(BoundingBox.CreateFromPoints(_vertices.Select(vertex => vertex.Position)), vertices, indices));
    }

    private void AddTile(Point tile)
    {
        _tileTorches = _torches.FindAround(tile);
        // varies the models from the position, so that a level always looks the same
        var variant = new Random((tile.X * 7919) + tile.Y);
        var center = Level.GetCenter(tile);
        var isRoom = _level.Rooms.Any(room => room.Contains(tile));
        var floors = isRoom ? s_roomFloors : s_corridorFloors;
        var floor = floors[variant.Next(floors.Length)];
        var turn = variant.Next(4) * MathHelper.PiOver2;
        Add(floor, Place(center, 0, turn, new Vector3(Overlap, 1, Overlap)));
        // lays a wider tile under the floor, which closes the holes at the foot of the walls
        Add("floor_tile_small", Place(center, -0.09f, 0, new Vector3(1.3f, 1, 1.3f)));

        // turns a floor upside down to make the ceiling
        var ceiling = Matrix.CreateScale(isRoom ? 0.5f : 1, 1, isRoom ? 0.5f : 1) * Matrix.CreateRotationX(MathHelper.Pi);
        Add(isRoom ? "floor_wood_large_dark" : "floor_tile_small", ceiling * Matrix.CreateTranslation(center.X, Level.Height, center.Y));
        Add("floor_tile_small", Matrix.CreateScale(1.3f, 1, 1.3f) * Matrix.CreateRotationX(MathHelper.Pi)
            * Matrix.CreateTranslation(center.X, Level.Height + 0.12f, center.Y));

        foreach (var side in Level.Sides.Where(side => _level.IsWall(tile - side)))
        {
            AddWall(tile, side, variant);
        }

        foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            // covers the corners, where two walls meet but no wall model reaches
            var corner = tile + new Point(x, y);
            if (_level.IsWall(corner) && _level.IsWall(tile + new Point(x, 0)) == _level.IsWall(tile + new Point(0, y)))
            {
                var position = center + (new Vector2(x, y) * ((Level.TileSize / 2) + WallDepth));
                Add("pillar", Place(position, 0, 0, new Vector3(0.75f, 1, 0.75f)));
            }
        }

        foreach (var torch in _torches.All.Where(torch => torch.Tile == tile))
        {
            Add("torch_mounted", Matrix.CreateRotationY(GetYaw(torch.Side)) * Matrix.CreateTranslation(torch.Foot));
        }
    }

    private void AddWall(Point tile, Point side, Random variant)
    {
        var wall = tile - side;
        if (wall == _level.Door.First || wall == _level.Door.Second)
        {
            return;
        }

        var yaw = GetYaw(side);
        var position = Level.GetCenter(tile) - (side.ToVector2() * ((Level.TileSize / 2) + WallDepth));
        // moves the model by half its length, because its origin is at one end
        Add("wall_half", Matrix.CreateTranslation(-1, 0, 0) * Place(position, 0, yaw, new Vector3(Overlap, 1, 1)));
        var hasTorch = _torches.All.Any(torch => torch.Tile == tile && torch.Side == side);
        if (!hasTorch && variant.Next(7) == 0 && _level.Rooms.Any(room => room.Contains(tile)))
        {
            Add("banner_red", Place(position, 0, yaw, new Vector3(0.9f)));
        }
    }

    private static float GetYaw(Point side)
    {
        return MathF.Atan2(side.X, side.Y);
    }

    private void Add(string name, Matrix world)
    {
        var model = _getModel(name);
        foreach (var part in model.Parts)
        {
            var matrix = model.RestMatrices[part.Node] * world;
            var normalMatrix = Matrix.Transpose(Matrix.Invert(matrix));
            var offset = _vertices.Count;
            foreach (var vertex in part.Vertices)
            {
                var position = Vector3.Transform(vertex.Position, matrix);
                var normal = Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, normalMatrix));
                var light = Torches.GetLight(position, normal, _tileTorches);
                _vertices.Add(new VertexPositionColorTexture(position, new Color(light / LightRange), vertex.TextureCoordinate));
            }

            _indices.AddRange(part.Indices.Select(index => index + offset));
        }
    }

    private sealed record Block(BoundingBox Bounds, VertexBuffer Vertices, IndexBuffer Indices);
}
