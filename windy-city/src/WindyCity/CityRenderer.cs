using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace WindyCity;

/// <summary>
/// Draws the city, its train and its water, with the shadows of a soft sun.
/// </summary>
public sealed class CityRenderer : IDisposable
{
    private const int ShadowSize = 2048;

    // is fifty degrees high in the south-west, so that the streets that go north get some sun
    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(-0.42f, 0.78f, 0.5f));

    // are the marks of a pixel: the water seen through the road, the road seen through the pavement, and the water seen through the pavement
    private const int LowWater = 1;
    private const int Road = 2;
    private const int HighWater = 4;

    // paints each layer of the ground over the last one, without a depth: two flat layers at the same height would flicker
    private static readonly DepthStencilState s_paintRoad = CreateGround(Road, Road | LowWater, false);
    private static readonly DepthStencilState s_paintPavement = CreateGround(0, Road | HighWater, false);
    private static readonly DepthStencilState s_road = CreateGround(Road, Road | LowWater, true);
    private static readonly DepthStencilState s_pavement = CreateGround(0, Road | HighWater, true);

    // turns the mark over for each triangle of a fan, which leaves the inside of any outline marked
    private static readonly DepthStencilState s_markLowWater = CreateMark(LowWater, StencilOperation.Invert);
    private static readonly DepthStencilState s_markHighWater = CreateMark(HighWater, StencilOperation.Invert);
    private static readonly DepthStencilState s_markRoad = CreateMark(Road, StencilOperation.Replace);
    private static readonly Matrix s_up = Matrix.CreateTranslation(0, Pavement.Height, 0);

    private static readonly BlendState s_nothing = new() { ColorWriteChannels = ColorWriteChannels.None };
    private static readonly RasterizerState s_deck = new() { CullMode = CullMode.None, DepthBias = -0.00002f };

    /// <summary>
    /// Is the number of cars under which the shader darkens the road.
    /// </summary>
    public const int MostCars = 4;

    private readonly GraphicsDevice _device;
    private readonly Effect _effect;
    private readonly RenderTarget2D _nearMap;
    private readonly RenderTarget2D _farMap;
    private readonly Dictionary<string, Texture2D> _images = [];
    private readonly Dictionary<string, Vector3> _balances = [];
    private readonly List<Mesh> _solids;
    private readonly Dictionary<WallMaterial, List<Mesh>> _walls;
    private readonly List<Mesh> _leaves;
    private readonly List<Mesh> _fences;
    private readonly List<Mesh> _barriers;
    private readonly List<Mesh> _barrierParts;
    private readonly List<(Texture2D Image, List<Mesh> Meshes)> _props;
    private readonly List<Mesh> _grass;
    private readonly List<Mesh> _roads;
    private readonly List<Mesh> _track;
    private readonly List<Mesh> _decks;
    private readonly List<Mesh> _kerbs;
    private readonly List<Mesh> _kerbTops;
    private readonly List<Mesh> _trainCar;
    private readonly List<Mesh> _wheel;
    private readonly List<Mesh> _cabin;
    private readonly List<Mesh> _plane;
    private readonly List<Mesh> _water;
    private readonly List<Mesh> _holes;
    private readonly List<Mesh> _sky;
    private readonly Vector2[] _trainWay;
    private Matrix[] _train = [];

    public CityRenderer(GraphicsDevice device, string assets, CityBuilder city)
    {
        _device = device;
        _effect = new Effect(device, File.ReadAllBytes(Path.Combine(assets, "Shaders/City.mgfxo")));
        _nearMap = new RenderTarget2D(device, ShadowSize, ShadowSize, false, SurfaceFormat.Single, DepthFormat.Depth24);
        _farMap = new RenderTarget2D(device, ShadowSize, ShadowSize, false, SurfaceFormat.Single, DepthFormat.Depth24);
        foreach (var file in Directory.GetFiles(Path.Combine(assets, "Ground"), "*.jpg"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            _images[name] = Images.Load(device, file);
            if (name.EndsWith("_color", StringComparison.Ordinal))
            {
                _balances[name[..^"_color".Length]] = Images.GetBalance(_images[name]);
            }
        }

        _images["lamps"] = Images.PaintLamps(device, city.Lamps, CityBuilder.Border.Low, CityBuilder.Border.High);
        _images["leaves"] = Images.PaintLeaves(device);
        (_solids, _leaves, _grass) = (city.Solids.Build(device), city.Leaves.Build(device), city.Grass.Build(device));
        (_roads, _track, _decks) = (city.Roads.Build(device), city.Track.Build(device), city.Decks.Build(device));
        (_kerbs, _kerbTops) = (city.Kerbs.Build(device), city.KerbTops.Build(device));
        _fences = city.Fences.Build(device);
        (_barriers, _barrierParts) = (city.Barriers.Build(device), city.BarrierParts.Build(device));
        var white = new Texture2D(device, 1, 1);
        white.SetData([Color.White]);
        _images["white"] = white;
        _props = [.. city.Props.Groups.Select((group, i) =>
        {
            var image = group.Image is null ? white : _images[$"prop {i}"] = Images.Load(device, group.Image);
            return (image, group.Mesh.Build(device));
        })];
        _walls = city.Walls.ToDictionary(wall => wall.Key, wall => wall.Value.Build(device));
        _trainCar = CityBuilder.CreateTrainCar().Build(device);
        (_wheel, _cabin) = (NavyPier.CreateWheel().Build(device), NavyPier.CreateCabin().Build(device));
        Vector2[] land = [new(-3200, -3600), new(4200, -3600), new(4200, 3600), new(-3200, 3600)];
        _plane = Flat(land, 0, Color.White);
        _water = Flat(land, CityBuilder.WaterLevel, new Color(44, 66, 62));
        _holes = [.. city.Water.Select(CreateFan)];
        _sky = CreateSky();
        // follows the four sides of the Loop, on the outer track
        _trainWay = [.. Lines.Resample(Lines.Round([new(78.5f, 223), new(63, -754), new(-575.5f, -754), new(-559, 240.5f)], _ => 28, true), 1, true)];
        MoveTrain(0);
    }

    public Weather Weather { get; set; } = new(Sky.Sun, false);

    /// <summary>
    /// Gets or sets if the walls of the race stand beside the circuit.
    /// </summary>
    public bool HasBarriers { get; set; } = true;

    /// <summary>
    /// Gets the places of the cars of the elevated trains.
    /// </summary>
    public IEnumerable<Vector2> Train => _train.Select(car => new Vector2(car.Translation.X, car.Translation.Z));

    /// <summary>
    /// Moves the elevated trains along the Loop, which follow each other at the same distance.
    /// </summary>
    public void MoveTrain(float time)
    {
        const float speed = 8;
        const int trains = 4;
        const int cars = 6;
        _train =
        [
            .. Enumerable.Range(0, trains * cars).Select(car =>
            {
                var place = 2150 + (time * speed) + (car / cars * _trainWay.Length / (float)trains) - (car % cars * 14.9f);
                var (front, back) = (GetWay(place), GetWay(place - 10));
                return Matrix.CreateRotationY(Car.GetHeading(front - back)) * Matrix.CreateTranslation(MeshBuilder.At((front + back) / 2, CityBuilder.DeckHeight + 0.16f));
            })
        ];

        Vector2 GetWay(float place)
        {
            var index = (int)MathF.Floor(place);
            return Vector2.Lerp(_trainWay[index % _trainWay.Length], _trainWay[(index + 1) % _trainWay.Length], place - index);
        }
    }

    public void Draw(Matrix view, Matrix projection, Vector3 eye, Vector3 focus, Vector3 forward, IReadOnlyList<(CarView View, CarPose Pose)> cars, float time, LifeView? lifeView = null, CityLife? life = null)
    {
        var near = CreateShadow(focus, 26);
        var far = CreateShadow(focus + (forward * 170), 300);
        DrawShadows(_nearMap, near, cars, new Vector2(focus.X, focus.Z), lifeView, life);
        DrawShadows(_farMap, far, []);
        _device.SetRenderTarget(null);
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Gray, 1, 0);

        // turns around the eye only, and lets the shader move the city to it
        _effect.Parameters["ViewProjection"].SetValue((view with { Translation = Vector3.Zero }) * projection);
        _effect.Parameters["Origin"].SetValue(eye);
        _effect.Parameters["Eye"].SetValue(eye);
        _effect.Parameters["SunDirection"].SetValue(s_sun);
        _effect.Parameters["SunColor"].SetValue(Weather.SunColor);
        SetWeather();
        _effect.Parameters["Time"].SetValue(time);
        _effect.Parameters["NearShadow"].SetValue(near);
        _effect.Parameters["FarShadow"].SetValue(far);
        _effect.Parameters["NearMap"].SetValue(_nearMap);
        _effect.Parameters["FarMap"].SetValue(_farMap);
        _device.RasterizerState = RasterizerState.CullNone;
        _device.BlendState = BlendState.Opaque;

        _device.DepthStencilState = DepthStencilState.None;
        Draw("Sky", _sky, Matrix.CreateTranslation(eye));

        var frustum = new BoundingFrustum(view * projection);
        _device.BlendState = s_nothing;
        _device.DepthStencilState = s_markLowWater;
        Draw("Mask", _holes, Matrix.Identity);
        _device.DepthStencilState = s_markHighWater;
        Draw("Mask", _holes, s_up);
        // cuts the roads out of the pavement at its own height, so that the eye looks down into them
        _device.DepthStencilState = s_markRoad;
        Draw("Mask", _roads.Concat(_track), s_up);

        _device.BlendState = BlendState.Opaque;
        // puts the missing cars far away, because the shader always reads four
        _effect.Parameters["CarPlaces"].SetValue([.. Enumerable.Range(0, MostCars).Select(i => i < cars.Count ? cars[i].Pose.Place : new Vector3(90_000))]);
        _effect.Parameters["CarForwards"].SetValue([.. Enumerable.Range(0, MostCars).Select(i => i < cars.Count ? cars[i].Pose.Forward : Vector3.Forward)]);
        _device.DepthStencilState = s_paintPavement;
        SetGround("concrete_pavement", 3.2f, new Vector3(0.84f, 0.83f, 0.8f));
        Draw("Ground", _plane, s_up);
        SetGround("leafy_grass", 3, new Vector3(0.34f, 0.5f, 0.24f));
        Draw("Ground", _grass, s_up);
        SetGround("concrete_pavement", 3.2f, new Vector3(1.25f, 1.23f, 1.18f));
        Draw("Ground", _kerbTops, s_up);
        _device.DepthStencilState = s_paintRoad;
        // darkens any gap under the kerbs without the cost of a real surface
        Draw("Mask", _plane, Matrix.Identity);
        SetGround("asphalt_02", 3.4f, new Vector3(0.62f));
        Draw("Ground", _roads, Matrix.Identity);
        SetGround("asphalt_02", 2.6f, new Vector3(0.46f));
        Draw("Ground", _track, Matrix.Identity);
        // paints the kerbs with the road, without a depth, because their edges flicker against the two levels of the ground
        SetWall(WallMaterial.Metal);
        Draw("City", See(_kerbs), Matrix.Identity);

        // gives the ground its depth at once, now that it is painted
        _device.BlendState = s_nothing;
        _device.DepthStencilState = s_road;
        Draw("Mask", _plane, Matrix.Identity);
        _device.DepthStencilState = s_pavement;
        Draw("Mask", _plane, s_up);

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        Draw("Water", _water, Matrix.Identity);
        _device.RasterizerState = s_deck;
        SetGround("asphalt_02", 3.4f, new Vector3(0.62f));
        Draw("Ground", _decks, Matrix.Identity);
        _device.RasterizerState = RasterizerState.CullNone;

        // draws the simple models first and near things before far ones, because the windows and the leaves cost much for a pixel that is hidden later
        var props = _props.SelectMany(prop => See(prop.Meshes).Select(mesh => (prop.Image, Mesh: mesh, Ring: (int)(GetDistance(mesh.Bounds, eye) / 150))));
        foreach (var group in props.GroupBy(prop => (prop.Ring, prop.Image)).OrderBy(group => group.Key.Ring))
        {
            _effect.Parameters["ColorMap"].SetValue(group.Key.Image);
            Draw("Prop", group.Select(prop => prop.Mesh), Matrix.Identity);
        }

        foreach (var (material, meshes) in _walls)
        {
            SetWall(material);
            Draw("City", See(meshes), Matrix.Identity);
        }

        if (HasBarriers)
        {
            SetWall(WallMaterial.Concrete);
            Draw("City", See(_barriers), Matrix.Identity);
        }

        SetWall(WallMaterial.Metal);
        if (HasBarriers)
        {
            Draw("City", See(_barrierParts), Matrix.Identity);
        }

        Draw("City", See(_solids), Matrix.Identity);
        foreach (var world in _train.Where(world => frustum.Intersects(new BoundingSphere(world.Translation, 10))))
        {
            Draw("City", _trainCar, world);
        }

        if (frustum.Intersects(new BoundingSphere(NavyPier.Axle, 32)))
        {
            Draw("City", _wheel, NavyPier.GetWheel(time));
            foreach (var cabin in NavyPier.GetCabins(time))
            {
                Draw("City", _cabin, cabin);
            }
        }

        var ground = new Vector2(eye.X, eye.Z);
        if (life is not null)
        {
            lifeView?.Draw(_effect, life, ground, frustum, _images["white"]);
        }

        _effect.Parameters["ColorMap"].SetValue(_images["leaves"]);
        Draw("Leaves", See(_leaves), Matrix.Identity);
        // draws the fence after what is seen through it
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        if (HasBarriers)
        {
            Draw("Fence", See(_fences), Matrix.Identity);
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        if (life is not null)
        {
            lifeView?.DrawNear(_effect, life, ground, frustum, Weather.HasLights);
        }

        // starts with the far cars, which are seen through the windows of the near ones
        foreach (var (car, pose) in cars.Where(car => frustum.Intersects(GetBounds(car.Pose))).OrderByDescending(car => Vector3.DistanceSquared(car.Pose.Place, eye)))
        {
            car.Draw(_effect, pose, Weather.HasLights);
        }

        IEnumerable<Mesh> See(IEnumerable<Mesh> meshes)
        {
            return meshes.Where(mesh => frustum.Intersects(mesh.Bounds)).OrderBy(mesh => Vector3.DistanceSquared(Vector3.Clamp(eye, mesh.Bounds.Min, mesh.Bounds.Max), eye));
        }
    }

    public void Dispose()
    {
        foreach (var mesh in new[] { _solids, _leaves, _fences, _barriers, _barrierParts, _grass, _roads, _track, _decks, _kerbs, _kerbTops, _trainCar, _wheel, _cabin, _plane, _water, _holes, _sky }.Concat(_walls.Values).Concat(_props.Select(prop => prop.Meshes)).SelectMany(list => list))
        {
            mesh.Dispose();
        }

        // leaves the images of the models, because the cars of the player go on with them in another city
        foreach (var image in _images.Values.Where(image => !Images.IsShared(image)))
        {
            image.Dispose();
        }

        _nearMap.Dispose();
        _farMap.Dispose();
        _effect.Dispose();
    }

    /// <summary>
    /// Lets a part of the ground draw only where the picture has the right marks.
    /// </summary>
    private static DepthStencilState CreateGround(int marks, int mask, bool hasDepth)
    {
        return new DepthStencilState
        {
            DepthBufferEnable = hasDepth,
            DepthBufferWriteEnable = hasDepth,
            StencilEnable = true,
            StencilFunction = CompareFunction.Equal,
            ReferenceStencil = marks,
            StencilMask = mask
        };
    }

    private static DepthStencilState CreateMark(int mark, StencilOperation operation)
    {
        return new DepthStencilState
        {
            DepthBufferEnable = false,
            DepthBufferWriteEnable = false,
            StencilEnable = true,
            StencilPass = operation,
            ReferenceStencil = mark,
            StencilWriteMask = mark
        };
    }

    private static BoundingSphere GetBounds(CarPose pose)
    {
        return new BoundingSphere(pose.Place + Vector3.Up, 3);
    }

    /// <summary>
    /// Looks at a place from the sun.
    /// </summary>
    private static Matrix CreateShadow(Vector3 focus, float radius)
    {
        var turn = Matrix.CreateLookAt(Vector3.Zero, -s_sun, Vector3.Up);
        var place = Vector3.Transform(focus, turn);
        // moves by whole pixels of the map, or the shadows would tremble while the car drives
        var pixel = 2 * radius / ShadowSize;
        place = new Vector3(MathF.Floor(place.X / pixel) * pixel, MathF.Floor(place.Y / pixel) * pixel, place.Z);
        return turn * Matrix.CreateOrthographicOffCenter(
            place.X - radius, place.X + radius, place.Y - radius, place.Y + radius, -place.Z - 900, -place.Z + 600);
    }

    private void DrawShadows(RenderTarget2D map, Matrix projection, IReadOnlyList<(CarView View, CarPose Pose)> cars, Vector2 focus = default, LifeView? lifeView = null, CityLife? life = null)
    {
        _device.SetRenderTarget(map);
        _device.Clear(Color.White);
        if (!Weather.HasShadows)
        {
            // leaves the map empty, because a closed sky throws no shadow
            return;
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.Parameters["ViewProjection"].SetValue(projection);
        _effect.Parameters["Origin"].SetValue(Vector3.Zero);
        var frustum = new BoundingFrustum(projection);
        Draw("Depth", _walls.Values.SelectMany(meshes => meshes).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        Draw("Depth", _props.SelectMany(prop => prop.Meshes).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        if (HasBarriers)
        {
            Draw("Depth", _barriers.Concat(_barrierParts).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        }

        Draw("Depth", _solids.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        foreach (var world in _train.Where(world => frustum.Intersects(new BoundingSphere(world.Translation, 10))))
        {
            Draw("Depth", _trainCar, world);
        }

        foreach (var (car, pose) in cars.Where(car => frustum.Intersects(GetBounds(car.Pose))))
        {
            car.DrawDepth(_effect, pose);
        }

        if (life is not null)
        {
            lifeView?.DrawDepth(_effect, life, focus, frustum);
        }

        _effect.Parameters["ColorMap"].SetValue(_images["leaves"]);
        Draw("LeafDepth", _leaves.Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
    }

    private static float GetDistance(BoundingBox box, Vector3 place)
    {
        return Vector3.Distance(Vector3.Clamp(place, box.Min, box.Max), place);
    }

    private void Draw(string technique, IEnumerable<Mesh> meshes, Matrix world)
    {
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.Parameters["World"].SetValue(world);
        _effect.CurrentTechnique.Passes[0].Apply();
        foreach (var mesh in meshes)
        {
            mesh.Draw();
        }
    }

    private void SetWeather()
    {
        _effect.Parameters["SunGlow"].SetValue(Weather.SunGlow);
        _effect.Parameters["SkyLow"].SetValue(Weather.SkyLow);
        _effect.Parameters["SkyHigh"].SetValue(Weather.SkyHigh);
        _effect.Parameters["CloudColor"].SetValue(Weather.CloudColor);
        _effect.Parameters["CloudCover"].SetValue(Weather.CloudCover);
        _effect.Parameters["AmbientLow"].SetValue(Weather.AmbientLow);
        _effect.Parameters["AmbientHigh"].SetValue(Weather.AmbientHigh);
        _effect.Parameters["Fog"].SetValue(Weather.Fog);
        _effect.Parameters["Daylight"].SetValue(Weather.Daylight);
        _effect.Parameters["Wetness"].SetValue(Weather.Wetness);
        _effect.Parameters["SnowCover"].SetValue(Weather.SnowCover);
        _effect.Parameters["Night"].SetValue(Weather.IsNight ? 1f : 0f);
        var (low, high) = CityBuilder.Border;
        _effect.Parameters["LampArea"].SetValue(new Vector4(low.X, low.Y, 1 / (high.X - low.X), 1 / (high.Y - low.Y)));
        _effect.Parameters["LampMap"].SetValue(_images["lamps"]);
    }

    /// <summary>
    /// Takes the images of a material. Metal has none, because it is smooth.
    /// </summary>
    private void SetWall(WallMaterial material)
    {
        // gives the real size of each image, in meters
        var (image, size) = material switch
        {
            WallMaterial.Brick => ("brick_wall_11", 4f),
            WallMaterial.Stone => ("sandstone_blocks_08", 3f),
            WallMaterial.Granite => ("granite_tile_04", 2f),
            WallMaterial.Concrete => ("concrete_wall_008", 2.7f),
            _ => ("", 1f)
        };
        if (image.Length > 0)
        {
            SetGround(image, size, _balances[image]);
        }

        _effect.Parameters["HasMap"].SetValue(image.Length > 0 ? 1f : 0f);
    }

    private void SetGround(string image, float size, Vector3 tint)
    {
        _effect.Parameters["ColorMap"].SetValue(_images[$"{image}_color"]);
        _effect.Parameters["NormalMap"].SetValue(_images[$"{image}_normal"]);
        _effect.Parameters["RoughMap"].SetValue(_images[$"{image}_rough"]);
        _effect.Parameters["Tile"].SetValue(size);
        _effect.Parameters["Tint"].SetValue(tint);
    }

    private List<Mesh> Flat(IReadOnlyList<Vector2> outline, float height, Color color)
    {
        var builder = new MeshBuilder(100_000);
        builder.Quad(
            MeshBuilder.At(outline[0], height), MeshBuilder.At(outline[1], height), MeshBuilder.At(outline[2], height), MeshBuilder.At(outline[3], height),
            Vector3.Up, color, Vector4.Zero);
        return builder.Build(_device);
    }

    private Mesh CreateFan(Vector2[] ring)
    {
        CityVertex[] corners = [.. ring.Select(point => new CityVertex(MeshBuilder.At(point), Vector3.Up, point, Color.White, Vector4.Zero))];
        int[] fan = [.. Enumerable.Range(1, ring.Length - 2).SelectMany(i => new[] { 0, i, i + 1 })];
        var vertices = new VertexBuffer(_device, typeof(CityVertex), corners.Length, BufferUsage.WriteOnly);
        var indices = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, fan.Length, BufferUsage.WriteOnly);
        vertices.SetData(corners);
        indices.SetData(fan);
        return new Mesh(vertices, indices, default);
    }

    private List<Mesh> CreateSky()
    {
        const float size = 1000;
        var builder = new MeshBuilder(100_000);
        foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitX, -Vector3.UnitY, -Vector3.UnitZ })
        {
            var right = new Vector3(axis.Y, axis.Z, axis.X);
            var up = Vector3.Cross(axis, right);
            builder.Quad((axis - right - up) * size, (axis + right - up) * size, (axis + right + up) * size, (axis - right + up) * size, axis, Color.White, Vector4.Zero);
        }

        return builder.Build(_device);
    }
}
