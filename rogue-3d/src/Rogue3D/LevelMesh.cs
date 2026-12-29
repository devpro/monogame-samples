using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;
using SampleKit.Models;

namespace Rogue3D;

/// <summary>
/// Builds one level from the models, with the light of the torches and of the sky stored in the vertices.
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

    // draws a land outside in blocks of several tiles, because each call to the video card takes time
    private const int BlockSize = 5;
    // is a little more than what the camera sees, from the center of a block
    private static readonly Vector2 s_outsideReach = new(18, 13);
    private const int GroundSteps = 4;

    // stores half of the light, because a color stops at 1 and a torch gives more
    private const float LightRange = 2;

    private static readonly Vector3 s_snow = new(0.82f, 0.86f, 0.95f);
    private static readonly Vector3 s_coldPine = new(0.22f, 0.5f, 0.9f);

    private static readonly string[] s_plainFloors = ["floor_tile_small"];

    private static readonly string[] s_wornFloors =
        ["floor_tile_small_broken_A", "floor_tile_small_broken_B", "floor_tile_small_weeds_A", "floor_tile_small_weeds_B"];

    private static readonly string[] s_dirtFloors = ["floor_dirt_small_A", "floor_dirt_small_B", "floor_dirt_small_C", "floor_dirt_small_D"];

    private readonly GraphicsDevice _device;
    private readonly SceneEffect _effect;
    private readonly Texture2D _visibility;
    private readonly Color[] _visibilityPixels = new Color[Dungeon.Width * Dungeon.Height];
    private readonly VertexBuffer _vertexBuffer;
    private readonly IndexBuffer _indexBuffer;
    private readonly List<TileRange> _ranges = [];
    private readonly List<LevelVertex> _vertices = [];
    private readonly List<int> _indices = [];
    private readonly Func<string, GltfModel> _getModel;
    private readonly Dungeon _dungeon;
    private readonly Torches _torches;
    private readonly Place _place;
    private readonly ModelRenderer _renderer;
    private readonly Wilds? _wilds;
    private IReadOnlyList<Point> _tileTorches = [];
    private Texture2D? _texture;
    private Point _tile;
    private int _firstVertex;
    private int _firstIndex;

    /// <param name="device">The device that draws.</param>
    /// <param name="renderer">The owner of the textures.</param>
    /// <param name="getModel">Gives a model from its path.</param>
    /// <param name="dungeon">The level.</param>
    /// <param name="torches">Its lights.</param>
    /// <param name="place">Its look.</param>
    /// <param name="isLast">Tells if the amulet stands at the end.</param>
    /// <param name="isExitDown">Tells if the way out goes under the ground. The game draws a ladder when it does not.</param>
    public LevelMesh(GraphicsDevice device, ModelRenderer renderer, Func<string, GltfModel> getModel, Dungeon dungeon, Torches torches, Place place,
        bool isLast, bool isExitDown)
    {
        _place = place;
        _device = device;
        _getModel = getModel;
        _dungeon = dungeon;
        _torches = torches;
        _renderer = renderer;
        if (place.IsOutside)
        {
            _wilds = new Wilds(dungeon, place, torches.Tiles, !isLast && isExitDown);
            AddWilds(_wilds);
        }

        for (var x = 0; x < Dungeon.Width && _wilds is null; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                AddTile(new Point(x, y), isLast, isExitDown);
            }
        }

        if (_wilds is not null)
        {
            JoinBlocks();
        }

        // draws the pieces with the same texture one after the other, because each change takes time too
        _ranges.Sort((first, second) => first.Texture.GetHashCode().CompareTo(second.Texture.GetHashCode()));
        _vertexBuffer = new VertexBuffer(device, typeof(LevelVertex), _vertices.Count, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(_vertices.ToArray());
        _indexBuffer = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, _indices.Count, BufferUsage.WriteOnly);
        _indexBuffer.SetData(_indices.ToArray());
        _visibility = new Texture2D(device, Dungeon.Width, Dungeon.Height);
        _effect = new SceneEffect(device, MeshKind.ColorDual)
        {
            Grain = place.IsOutside ? 0.3f : 0.12f,
            // gives back the halves of the light and of the visibility, as the effect itself doubles the color once
            DiffuseColor = new Vector3(LightRange * LightRange / 2),
            Texture2 = _visibility
        };
    }

    /// <summary>
    /// Draws the tiles that have some brightness, or the ones near the center outside.
    /// A texture holds the brightness, so that it changes smoothly between two tiles.
    /// </summary>
    public void Draw(Matrix view, Matrix projection, LevelLight light, Vector2 center)
    {
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                _visibilityPixels[(y * Dungeon.Width) + x] = new Color(new Vector3(light.GetShown(new Point(x, y)) / LightRange));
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
        Texture2D? texture = null;
        foreach (var range in _ranges.Where(IsShown))
        {
            if (range.Texture != texture)
            {
                _effect.Texture = texture = range.Texture;
                _effect.CurrentTechnique.Passes[0].Apply();
            }

            _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, range.FirstVertex, range.FirstIndex, range.Triangles);
        }

        bool IsShown(TileRange range)
        {
            var offset = range.Tile.ToVector2() - center;
            return _wilds is null ? light[range.Tile] > 0.01f : MathF.Abs(offset.X) < s_outsideReach.X && MathF.Abs(offset.Y) < s_outsideReach.Y;
        }
    }

    public void Dispose()
    {
        _effect.Dispose();
        _visibility.Dispose();
        _vertexBuffer.Dispose();
        _indexBuffer.Dispose();
    }

    private static Matrix Place(float x, float y, float z, float yaw, Vector3 scale)
    {
        return Matrix.CreateScale(scale) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(x, y, z);
    }

    /// <summary>
    /// Begins the pieces of another tile or of another texture. The numbers of the vertices start again.
    /// </summary>
    private void Begin(Point tile, Texture2D? texture)
    {
        if (_indices.Count > _firstIndex)
        {
            _ranges.Add(new TileRange(_tile, _texture!, _firstVertex, _firstIndex, (_indices.Count - _firstIndex) / 3));
        }

        (_tile, _texture, _firstVertex, _firstIndex) = (tile, texture, _vertices.Count, _indices.Count);
    }

    /// <summary>
    /// Puts together the pieces of the same block that have the same texture.
    /// </summary>
    private void JoinBlocks()
    {
        var indices = new List<int>(_indices.Count);
        var blocks = new List<TileRange>();
        foreach (var block in _ranges.GroupBy(range => (X: MathF.Floor(range.Tile.X / (float)BlockSize), Y: MathF.Floor(range.Tile.Y / (float)BlockSize), range.Texture)))
        {
            var first = indices.Count;
            foreach (var range in block)
            {
                indices.AddRange(_indices.GetRange(range.FirstIndex, range.Triangles * 3).Select(index => index + range.FirstVertex));
            }

            var middle = new Point(((int)block.Key.X * BlockSize) + (BlockSize / 2), ((int)block.Key.Y * BlockSize) + (BlockSize / 2));
            blocks.Add(new TileRange(middle, block.Key.Texture, 0, first, (indices.Count - first) / 3));
        }

        _indices.Clear();
        _indices.AddRange(indices);
        _ranges.Clear();
        _ranges.AddRange(blocks);
    }

    private void AddWilds(Wilds wilds)
    {
        foreach (var tile in Wilds.Tiles)
        {
            _tileTorches = _torches.FindAround(tile);
            Begin(tile, _renderer.GetTexture(null));
            AddGround(wilds, tile);
            foreach (var piece in wilds.GetPieces(tile))
            {
                AddModel(piece.Model.StartsWith("dungeon", StringComparison.Ordinal) ? $"{piece.Model}.glb" : $"{piece.Model}.gltf", piece.World);
            }
        }

        Begin(default, null);
    }

    private void AddGround(Wilds wilds, Point tile)
    {
        if (!wilds.IsHole(tile))
        {
            for (var i = 0; i < GroundSteps * GroundSteps; i++)
            {
                var corner = tile.ToVector2() - new Vector2(0.5f) + (new Vector2(i % GroundSteps, i / GroundSteps) / GroundSteps);
                const float step = 1f / GroundSteps;
                AddFace(
                    GetGround(corner), GetGround(corner + new Vector2(step, 0)), GetGround(corner + new Vector2(step)), GetGround(corner + new Vector2(0, step)));
            }
        }

        if (_place.Ground != Ground.Snow && _dungeon[tile] == Tile.Floor)
        {
            AddGrass(wilds, tile);
        }

        (Vector3 Position, Vector3 Color) GetGround(Vector2 place)
        {
            return (new Vector3(place.X, wilds.GetHeight(place), place.Y), wilds.GetColor(place));
        }
    }

    /// <summary>
    /// Adds a few blades of grass, and none on the trail.
    /// </summary>
    private void AddGrass(Wilds wilds, Point tile)
    {
        var random = new Random(unchecked((tile.X * 50331653) + tile.Y));
        for (var i = 0; i < 5; i++)
        {
            var place = tile.ToVector2() + new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f);
            if (_dungeon.Trail.Any(point => Vector2.Distance(point, place) < 1.1f) || Wilds.GetNoise(place / 1.7f) < 0.35f)
            {
                continue;
            }

            var color = wilds.GetColor(place) * 1.12f;
            for (var j = 0; j < 3; j++)
            {
                var root = new Vector3(place.X + (random.NextSingle() * 0.16f), 0, place.Y + (random.NextSingle() * 0.1f));
                var tip = root + new Vector3((random.NextSingle() - 0.5f) * 0.14f, 0.1f + (random.NextSingle() * 0.1f), 0);
                AddFace((root, color * 0.8f), (tip, color * 1.25f), (tip, color * 1.25f), (root + new Vector3(0.045f, 0, 0), color * 0.8f));
            }
        }
    }

    /// <summary>
    /// Adds four corners that carry their own color. They take the light from above, so that two faces never show a joint.
    /// </summary>
    private void AddFace(params ReadOnlySpan<(Vector3 Position, Vector3 Color)> corners)
    {
        var first = _vertices.Count - _firstVertex;
        foreach (var (position, color) in corners)
        {
            AddVertex(position, _torches.GetLight(position, Vector3.Up, _tileTorches) * color, Vector2.Zero);
        }

        foreach (var index in new[] { 0, 1, 2, 0, 2, 3 })
        {
            _indices.Add(first + index);
        }
    }

    private void AddVertex(Vector3 position, Vector3 light, Vector2 texture)
    {
        _vertices.Add(new LevelVertex(
            position, new Color(light / LightRange), texture, new Vector2((position.X + 0.5f) / Dungeon.Width, (position.Z + 0.5f) / Dungeon.Height)));
    }

    private void AddTile(Point tile, bool isLast, bool isExitDown)
    {
        Begin(tile, null);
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
                AddExit(tile, isLast, isExitDown);
            }
            else
            {
                AddFloor(tile, variant);
                AddDecoration(tile, variant);
            }
        }

        Begin(tile, null);
    }

    private void AddFloor(Point tile, Random variant)
    {
        var isRoom = _dungeon.Rooms.Any(room => room.Contains(tile));
        var models = !isRoom || _place.IsCave ? s_dirtFloors : variant.Next(5) == 0 ? s_wornFloors : s_plainFloors;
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

    private void AddExit(Point tile, bool isLast, bool isExitDown)
    {
        if (!isExitDown && !isLast)
        {
            Add("floor_tile_small", Place(tile.X, 0, tile.Y, 0, new Vector3(Scale)));
            return;
        }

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
        else if (hasWall && !_place.IsCave && variant.Next(4) == 0)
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
        AddModel($"dungeon/{name}.glb", world);
    }

    private void AddModel(string path, Matrix world)
    {
        var model = _getModel(path);
        // turns the autumn pines into dark ones under the snow
        var tint = _place.Ground == Ground.Snow && path.Contains("pine", StringComparison.Ordinal) ? s_coldPine : Vector3.One;
        foreach (var part in model.Parts)
        {
            var texture = _renderer.GetTexture(part.Image);
            if (texture != _texture)
            {
                Begin(_tile, texture);
            }

            var matrix = model.RestMatrices[part.Node] * world;
            // turns the normals right although the walls are stretched
            var normalMatrix = Matrix.Transpose(Matrix.Invert(matrix));
            var offset = _vertices.Count - _firstVertex;
            foreach (var vertex in part.Vertices)
            {
                var position = Vector3.Transform(vertex.Position, matrix);
                var normal = Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, normalMatrix));
                var light = _torches.GetLight(position, normal, _tileTorches);
                AddVertex(position, light * tint, vertex.TextureCoordinate);
            }

            foreach (var index in part.Indices)
            {
                _indices.Add(index + offset);
            }

            if (_place.Ground == Ground.Snow && !path.StartsWith("dungeon", StringComparison.Ordinal))
            {
                AddSnow(part, matrix);
            }
        }
    }

    /// <summary>
    /// Lays snow on each side of a model that looks up, a little above it, which needs no other model.
    /// </summary>
    private void AddSnow(ModelPart part, Matrix matrix)
    {
        Begin(_tile, _renderer.GetTexture(null));
        var normalMatrix = Matrix.Transpose(Matrix.Invert(matrix));
        foreach (var side in part.Indices.Select(index => part.Vertices[index]).Chunk(3))
        {
            var normal = Vector3.Normalize(Vector3.TransformNormal(side[0].Normal + side[1].Normal + side[2].Normal, normalMatrix));
            if (normal.Y < 0.3f)
            {
                continue;
            }

            foreach (var vertex in side)
            {
                var position = Vector3.Transform(vertex.Position, matrix) + (normal * 0.015f);
                AddVertex(position, _torches.GetLight(position, normal, _tileTorches) * s_snow, Vector2.Zero);
                _indices.Add(_vertices.Count - _firstVertex - 1);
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

    private readonly record struct TileRange(Point Tile, Texture2D Texture, int FirstVertex, int FirstIndex, int Triangles);
}
