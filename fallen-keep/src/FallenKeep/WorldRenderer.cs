using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// A knight to draw.
/// </summary>
/// <param name="Model">The body, which is one of those that the renderer knows.</param>
/// <param name="Nodes">The places of the bones, from the animation.</param>
/// <param name="Hidden">The part that he does not carry, such as the weapon of another one with the same body.</param>
/// <param name="Armour">The color that the steel is multiplied by.</param>
public readonly record struct Figure(GltfModel Model, Vector3 Place, float Heading, float Size, Matrix[] Nodes, Vector3 Armour, Vector3 Blade, string Weapon = "Sword")
{
    /// <summary>
    /// Gets the way that is up for him, which is the slope of the ground once he lies on it.
    /// </summary>
    public Vector3 Ground { get; init; } = Vector3.Up;

    /// <summary>
    /// Tells if he shows a part of his model, which has more weapons than he carries.
    /// </summary>
    public bool Shows(string part)
    {
        return part is not ("Sword" or "Hammer" or "Dagger") || part == Weapon;
    }
}

/// <summary>
/// Draws the land, the keep and the knight, then finishes the picture with a soft glow and the colors of a film.
/// </summary>
public sealed class WorldRenderer : IDisposable
{
    private const float NearRadius = 24;
    private const float FarRadius = 150;
    private const int MostLamps = 16;
    private const int FewLamps = 5;

    // is the height from which a screen is fine enough, so that no more pixels are drawn than it has
    private const int FineHeight = 1800;

    // has a second shader with a simple light
    private static readonly HashSet<string> s_simple = ["Solid", "Land", "Cave", "Armour", "Body", "Grass", "Leaves"];

    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(-0.80f, 0.50f, -0.42f));

    // comes from above in the depths, only to lay a soft shadow under each thing
    private static readonly Vector3 s_vault = Vector3.Normalize(new Vector3(-0.22f, 1, 0.16f));
    // is where the lid of a crate turns, in the space of its file
    private static readonly Vector3 s_hinge = new(0, 0.30f, -0.20f);
    private static readonly BlendState s_veil = BlendState.AlphaBlend;

    // keeps the red of the flask, whatever the color of the armour
    private static readonly Vector3 s_flask = new(1.3f, 0.7f, 0.6f);

    private readonly GraphicsDevice _device;
    private readonly Effect _effect;
    private readonly Castle _castle;
    private readonly Dictionary<string, Texture2D> _images = [];
    private readonly List<Mesh> _ground;
    private readonly List<(Surface Surface, List<Mesh> Meshes)> _solids = [];
    private readonly List<(Surface Surface, List<Mesh> Meshes)> _shell = [];
    private readonly List<Mesh> _cave;
    private readonly List<Mesh> _leaves;
    private readonly List<Mesh> _cloth;
    private readonly List<(BoundingBox Bounds, VertexBuffer Spots, int Count)> _grass = [];
    private readonly Mesh _tuft;
    private readonly Mesh _farTuft;
    private readonly Dictionary<GltfModel, List<(Surface Surface, Mesh Mesh, string Name)>> _armours;
    private readonly List<(Surface Surface, Mesh Mesh, Vector3 Hinge, int Side)> _door = [];
    private readonly List<(Surface Surface, Mesh Mesh)> _lid = [];
    private readonly Surface _night;
    private readonly Surface _glow;
    private readonly Surface _spore;
    private readonly Surface _day;

    // gives the things that shine by themselves the color of their light
    private readonly Dictionary<object, Vector3> _glows;
    private readonly Matrix[] _bones = new Matrix[60];
    private readonly VertexPositionColorTexture[] _mist = new VertexPositionColorTexture[6 * 70];
    private readonly VertexPositionTexture[] _screen =
    [
        new(new(-1, 1, 0), new(0, 0)), new(new(1, 1, 0), new(1, 0)), new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1))
    ];

    private Vector3 _farMiddle = new(float.MaxValue);
    private float _farOpening;
    private Matrix _farShadow = Matrix.CreateTranslation(9, 9, 0);
    private bool _isDeep;
    private RenderTarget2D _nearMap;
    private RenderTarget2D _farMap;
    private RenderTarget2D? _scene;
    private RenderTarget2D? _small;
    private RenderTarget2D? _other;

    /// <param name="knights">The bodies that the figures wear.</param>
    public WorldRenderer(GraphicsDevice device, string assets, Castle castle, Scenery scenery, IReadOnlyList<GltfModel> knights, VideoSettings video)
    {
        (_device, _castle, Video) = (device, castle, video);
        _effect = new Effect(device, File.ReadAllBytes(Path.Combine(assets, "Shaders/Keep.mgfxo")));
        (_nearMap, _farMap) = CreateShadowMaps();
        var files = Directory.GetFiles(Path.Combine(assets, "Ground"), "*.jpg").Concat(Directory.GetFiles(Path.Combine(assets, "Knight"), "*.jpg"))
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file), File.ReadAllBytes);
        // takes an image once, because the parts of a model share it
        foreach (var image in castle.Models.Keys.Concat(castle.Door.Parts).Concat(castle.Crate.Parts).Concat(knights.SelectMany(knight => knight.Parts))
            .SelectMany(part => new[] { part.Image, part.Relief, part.Shine }).OfType<byte[]>())
        {
            files.TryAdd(GetKey(image), image);
        }

        foreach (var (name, image) in files.Keys.Zip(Images.LoadMany(device, files.Values, video.HasFineImages)))
        {
            _images[name] = image;
        }

        _images["noise"] = Images.PaintNoise(device);
        _images["leaves"] = Images.PaintLeaves(device);
        _images["banner"] = Images.PaintBanner(device);
        _images["rust"] = Images.CreatePlain(device, new Color(255, 120, 150));
        _images["white"] = Images.CreatePlain(device, Color.White);
        _images["flat"] = Images.CreatePlain(device, new Color(128, 128, 255));
        _images["dull"] = Images.CreatePlain(device, new Color(255, 215, 0));
        _images["black"] = Images.CreatePlain(device, new Color(3, 4, 6));

        _ground = [.. Scenery.CreateGround().Select(block => Mesh.Create(device, block.Vertices, block.Indices))];
        AddShapes(Stone.Wall, "medieval_blocks_03");
        AddShapes(Stone.Roof, "roof_slates_03");
        AddShapes(Stone.Paving, "grassy_cobblestone");
        AddShapes(Stone.Bark, "bark_willow");
        AddShell(Stone.Crypt, "medieval_blocks_05");
        AddShell(Stone.Slab, "stone_tiles_03");
        _cave = [.. Cave.CreateShell().Select(block => Mesh.Create(device, block.Vertices, block.Indices))];
        (_night, _glow) = (new Surface(_images["black"], _images["flat"], _images["dull"]), new Surface(_images["white"], _images["flat"], _images["dull"]));
        _solids.Add((_night, castle.Shapes[Stone.Night].Build(device)));
        _solids.Add((_glow, castle.Shapes[Stone.Glow].Build(device)));
        (_spore, _day) = (_glow with { }, _glow with { });
        _glows = new(ReferenceEqualityComparer.Instance) { [_glow] = new(1.7f, 0.70f, 0.20f), [_spore] = new(0.24f, 0.80f, 0.70f), [_day] = new(0.27f, 0.30f, 0.29f) };
        _solids.Add((_spore, castle.Shapes[Stone.Spore].Build(device)));
        _solids.Add((_day, castle.Shapes[Stone.Day].Build(device)));
        foreach (var (part, builder) in castle.Models)
        {
            _solids.Add((ReadSurface(part), builder.Build(device)));
        }

        foreach (var part in castle.Door.Parts)
        {
            var rest = castle.Door.RestMatrices[part.Node];
            var side = part.Name.EndsWith("left", StringComparison.Ordinal) ? -1 : part.Name.EndsWith("right", StringComparison.Ordinal) ? 1 : 0;
            // takes back the turn of the file too, where the wings stand a little open
            var builder = new MeshBuilder { Tint = new Color(0.62f, 0.6f, 0.6f, 0f), Place = Matrix.Invert(rest) };
            builder.AddModel(castle.Door, part);
            _door.Add((ReadSurface(part), builder.Build(device)[0], rest.Translation, side));
        }

        foreach (var part in castle.Crate.Parts.Where(Castle.IsLid))
        {
            var builder = new MeshBuilder { Tint = new Color(0.85f, 0.8f, 0.75f, 0.1f), Place = Matrix.CreateTranslation(-s_hinge) };
            builder.AddModel(castle.Crate, part);
            _lid.Add((ReadSurface(part), builder.Build(device)[0]));
        }

        _solids.Add((new Surface(_images["c100_weapon_cm"], _images["c100_weapon_nm"], _images["rust"]), castle.Swords.Build(device)));
        _leaves = scenery.Leaves.Build(device);
        _cloth = castle.Cloth.Build(device);
        (_tuft, _farTuft) = (CreateTuft(device, 8, [(0f, 0.015f), (0.5f, 0.012f), (0.8f, 0.007f)]), CreateTuft(device, 5, [(0f, 0.022f)]));
        foreach (var (bounds, spots) in scenery.Grass)
        {
            var buffer = new VertexBuffer(device, typeof(GrassSpot), spots.Length, BufferUsage.WriteOnly);
            buffer.SetData(spots);
            _grass.Add((bounds, buffer, spots.Length));
        }

        _armours = knights.ToDictionary(knight => knight, knight => knight.Parts.Select(part =>
        {
            var isSword = part.Material == "Sword";
            var name = isSword ? "c100_weapon" : "c100_body";
            var mesh = Mesh.Create(device, part.Vertices, [.. part.Indices.Select(index => (int)index)], new BoundingBox());
            // finds the images of the first knight beside his file, and those of the others inside it
            var surface = part.Image is null ? new Surface(_images[$"{name}_cm"], _images[$"{name}_nm"], _images[$"{name}_sp"]) : ReadSurface(part);
            return (surface, mesh, part.Material);
        }).ToList());

        void AddShapes(Stone stone, string image)
        {
            _solids.Add((new Surface(_images[$"{image}_color"], _images[$"{image}_normal"], _images[$"{image}_arm"]), castle.Shapes[stone].Build(device)));
        }

        // keeps the walls of the depths apart, because they must not throw a shadow on what they hold
        void AddShell(Stone stone, string image)
        {
            _shell.Add((new Surface(_images[$"{image}_color"], _images[$"{image}_normal"], _images[$"{image}_arm"]), castle.Shapes[stone].Build(device)));
        }
    }

    /// <summary>
    /// Gets or sets the place of the lost souls, if there are any.
    /// </summary>
    public Vector3? Souls { get; set; }

    /// <summary>
    /// Gets or sets how far each crate is open, from 0 to 1.
    /// </summary>
    public IReadOnlyList<float> Lids { get; set; } = [];

    /// <summary>
    /// Gets or sets how fine the picture is. A change counts from the next picture, except for the images.
    /// </summary>
    public VideoSettings Video { get; set; }

    // gives up the far tufts too when few of them grow
    private float GrassReach => 175 * MathF.Sqrt(Video.Grass / 100f);

    // is where the simple tufts begin
    private float GrassNear => 48 * Video.Grass / 100f;

    /// <param name="figures">The knights, and the player is the first one.</param>
    /// <param name="flames">How high each fire burns, from 0 to 1.</param>
    /// <param name="opening">How far the gate is open, from 0 to 1.</param>
    public void Draw(FollowCamera camera, Matrix projection, IReadOnlyList<Figure> figures, float[] flames, float opening, float time, float fade)
    {
        PrepareTargets();
        var place = figures[0].Place;
        _isDeep = Depths.Contains(place.X);
        Set("Time", time);
        Set("NoiseMap", _images["noise"]);
        var ahead = new Vector3(camera.Forward.X, 0, camera.Forward.Z);
        var near = CreateShadow(place + (ahead * 5), _isDeep ? s_vault : s_sun, _isDeep ? NearRadius * 0.6f : NearRadius);
        DrawShadows(_nearMap, near, figures, opening);
        var middle = place + (ahead * 95);
        if (_isDeep)
        {
            // has no wide map, and asks for a new one on the way back
            (_farMiddle, _farShadow) = (new Vector3(float.MaxValue), Matrix.CreateTranslation(9, 9, 0));
        }
        else if (Vector3.Distance(middle, _farMiddle) > 12 || MathF.Abs(opening - _farOpening) > 0.1f)
        {
            // keeps the wide map for some steps, because only the gate moves in it, and it costs as much as the picture
            (_farMiddle, _farOpening, _farShadow) = (middle, opening, CreateShadow(middle, s_sun, FarRadius));
            DrawShadows(_farMap, _farShadow, [], opening);
        }

        var view = Matrix.CreateLookAt(camera.Eye, camera.Eye + camera.Forward, Vector3.Up);
        SetLight(camera.Eye, place, near, _farShadow, flames);
        _device.SetRenderTarget(_scene);
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1, 0);
        _device.RasterizerState = RasterizerState.CullNone;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _effect.Parameters["SkyTurn"].SetValue(Matrix.Invert((view with { Translation = Vector3.Zero }) * projection));
        if (!_isDeep)
        {
            DrawScreen("Sky");
        }

        _device.DepthStencilState = DepthStencilState.Default;
        var look = view * projection;
        _effect.Parameters["ViewProjection"].SetValue(look);
        var frustum = new BoundingFrustum(look);
        foreach (var figure in figures.Skip(camera.IsInsideKnight ? 1 : 0).Where(figure => frustum.Intersects(new BoundingSphere(figure.Place + Vector3.Up, 2.6f * figure.Size))))
        {
            DrawKnight(figure);
        }

        foreach (var (surface, meshes) in _isDeep ? _solids.Concat(_shell) : _solids)
        {
            SetSurface(surface);
            // gives the lit windows their own light, which the glow at the end spreads a little
            var isGlowing = _glows.TryGetValue(surface, out var glow);
            _effect.Parameters["Tint"].SetValue(isGlowing ? glow : Vector3.One);
            Draw(isGlowing ? "Glow" : "Solid", meshes.Where(mesh => IsHere(mesh) && frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        }

        if (_isDeep)
        {
            DrawLids("Solid");
        }

        SetGround();
        if (_isDeep)
        {
            Draw("Cave", _cave.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        }
        else
        {
            DrawDoor(opening, "Solid");
            SetGround();
            Draw("Land", _ground.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
            DrawGrass(frustum, camera.Eye);
            _effect.Parameters["ColorMap"].SetValue(_images["leaves"]);
            Draw("Leaves", _leaves.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        }

        Set("ColorMap", _images["banner"]);
        Draw("Leaves", _cloth.Where(mesh => IsHere(mesh) && frustum.Intersects(mesh.Bounds)), Matrix.Identity);

        _device.BlendState = s_veil;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        DrawFires(view, flames);
        DrawSouls(view);
        if (_isDeep)
        {
            DrawRays(view);
        }
        else
        {
            DrawMist(view, camera.Eye, time);
        }

        Finish(fade);
    }

    /// <summary>
    /// Tells if a mesh belongs to the side of the world where the player is: the open land or the depths.
    /// </summary>
    private bool IsHere(Mesh mesh)
    {
        return Depths.Contains(mesh.Bounds.Max.X) == _isDeep;
    }

    public void Dispose()
    {
        foreach (var mesh in _solids.Concat(_shell).SelectMany(solid => solid.Meshes).Concat(_cave).Concat(_ground).Concat(_leaves).Concat(_cloth)
            .Concat(_armours.Values.SelectMany(parts => parts.Select(part => part.Mesh)))
            .Concat(_door.Select(part => part.Mesh)).Concat(_lid.Select(part => part.Mesh)).Append(_tuft).Append(_farTuft))
        {
            mesh.Dispose();
        }

        foreach (var (_, spots, _) in _grass)
        {
            spots.Dispose();
        }

        foreach (var image in _images.Values)
        {
            image.Dispose();
        }

        _nearMap.Dispose();
        _farMap.Dispose();
        _scene?.Dispose();
        _small?.Dispose();
        _other?.Dispose();
        _effect.Dispose();
    }

    /// <summary>
    /// Looks at a place from the sun. Moves by whole pixels of the map, or the shadows would tremble while the knight walks.
    /// </summary>
    private Matrix CreateShadow(Vector3 focus, Vector3 sun, float radius)
    {
        var turn = Matrix.CreateLookAt(Vector3.Zero, -sun, Vector3.Up);
        var place = Vector3.Transform(focus, turn);
        var pixel = 2 * radius / _nearMap.Width;
        place = new Vector3(MathF.Floor(place.X / pixel) * pixel, MathF.Floor(place.Y / pixel) * pixel, place.Z);
        return turn * Matrix.CreateOrthographicOffCenter(place.X - radius, place.X + radius, place.Y - radius, place.Y + radius, -place.Z - 350, -place.Z + 300);
    }

    /// <summary>
    /// Makes a tuft of blades, each one a little bent, which the shader then turns and moves.
    /// </summary>
    /// <param name="levels">The height and the half width of a blade at each step under its point.</param>
    private static Mesh CreateTuft(GraphicsDevice device, int blades, (float Level, float Width)[] levels)
    {
        var random = new Random(3);
        var vertices = new List<VertexPositionTexture>();
        var indices = new List<int>();
        for (var i = 0; i < blades; i++)
        {
            var angle = (i * MathHelper.TwoPi / blades) + (random.NextSingle() * 0.6f);
            var side = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            var out2 = new Vector3(-side.Z, 0, side.X);
            var foot = new Vector3(random.NextSingle() - 0.5f, 0, random.NextSingle() - 0.5f) * 0.42f;
            var height = 0.65f + (random.NextSingle() * 0.45f);
            var lean = 0.12f + (random.NextSingle() * 0.3f);
            var first = vertices.Count;
            foreach (var (level, width) in levels)
            {
                var center = foot + (out2 * lean * level * level) + new Vector3(0, height * level, 0);
                vertices.Add(new VertexPositionTexture(center - (side * width), new Vector2(0, level)));
                vertices.Add(new VertexPositionTexture(center + (side * width), new Vector2(1, level)));
            }

            vertices.Add(new VertexPositionTexture(foot + (out2 * lean) + new Vector3(0, height, 0), new Vector2(0.5f, 1)));
            for (var step = 0; step < levels.Length - 1; step++)
            {
                var low = first + (step * 2);
                indices.AddRange([low, low + 1, low + 3, low, low + 3, low + 2]);
            }

            var last = first + (levels.Length * 2);
            indices.AddRange([last - 2, last - 1, last]);
        }

        return Mesh.Create(device, vertices.ToArray(), [.. indices], new BoundingBox());
    }

    private Surface ReadSurface(ModelPart part)
    {
        return new Surface(Read(part.Image, "white"), Read(part.Relief, "flat"), Read(part.Shine, "dull"));

        Texture2D Read(byte[]? image, string other)
        {
            return _images[image is null ? other : GetKey(image)];
        }
    }

    private static string GetKey(byte[] image)
    {
        return Convert.ToHexString(SHA256.HashData(image));
    }

    private (RenderTarget2D Near, RenderTarget2D Far) CreateShadowMaps()
    {
        return (Create(RenderTargetUsage.DiscardContents), Create(RenderTargetUsage.PreserveContents));

        RenderTarget2D Create(RenderTargetUsage usage)
        {
            return new RenderTarget2D(_device, Video.Shadows, Video.Shadows, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, usage);
        }
    }

    private void PrepareTargets()
    {
        if (_nearMap.Width != Video.Shadows)
        {
            _nearMap.Dispose();
            _farMap.Dispose();
            (_nearMap, _farMap) = CreateShadowMaps();
            // asks for a new wide map
            _farMiddle = new Vector3(float.MaxValue);
        }

        var (screenWidth, screenHeight) = (_device.PresentationParameters.BackBufferWidth, _device.PresentationParameters.BackBufferHeight);
        var scale = (screenHeight < FineHeight ? Video.Picture : Math.Min(Video.Picture, 100)) / 100f;
        var (width, height) = ((int)(screenWidth * scale), (int)(screenHeight * scale));
        if (_scene is not null && _scene.Width == width && _scene.Height == height && _scene.MultiSampleCount == Video.Edges)
        {
            return;
        }

        _scene?.Dispose();
        _small?.Dispose();
        _other?.Dispose();
        _scene = new RenderTarget2D(_device, width, height, false, SurfaceFormat.HalfVector4, DepthFormat.Depth24, Video.Edges, RenderTargetUsage.DiscardContents);
        _small = new RenderTarget2D(_device, screenWidth / 4, screenHeight / 4, false, SurfaceFormat.HalfVector4, DepthFormat.None);
        _other = new RenderTarget2D(_device, screenWidth / 4, screenHeight / 4, false, SurfaceFormat.HalfVector4, DepthFormat.None);
    }

    private void Set(string name, Matrix[] value)
    {
        _effect.Parameters[name].SetValue(value);
    }

    private void Set(string name, float value)
    {
        _effect.Parameters[name].SetValue(value);
    }

    private void Set(string name, Texture2D value)
    {
        _effect.Parameters[name].SetValue(value);
    }

    private void SetLight(Vector3 eye, Vector3 knight, Matrix near, Matrix far, float[] flames)
    {
        _effect.Parameters["Eye"].SetValue(eye);
        _effect.Parameters["Knight"].SetValue(knight);
        _effect.Parameters["SunDirection"].SetValue(_isDeep ? s_vault : s_sun);
        _effect.Parameters["SunColor"].SetValue(_isDeep ? new Vector3(0.26f, 0.30f, 0.35f) : new Vector3(2.15f, 1.68f, 1.08f));
        _effect.Parameters["SkyLight"].SetValue(_isDeep ? new Vector3(0.135f, 0.155f, 0.180f) : new Vector3(0.36f, 0.43f, 0.52f));
        _effect.Parameters["GroundLight"].SetValue(_isDeep ? new Vector3(0.140f, 0.128f, 0.115f) : new Vector3(0.16f, 0.15f, 0.11f));
        _effect.Parameters["FogCool"].SetValue(_isDeep ? new Vector3(0.040f, 0.047f, 0.054f) : new Vector3(0.24f, 0.28f, 0.33f));
        _effect.Parameters["FogWarm"].SetValue(_isDeep ? new Vector3(0.050f, 0.052f, 0.054f) : new Vector3(0.82f, 0.65f, 0.42f));
        Set("FogDensity", _isDeep ? 0.012f : 0.0034f);
        Set("FogLevel", _isDeep ? -5 : 8);
        Set("FogFall", 0.05f);
        Set("GrassReach", GrassReach);
        Set("GrassShare", Video.Grass / 100f);
        Set("ShadowSize", _nearMap.Width);
        Set("ShadowTexel", 1f / _nearMap.Width);
        _effect.Parameters["NearShadow"].SetValue(near);
        _effect.Parameters["FarShadow"].SetValue(far);
        Set("NearMap", _nearMap);
        Set("FarMap", _farMap);
        var most = Video.HasFullLight ? MostLamps : FewLamps;
        // turns the last lamps of the list down with their distance, so that none goes on or off at once
        var warm = new Vector3(3.4f, 1.6f, 0.55f) * (_isDeep ? 0.8f : 1);
        var lamps = _castle.Fires.Zip(flames, (fire, flame) => new Lamp(fire + new Vector3(0, 0.7f, 0), warm * flame, 4 + (10 * flame)))
            .Concat(_castle.Lamps)
            .Select(lamp => (Lamp: lamp, Distance: Vector3.Distance(lamp.Place, knight))).OrderBy(entry => entry.Distance).Take(most + 1).ToList();
        _effect.Parameters["LampColors"].SetValue([.. lamps.Take(most).Select(entry => entry.Lamp.Color * MathHelper.Clamp((lamps[^1].Distance - entry.Distance) / 5, 0, 1))]);
        _effect.Parameters["LampPlaces"].SetValue([.. lamps.Take(most).Select(entry => new Vector4(entry.Lamp.Place, entry.Lamp.Reach))]);
    }

    private void SetSurface(Surface surface)
    {
        Set("ColorMap", surface.Color);
        Set("NormalMap", surface.Relief);
        Set("SurfaceMap", surface.Shine);
    }

    private void SetGround()
    {
        Set("ColorMap", _images["aerial_grass_rock_color"]);
        Set("NormalMap", _images["aerial_grass_rock_normal"]);
        Set("RockColor", _images["rock_face_03_color"]);
        Set("RockNormal", _images["rock_face_03_normal"]);
        Set("PathColor", _images["brown_mud_leaves_01_color"]);
        Set("PathNormal", _images["brown_mud_leaves_01_normal"]);
    }

    private void DrawShadows(RenderTarget2D map, Matrix projection, IEnumerable<Figure> figures, float opening)
    {
        _device.SetRenderTarget(map);
        _device.Clear(Color.White);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.Parameters["ViewProjection"].SetValue(projection);
        var frustum = new BoundingFrustum(projection);
        Draw("Depth", _solids.SelectMany(solid => solid.Meshes).Where(IsHere).Concat(_isDeep ? [] : _ground).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        foreach (var figure in figures.Where(figure => frustum.Intersects(new BoundingSphere(figure.Place + Vector3.Up, 2.6f * figure.Size))))
        {
            // leaves the fur out, whose holes this pass does not know
            Draw("SkinDepth", _armours[figure.Model].Where(part => figure.Shows(part.Name) && part.Name != "Fur").Select(part => part.Mesh), Pose(figure));
        }

        if (_isDeep)
        {
            DrawLids("Depth");
            return;
        }

        DrawDoor(opening, "Depth");

        Set("ColorMap", _images["leaves"]);
        Draw("LeafDepth", _leaves.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        Set("ColorMap", _images["banner"]);
        Draw("LeafDepth", _cloth.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
    }

    private void Choose(string technique)
    {
        _effect.CurrentTechnique = _effect.Techniques[!Video.HasFullLight && s_simple.Contains(technique) ? $"{technique}Simple" : technique];
    }

    private void Draw(string technique, IEnumerable<Mesh> meshes, Matrix world)
    {
        Choose(technique);
        _effect.Parameters["World"].SetValue(world);
        _effect.CurrentTechnique.Passes[0].Apply();
        foreach (var mesh in meshes)
        {
            mesh.Draw();
        }
    }

    /// <summary>
    /// Gives the bones of a figure to the shader, and returns where it stands.
    /// </summary>
    private Matrix Pose(Figure figure)
    {
        var skin = figure.Model.Parts[0].Skin!;
        for (var i = 0; i < skin.Joints.Length; i++)
        {
            _bones[i] = skin.InverseBinds[i] * figure.Nodes[skin.Joints[i]];
        }

        Set("Bones", _bones);
        return Matrix.CreateScale(figure.Size) * Matrix.CreateRotationY(figure.Heading) * Lean(figure.Ground) * Matrix.CreateTranslation(figure.Place);
    }

    private static Matrix Lean(Vector3 ground)
    {
        var axis = Vector3.Cross(Vector3.Up, ground);
        var side = axis.Length();
        return side < 0.001f ? Matrix.Identity : Matrix.CreateFromAxisAngle(axis / side, MathF.Atan2(side, ground.Y));
    }

    private void DrawKnight(Figure figure)
    {
        var world = Pose(figure);
        // gives the color of the shine in one kind of file, and a metal in the other
        var technique = figure.Model.Parts[0].Image is null ? "Armour" : "Body";
        foreach (var (surface, mesh, name) in _armours[figure.Model].Where(part => figure.Shows(part.Name)))
        {
            var isSword = name is "Sword" or "Hammer" or "Dagger";
            SetSurface(surface);
            Set("Shine", isSword ? 0.32f : 0.42f);
            _effect.Parameters["Tint"].SetValue(name == "Flask" ? s_flask : isSword ? figure.Blade : figure.Armour);
            Draw(technique, [mesh], world);
        }
    }

    private void DrawDoor(float opening, string technique)
    {
        _effect.Parameters["Tint"].SetValue(Vector3.One);
        foreach (var (surface, mesh, hinge, side) in _door)
        {
            SetSurface(surface);
            var turn = Matrix.CreateRotationY(side * Land.Ease(0, 1, opening) * 1.45f);
            var place = Matrix.CreateTranslation(0, Land.KeepHeight, Castle.GateZ - 2.6f);
            Draw(technique, [mesh], turn * Matrix.CreateTranslation(hinge) * Matrix.CreateScale(Castle.DoorScale) * place);
        }
    }

    /// <summary>
    /// Draws the lid of each crate, which leans back behind it once it is open.
    /// </summary>
    private void DrawLids(string technique)
    {
        _effect.Parameters["Tint"].SetValue(Vector3.One);
        foreach (var (crate, open) in _castle.Crates.Zip(Lids))
        {
            var place = Matrix.CreateRotationX(-1.85f * Land.Ease(0, 1, open)) * Matrix.CreateTranslation(s_hinge) * crate;
            foreach (var (surface, mesh) in _lid)
            {
                SetSurface(surface);
                Draw(technique, [mesh], place);
            }
        }
    }

    private void DrawGrass(BoundingFrustum frustum, Vector3 eye)
    {
        Choose("Grass");
        _effect.CurrentTechnique.Passes[0].Apply();
        foreach (var (bounds, spots, count) in _grass)
        {
            var distance = Vector3.Distance(Vector3.Clamp(eye, bounds.Min, bounds.Max), eye);
            // asks for the same share as the shader, so that no hidden blade costs anything
            var share = MathHelper.Clamp(1.08f - MathF.Pow(MathHelper.Clamp(distance / GrassReach, 0, 1), 0.55f), 0, 1);
            if (share > 0.081f && frustum.Intersects(bounds))
            {
                (distance < GrassNear ? _tuft : _farTuft).DrawMany(spots, Math.Max(1, (int)(count * share * Video.Grass / 100)));
            }
        }
    }

    private void DrawFires(Matrix view, float[] flames)
    {
        var right = new Vector3(view.M11, 0, view.M31);
        var corners = new List<VertexPositionColorTexture>();
        foreach (var (fire, i) in _castle.Fires.Select((fire, i) => (fire, i)).Where(entry => flames[entry.i] > 0 && Depths.Contains(entry.fire.X) == _isDeep))
        {
            foreach (var (size, shift) in new[] { (0.62f, 0f), (0.44f, 0.22f), (0.4f, -0.24f) })
            {
                var height = MathF.Sqrt(flames[i]);
                var color = new Color(((i * 0.3f) + shift + 0.5f) % 1, 0, 0, 1);
                AddCard(corners, fire + (right * shift * height), right * size * height, new Vector3(0, size * 2.6f * height, 0), color);
            }
        }

        DrawCards("Flame", [.. corners], corners.Count);
    }

    private void DrawSouls(Matrix view)
    {
        if (Souls is not { } place)
        {
            return;
        }

        var corners = new List<VertexPositionColorTexture>();
        AddCard(corners, place, new Vector3(view.M11, 0, view.M31) * 0.9f, new Vector3(0, 2.6f, 0), Color.White);
        DrawCards("Soul", [.. corners], corners.Count);
    }

    /// <summary>
    /// Shows the dust in the daylight that falls into the depths.
    /// </summary>
    private void DrawRays(Matrix view)
    {
        var corners = new List<VertexPositionColorTexture>();
        foreach (var (foot, width, height) in _castle.Rays)
        {
            AddCard(corners, foot, new Vector3(view.M11, 0, view.M31) * width, new Vector3(0, height, 0), Color.White);
        }

        DrawCards("Ray", [.. corners], corners.Count);
    }

    /// <summary>
    /// Lets veils of mist drift with the wind over the low ground and out of the gorge.
    /// </summary>
    private void DrawMist(Matrix view, Vector3 eye, float time)
    {
        var right = new Vector3(view.M11, view.M21, view.M31);
        var up = new Vector3(view.M12, view.M22, view.M32);
        var random = new Random(8);
        var veils = new List<(Vector3 Center, float Size, Color Color)>();
        for (var i = 0; i < _mist.Length / 6; i++)
        {
            var x = (((random.NextSingle() * 200) + (time * (0.5f + (random.NextSingle() * 0.7f)))) % 200) - 100;
            var isGorge = i % 3 == 0;
            var z = isGorge ? -32 + (random.NextSingle() * 28) : (random.NextSingle() * 215) + 5;
            var size = 9 + (random.NextSingle() * 13);
            var y = isGorge ? 2 + (random.NextSingle() * 20) : Land.GetHeight(x, z) + (size * 0.10f);
            // fades at both ends of its way, where the veil jumps back to the start
            var edge = Land.Ease(0, 25, 100 - MathF.Abs(x));
            veils.Add((new Vector3(x, y, z), size, new Color(random.NextSingle(), random.NextSingle(), random.NextSingle(), edge * (isGorge ? 0.75f : 0.42f))));
        }

        var corners = new List<VertexPositionColorTexture>(_mist.Length);
        foreach (var (center, size, color) in veils.OrderByDescending(veil => Vector3.DistanceSquared(veil.Center, eye)))
        {
            AddCard(corners, center - (up * size * 0.35f), right * size, up * size * 0.8f, color);
        }

        corners.CopyTo(_mist);
        DrawCards("Mist", _mist, corners.Count);
    }

    private static void AddCard(List<VertexPositionColorTexture> corners, Vector3 foot, Vector3 right, Vector3 up, Color color)
    {
        VertexPositionColorTexture a = new(foot - right, color, new(0, 1)), b = new(foot + right, color, new(1, 1));
        VertexPositionColorTexture c = new(foot + right + up, color, new(1, 0)), d = new(foot - right + up, color, new(0, 0));
        corners.AddRange([a, b, c, a, c, d]);
    }

    private void DrawCards(string technique, VertexPositionColorTexture[] corners, int count)
    {
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleList, corners, 0, count / 3);
    }

    private void DrawScreen(string technique)
    {
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, _screen, 0, 2);
    }

    private void Finish(float fade)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _device.SetRenderTarget(_small);
        Set("ColorMap", _scene!);
        _effect.Parameters["Texel"].SetValue(new Vector2(1f / _scene!.Width, 1f / _scene.Height));
        DrawScreen("Bright");
        for (var i = 0; i < 2; i++)
        {
            Blur(_small!, _other!, new Vector2((1f + i) / _small!.Width, 0));
            Blur(_other!, _small!, new Vector2(0, (1f + i) / _small!.Height));
        }

        _device.SetRenderTarget(null);
        Set("ColorMap", _scene);
        Set("NormalMap", _small!);
        Set("Fade", fade);
        DrawScreen("Finish");

        void Blur(RenderTarget2D from, RenderTarget2D to, Vector2 direction)
        {
            _device.SetRenderTarget(to);
            Set("ColorMap", from);
            _effect.Parameters["Direction"].SetValue(direction);
            DrawScreen("Blur");
        }
    }

    /// <summary>
    /// The images of one material.
    /// </summary>
    private sealed record Surface(Texture2D Color, Texture2D Relief, Texture2D Shine);
}
