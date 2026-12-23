using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace Rogue3D;

/// <summary>
/// Builds one level from the models of the dungeon pack, with the light of the torches stored in the vertices.
/// </summary>
public sealed class LevelMesh : IDisposable
{
    // turns the 2 units of a small floor tile into one tile
    private const float Scale = 0.5f;

    // makes the pieces overlap a little, because the background would show through the joints as thin black lines
    private const float JointScale = Scale * 1.01f;
    private const float BaseScale = Scale * 1.2f;
    private const float BaseDepth = -0.045f;
    private const float WallHeight = 0.4f;
    private const float LowWallHeight = 0.42f;
    private const float WallDepth = 0.25f;

    // stores half of the light, because a color stops at 1 and a torch gives more
    private const float LightRange = 2;

    private static readonly string[] s_plainFloors = ["floor_tile_small"];

    private static readonly string[] s_wornFloors =
        ["floor_tile_small_broken_A", "floor_tile_small_broken_B", "floor_tile_small_weeds_A", "floor_tile_small_weeds_B"];

    private static readonly string[] s_dirtFloors = ["floor_dirt_small_A", "floor_dirt_small_B", "floor_dirt_small_C", "floor_dirt_small_D"];

    private readonly GraphicsDevice _device;
    private readonly DualTextureEffect _effect;
    private readonly Texture2D _visibility;
    private readonly Color[] _visibilityPixels = new Color[Dungeon.Width * Dungeon.Height];
    private readonly VertexBuffer _vertexBuffer;
    private readonly IndexBuffer _indexBuffer;
    private readonly List<TileRange> _ranges = [];
    private readonly List<LevelVertex> _vertices = [];
    private readonly List<ushort> _indices = [];
    private readonly Func<string, GltfModel> _getModel;
    private readonly Dungeon _dungeon;
    private readonly Torches _torches;
    private IReadOnlyList<Point> _tileTorches = [];
    private int _firstVertex;

    public LevelMesh(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Dungeon dungeon, Torches torches, bool isLast)
    {
        _device = device;
        _getModel = getModel;
        _dungeon = dungeon;
        _torches = torches;
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                AddTile(new Point(x, y), isLast);
            }
        }

        _vertexBuffer = new VertexBuffer(device, typeof(LevelVertex), _vertices.Count, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(_vertices.ToArray());
        _indexBuffer = new IndexBuffer(device, IndexElementSize.SixteenBits, _indices.Count, BufferUsage.WriteOnly);
        _indexBuffer.SetData(_indices.ToArray());
        _visibility = new Texture2D(device, Dungeon.Width, Dungeon.Height);
        _effect = new DualTextureEffect(device)
        {
            VertexColorEnabled = true,
            // gives back the halves of the light and of the visibility, as the effect itself doubles the color once
            DiffuseColor = new Vector3(LightRange * LightRange / 2),
            Texture = renderer.GetTexture(getModel("wall_half").Parts[0].Image),
            Texture2 = _visibility
        };
    }

    /// <summary>
    /// Draws the tiles that have some brightness. A texture holds it, so that it changes smoothly between two tiles.
    /// </summary>
    public void Draw(Matrix view, Matrix projection, float[,] brightness)
    {
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                _visibilityPixels[(y * Dungeon.Width) + x] = new Color(new Vector3(GetVisibility(brightness, x, y) / LightRange));
            }
        }

        // frees the texture first, because the device refuses to change one that it still uses
        _device.Textures[1] = null;
        _visibility.SetData(_visibilityPixels);
        _device.SamplerStates[1] = SamplerState.LinearClamp;
        _effect.View = view;
        _effect.Projection = projection;
        _device.SetVertexBuffer(_vertexBuffer);
        _device.Indices = _indexBuffer;
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            foreach (var range in _ranges.Where(range => brightness[range.Tile.X, range.Tile.Y] > 0.01f))
            {
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, range.FirstVertex, range.FirstIndex, range.Triangles);
            }
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
        _visibility.Dispose();
        _vertexBuffer.Dispose();
        _indexBuffer.Dispose();
    }

    private static float GetVisibility(float[,] brightness, int x, int y)
    {
        // takes the light of the tiles around an unknown one, because its darkness would spread over the walls
        return brightness[x, y] > 0.01f
            ? brightness[x, y]
            : Enumerable.Range(-1, 3).SelectMany(i => Enumerable.Range(-1, 3).Select(j => new Point(x + i, y + j)))
                .Where(Dungeon.Contains).Max(tile => brightness[tile.X, tile.Y]);
    }

    private static Matrix Place(float x, float y, float z, float yaw, Vector3 scale)
    {
        return Matrix.CreateScale(scale) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(x, y, z);
    }

    private void AddTile(Point tile, bool isLast)
    {
        _firstVertex = _vertices.Count;
        var firstIndex = _indices.Count;
        // varies the models from the position, so that a level always looks the same
        var variant = new Random((tile.X * 7919) + tile.Y);
        if (_dungeon[tile] == Tile.Wall)
        {
            AddWalls(tile);
        }
        else
        {
            _tileTorches = _torches.FindAround(tile);
            if (_dungeon[tile] == Tile.Stairs)
            {
                AddExit(tile, isLast);
            }
            else
            {
                AddFloor(tile, variant);
                AddDecoration(tile, variant);
            }
        }

        if (_indices.Count > firstIndex)
        {
            _ranges.Add(new TileRange(tile, _firstVertex, firstIndex, (_indices.Count - firstIndex) / 3));
        }
    }

    private void AddFloor(Point tile, Random variant)
    {
        var isRoom = _dungeon.Rooms.Any(room => room.Contains(tile));
        var models = !isRoom ? s_dirtFloors : variant.Next(5) == 0 ? s_wornFloors : s_plainFloors;
        var turn = variant.Next(4) * MathHelper.PiOver2;
        Add(models[variant.Next(models.Length)], Place(tile.X, 0, tile.Y, turn, new Vector3(JointScale, Scale, JointScale)));
        AddBase(tile);
    }

    /// <summary>
    /// Lays a wider tile under the floor, which closes the holes at the foot of the walls.
    /// </summary>
    private void AddBase(Point tile)
    {
        // leaves the hole of the stairs open
        if (Directions.All.All(side => _dungeon[tile + side] != Tile.Stairs))
        {
            Add("floor_tile_small", Place(tile.X, BaseDepth, tile.Y, 0, new Vector3(BaseScale, Scale, BaseScale)));
        }
    }

    private void AddExit(Point tile, bool isLast)
    {
        if (isLast)
        {
            Add("floor_tile_small", Place(tile.X, 0, tile.Y, 0, new Vector3(Scale)));
            Add("chest_gold", Place(tile.X, 0.1f, tile.Y, 0, new Vector3(0.42f)));
            return;
        }

        // sinks the stairs under the floor, with the steps toward the camera
        Add("stairs", Place(tile.X, -5.1f * 0.25f, tile.Y - 0.5f, 0, new Vector3(0.2f, 0.25f, 0.25f)));
    }

    private void AddDecoration(Point tile, Random variant)
    {
        var hasWall = _dungeon[tile + Directions.Up] == Tile.Wall;
        if (_torches.Tiles.Contains(tile))
        {
            Add("torch_mounted", Place(tile.X, 0.75f, tile.Y - 0.5f, 0, new Vector3(0.55f)));
        }
        else if (hasWall && variant.Next(4) == 0)
        {
            Add("banner_thin_red", Place(tile.X, 0.1f, tile.Y - 0.68f, 0, new Vector3(0.45f, 0.36f, 0.45f)));
        }
        else if (hasWall && variant.Next(4) == 0)
        {
            Add("candle_triple", Place(tile.X - 0.35f, 0.02f, tile.Y - 0.35f, 0, new Vector3(0.4f)));
        }
    }

    private void AddWalls(Point tile)
    {
        foreach (var side in Directions.All)
        {
            var floor = tile + side;
            if (_dungeon[floor] == Tile.Wall)
            {
                continue;
            }

            _tileTorches = _torches.FindAround(floor);
            // keeps the walls in front of the camera low, because they would hide the hero
            var isLow = side == Directions.Up;
            var yaw = MathF.Atan2(side.X, side.Y);
            var center = new Vector3(tile.X + (side.X * WallDepth), 0, tile.Y + (side.Y * WallDepth));
            var scale = new Vector3(JointScale, isLow ? LowWallHeight : WallHeight, Scale);
            // moves the model by half its length, because its origin is at one end
            Add(isLow ? "barrier_half" : "wall_half", Matrix.CreateTranslation(-1, 0, 0) * Place(center.X, 0, center.Z, yaw, scale));
        }

        foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            AddCorner(tile, new Point(x, y));
        }
    }

    private void AddCorner(Point tile, Point corner)
    {
        var besideX = _dungeon[tile + new Point(corner.X, 0)] != Tile.Wall;
        var besideY = _dungeon[tile + new Point(0, corner.Y)] != Tile.Wall;
        var diagonal = tile + corner;
        // covers the angle of a room, where two walls meet but no wall model reaches
        var isInner = !besideX && !besideY && _dungeon[diagonal] != Tile.Wall;
        if (!isInner && !(besideX && besideY))
        {
            return;
        }

        _tileTorches = _torches.FindAround(isInner ? diagonal : tile + new Point(corner.X, 0));
        var height = corner.Y > 0 ? WallHeight * 1.04f : LowWallHeight * 0.3f;
        Add("pillar", Place(tile.X + (corner.X * WallDepth), 0, tile.Y + (corner.Y * WallDepth), 0, new Vector3(0.36f, height, 0.36f)));
    }

    private void Add(string name, Matrix world)
    {
        var model = _getModel(name);
        foreach (var part in model.Parts)
        {
            var matrix = model.RestMatrices[part.Node] * world;
            // turns the normals right although the walls are stretched
            var normalMatrix = Matrix.Transpose(Matrix.Invert(matrix));
            var offset = _vertices.Count - _firstVertex;
            foreach (var vertex in part.Vertices)
            {
                var position = Vector3.Transform(vertex.Position, matrix);
                var normal = Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, normalMatrix));
                var light = _torches.GetLight(position, normal, _tileTorches);
                _vertices.Add(new LevelVertex(
                    position, new Color(light / LightRange), vertex.TextureCoordinate,
                    new Vector2((position.X + 0.5f) / Dungeon.Width, (position.Z + 0.5f) / Dungeon.Height)));
            }

            foreach (var index in part.Indices)
            {
                _indices.Add(checked((ushort)(index + offset)));
            }
        }
    }

    private readonly record struct LevelVertex(
        Vector3 Position, Color Color, Vector2 TextureCoordinate, Vector2 VisibilityCoordinate) : IVertexType
    {
        private static readonly VertexDeclaration s_declaration = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));

        VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
    }

    private readonly record struct TileRange(Point Tile, int FirstVertex, int FirstIndex, int Triangles);
}
