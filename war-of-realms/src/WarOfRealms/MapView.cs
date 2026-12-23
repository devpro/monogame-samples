using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;
using SampleKit.Models;

namespace WarOfRealms;

/// <summary>
/// Shows the map: the land, the towns, the armies that walk and the company.
/// </summary>
public sealed class MapView : IDisposable
{
    public static readonly Vector3 Ambient = new(0.5f, 0.5f, 0.56f);
    public static readonly Vector3 Sun = new(0.52f, 0.48f, 0.42f);
    public static readonly Vector3 SunDirection = new(0.5f, -1, -0.45f);
    public static readonly Color Sea = new(36, 52, 68);

    private const int BuildingSide = 3;
    private const int ArmySide = 1;
    private const int CompanySide = 2;
    private const float MarchTime = 0.6f;

    private static readonly HashSet<string> s_hiddenParts =
    [
        "1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Spike_Shield", "1H_Axe_Offhand", "Barbarian_Round_Shield", "1H_Axe", "Mug",
        "Spellbook", "Spellbook_open", "1H_Wand", "Knife_Offhand", "2H_Crossbow", "Knife", "Throwable"
    ];

    private readonly GraphicsDevice _device;
    private readonly ModelRenderer _renderer;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly LandMesh _land;
    private readonly Dictionary<RealmKind, (Animator Idle, Animator Walk)> _figures = [];
    private readonly (Animator Idle, Animator Walk) _hero;
    private readonly GltfModel _blade;
    private readonly Texture2D _atlas;
    private readonly Texture2D[] _grounds;
    private readonly Texture2D _greyTexture;
    private readonly Texture2D _darkTexture;
    private War _war;
    private (RealmKind Owner, int Soldiers)[] _shown = [];
    private WarEvent? _march;
    private float _marchTime;
    private Vector2 _company;
    private float _time;

    public MapView(GraphicsDevice device, War war)
    {
        _device = device;
        _renderer = new ModelRenderer(device);
        _renderer.SetLight(Ambient, Sun, SunDirection);
        _land = new LandMesh(device, _renderer, GetModel, war.Board);
        foreach (var (kind, name) in ((RealmKind, string)[])[(RealmKind.Aldermark, "heroes/Knight"), (RealmKind.Skarholm, "heroes/Barbarian"),
            (RealmKind.Solmere, "heroes/Mage"), (RealmKind.Free, "heroes/Rogue"), (RealmKind.Hollow, "skeletons/Skeleton_Warrior")])
        {
            _figures[kind] = CreateFigure($"{name}.glb");
        }

        _hero = CreateFigure("heroes/Rogue_Hooded.glb");
        _blade = GetModel("skeletons/Skeleton_Blade.gltf");
        _atlas = _renderer.GetTexture(GetModel("medieval/hex_grass.gltf").Parts[0].Image);
        _greyTexture = Repaint(_atlas, new Vector3(1.05f, 1, 0.92f), 0.75f);
        _darkTexture = Repaint(_atlas, new Vector3(0.62f, 0.55f, 0.72f), 0.55f);
        // paints the land itself, because a border alone does not show who holds a region
        _grounds =
        [
            Repaint(_atlas, new Vector3(0.56f, 0.86f, 1.3f), 0.72f), Repaint(_atlas, new Vector3(0.66f, 0.98f, 0.72f), 0.45f),
            Repaint(_atlas, new Vector3(0.94f, 0.92f, 0.86f), 0.88f), Repaint(_atlas, new Vector3(0.86f, 0.5f, 0.5f), 0.72f)
        ];
        _war = war;
        Show(war);
    }

    public static IReadOnlyList<int> UsedSides { get; } = [BuildingSide, ArmySide, CompanySide];

    public Vector3 Target { get; set; } = new(25, 0, 14);

    public float Distance { get; set; } = 40;

    public Matrix View => Matrix.CreateLookAt(Target + (new Vector3(0, 0.84f, 0.54f) * Distance), Target, Vector3.Up);

    public Vector3 CompanyPlace => ToWorld(_company);

    /// <summary>
    /// Tells if an army walks on the map. The next order waits for its end.
    /// </summary>
    public bool IsBusy => _march is not null;

    /// <summary>
    /// Gets the color of a side as the player sees it: blue is always the player, green an ally and red the enemy.
    /// </summary>
    public Color GetColor(RealmKind realm)
    {
        return realm == _war.Player ? new Color(78, 140, 220) : realm switch
        {
            RealmKind.Hollow => new Color(194, 80, 80),
            RealmKind.Free => new Color(172, 168, 158),
            _ => new Color(96, 170, 96)
        };
    }

    public static Vector3 GetArmyPlace(Region region)
    {
        return ToWorld(Board.GetPosition(Board.GetNeighbor(region.Center, ArmySide)));
    }

    /// <summary>
    /// Gets the place above the town, where the arrow of the cursor points.
    /// </summary>
    public static Vector3 GetMarkerPlace(Region region)
    {
        return ToWorld(Board.GetPosition(region.Center)) + new Vector3(0, region.IsCapital ? 3.9f : 2.1f, 0);
    }

    /// <summary>
    /// Shows a war as it is, without a walk.
    /// </summary>
    public void Show(War war)
    {
        _war = war;
        _march = null;
        _company = GetCompanyPlace(war.Company.Region);
        _shown = [.. war.Provinces.Select(province => (province.Owner, province.Soldiers))];
    }

    public (RealmKind Owner, int Soldiers) GetShown(int region)
    {
        return _shown[region];
    }

    public void Start(WarEvent march)
    {
        _march = march;
        _marchTime = 0;
        _shown[march.From] = (_war.Provinces[march.From].Owner, _war.Provinces[march.From].Soldiers);
    }

    /// <summary>
    /// Moves the figures, and gives the march that just ended.
    /// </summary>
    public WarEvent? Update(float elapsed, float speed)
    {
        _time += elapsed;
        foreach (var (idle, walk) in _figures.Values.Append(_hero))
        {
            idle.Update(elapsed);
            walk.Update(elapsed);
        }

        var place = GetCompanyPlace(_war.Company.Region);
        var way = place - _company;
        _company = way.Length() < 5 * elapsed ? place : _company + (Vector2.Normalize(way) * 5 * elapsed);

        _marchTime += elapsed * speed;
        if (_march is { } march && _marchTime < MarchTime)
        {
            return null;
        }

        var ended = _march;
        _march = null;
        for (var i = 0; i < _shown.Length; i++)
        {
            _shown[i] = (_war.Provinces[i].Owner, _war.Provinces[i].Soldiers);
        }

        return ended;
    }

    public void Draw(Matrix projection, Shapes shapes, int cursor, int selected, IReadOnlyCollection<int> targets)
    {
        var view = View;
        // lights the whole region of the cursor, because a border alone is easy to miss
        _land.Draw(view, projection, region => GetTint(region) * (region == cursor ? 1.4f : 1),
            (region, texture) => texture == _atlas ? _grounds[GetSide(_shown[region].Owner)] : texture);
        _renderer.Begin(view, projection);
        foreach (var region in _war.Board.Regions)
        {
            DrawTown(region);
            DrawArmy(region);
        }

        DrawMarch();
        DrawCompany();
        _renderer.Replacement = null;

        shapes.Begin(view, projection);
        DrawSea(shapes);
        DrawBorders(shapes, cursor, selected, targets);
        foreach (var region in _war.Board.ShardPlaces.Where(region => !_war.Company.Shards.Contains(region.Index)))
        {
            DrawStar(shapes, ToWorld(Board.GetPosition(region.Center)) + new Vector3(-1.1f, 1.7f, 0), 0.55f);
        }

        var well = ToWorld(Board.GetPosition(_war.Board.StarWell.Center));
        for (var i = 0; i < _war.Company.Shards.Count; i++)
        {
            var angle = (_time * 0.6f) + (i * MathHelper.TwoPi / War.ShardCount);
            DrawStar(shapes, ToWorld(_company) + new Vector3(MathF.Cos(angle) * 0.5f, 1.5f, MathF.Sin(angle) * 0.5f), 0.13f);
        }

        shapes.End();
        shapes.BlendState = BlendState.AlphaBlend;
        shapes.Begin(view, projection);
        // breathes slowly, because a quick change of light tires the eyes
        shapes.Disc(well + new Vector3(0, 0.05f, 0), 0.95f + (0.05f * MathF.Sin(_time * 0.8f)), new Color(150, 190, 210) * 0.6f, Color.Transparent);
        shapes.End();
        shapes.BlendState = BlendState.Opaque;
    }

    public void Dispose()
    {
        _land.Dispose();
        _greyTexture.Dispose();
        foreach (var ground in _grounds)
        {
            ground.Dispose();
        }

        _darkTexture.Dispose();
        _renderer.Dispose();
    }

    private static Vector3 ToWorld(Vector2 position)
    {
        return new Vector3(position.X, 0, position.Y);
    }

    private static void DrawStar(Shapes shapes, Vector3 center, float size)
    {
        var color = new Color(238, 214, 150);
        shapes.Pyramid(center, new Vector3(size, size * 1.2f, size), color);
        shapes.Pyramid(Matrix.CreateRotationX(MathHelper.Pi) * Matrix.CreateTranslation(center), new Vector3(size, size * 1.2f, size), color);
    }

    private Vector2 GetCompanyPlace(int region)
    {
        return Board.GetPosition(Board.GetNeighbor(_war.Board.Regions[region].Center, CompanySide));
    }

    private (Animator Idle, Animator Walk) CreateFigure(string name)
    {
        var walk = new Animator(GetModel(name), "Walking_A");
        return (new Animator(GetModel(name), "Idle"), walk);
    }

    private GltfModel GetModel(string name)
    {
        if (!_models.TryGetValue(name, out var model))
        {
            model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", name));
            _models[name] = model;
        }

        return model;
    }

    private Texture2D Repaint(Texture2D source, Vector3 tint, float greyness)
    {
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        for (var i = 0; i < pixels.Length; i++)
        {
            var color = pixels[i].ToVector3();
            var grey = new Vector3(Vector3.Dot(color, new Vector3(0.3f, 0.59f, 0.11f)));
            pixels[i] = new Color(Vector3.Lerp(color, grey, greyness) * tint);
        }

        var texture = new Texture2D(_device, source.Width, source.Height);
        texture.SetData(pixels);
        return texture;
    }

    private Vector3 GetTint(int region)
    {
        return new Vector3(_war.Board.Regions[region].Home == RealmKind.Hollow ? 0.72f : 0.9f);
    }

    private int GetSide(RealmKind owner)
    {
        return owner == _war.Player ? 0 : owner switch { RealmKind.Free => 2, RealmKind.Hollow => 3, _ => 1 };
    }

    private void DrawTown(Region region)
    {
        var owner = _shown[region.Index].Owner;
        var place = ToWorld(Board.GetPosition(region.Center));
        if (region == _war.Board.StarWell)
        {
            DrawModel("halloween/shrine_candles.gltf", 0.62f, place);
        }
        else if (region is { Home: RealmKind.Hollow, IsCapital: false })
        {
            DrawModel("halloween/crypt.gltf", 0.2f, place);
        }
        else
        {
            var name = region.IsCapital ? "castle" : ((string[])["home_B", "church", "market", "tavern"])[region.Index % 4];
            DrawBuilding(name, owner, 0.95f, place);
        }

        var building = _war.Provinces[region.Index].Building;
        if (building != Building.None)
        {
            var name = building switch { Building.Mill => "windmill", Building.Barracks => "barracks", _ => "tower_A" };
            var lift = building == Building.Mill ? 0.5f : 0;
            DrawBuilding(name, owner, 0.95f, ToWorld(Board.GetPosition(Board.GetNeighbor(region.Center, BuildingSide))) + new Vector3(0, lift, 0));
        }
    }

    private void DrawBuilding(string name, RealmKind owner, float scale, Vector3 place)
    {
        var color = GetSide(owner) switch { 1 => "green", 3 => "red", _ => "blue" };
        _renderer.Replacement = owner switch { RealmKind.Hollow => _darkTexture, RealmKind.Free => _greyTexture, _ => null };
        DrawModel($"medieval/building_{name}_{color}.gltf", scale, place);
        _renderer.Replacement = null;
    }

    private void DrawModel(string name, float scale, Vector3 place)
    {
        var model = GetModel(name);
        _renderer.Draw(model, model.RestMatrices, Matrix.CreateScale(scale) * Matrix.CreateTranslation(place));
    }

    private void DrawArmy(Region region)
    {
        var (owner, soldiers) = _shown[region.Index];
        DrawFigures(owner, soldiers, GetArmyPlace(region), 0, _figures[owner].Idle);
    }

    private void DrawMarch()
    {
        if (_march is not { } march)
        {
            return;
        }

        var (from, to) = (GetArmyPlace(_war.Board.Regions[march.From]), GetArmyPlace(_war.Board.Regions[march.To]));
        var way = to - from;
        // stops before the defenders
        var end = march.Kind == WarEventKind.March ? to : to - (Vector3.Normalize(way) * 0.9f);
        var place = Vector3.Lerp(from, end, MathHelper.SmoothStep(0, 1, _marchTime / MarchTime));
        DrawFigures(march.Realm, march.Soldiers, place, MathF.Atan2(way.X, way.Z), _figures[march.Realm].Walk);
    }

    private void DrawCompany()
    {
        if (!_war.Company.IsAlive)
        {
            return;
        }

        var way = GetCompanyPlace(_war.Company.Region) - _company;
        var isWalking = way.LengthSquared() > 0.001f;
        DrawFigure(isWalking ? _hero.Walk : _hero.Idle, ToWorld(_company), isWalking ? MathF.Atan2(way.X, way.Y) : 0, 0.62f);
    }

    private void DrawFigures(RealmKind realm, int soldiers, Vector3 place, float yaw, Animator animator)
    {
        // shows a larger army with more figures, but the number tells the exact strength
        var places = soldiers >= 10 ? (Vector2[])[new(0, 0.35f), new(-0.55f, -0.25f), new(0.55f, -0.25f)] : soldiers >= 4 ? [new(-0.38f, 0), new(0.38f, 0)] : [Vector2.Zero];
        foreach (var offset in places)
        {
            var world = DrawFigure(animator, place + new Vector3(offset.X, 0, offset.Y), yaw, 0.6f);
            if (realm == RealmKind.Hollow)
            {
                _renderer.Draw(_blade, _blade.RestMatrices, animator.Matrices[animator.Model.FindNode("handslot.r")] * world);
            }
        }
    }

    private Matrix DrawFigure(Animator animator, Vector3 place, float yaw, float scale)
    {
        var world = Matrix.CreateScale(scale) * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(place);
        _renderer.Draw(animator.Model, animator.Matrices, world, s_hiddenParts);
        return world;
    }

    private void DrawSea(Shapes shapes)
    {
        shapes.Quad(new Vector3(-90, -0.22f, -70), new Vector3(140, -0.22f, -70), new Vector3(140, -0.22f, 90), new Vector3(-90, -0.22f, 90), Sea);
    }

    private void DrawBorders(Shapes shapes, int cursor, int selected, IReadOnlyCollection<int> targets)
    {
        const float corner = Board.RowStep / 3;
        foreach (var hex in Board.GetHexes().Where(hex => _war.Board.GetRegion(hex) >= 0))
        {
            var region = _war.Board.GetRegion(hex);
            var isMarked = region == cursor || region == selected || targets.Contains(region);
            var color = region == selected ? new Color(240, 226, 190) : region == cursor ? Color.White
                : targets.Contains(region) ? new Color(244, 214, 96) : GetColor(_shown[region].Owner);
            var center = ToWorld(Board.GetPosition(hex)) + new Vector3(0, region == cursor ? 0.07f : isMarked ? 0.05f : 0.03f, 0);
            for (var side = 0; side < 6; side++)
            {
                if (_war.Board.GetRegion(Board.GetNeighbor(hex, side)) == region)
                {
                    continue;
                }

                var turn = Matrix.CreateRotationY(-side * MathHelper.Pi / 3);
                var inner = region == cursor ? 0.7f : isMarked ? 0.8f : 0.88f;
                var (a, b) = (Vector3.Transform(new Vector3(0.99f, 0, -corner), turn), Vector3.Transform(new Vector3(0.99f, 0, corner), turn));
                shapes.Quad(center + a, center + b, center + (b * inner), center + (a * inner), color);
            }
        }
    }
}
