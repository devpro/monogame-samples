using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace PlanetHopper;

public sealed partial class PlanetHopperGame : SampleGame
{
    private static readonly Vector3 s_sunWay = new(-0.5f, -1, -0.35f);

    private const float HeroScale = 0.62f;
    private const float MouseSpeed = 0.0024f;
    private const float StickSpeed = 2.6f;
    private const float FogStart = 45;
    private const float FogEnd = 150;

    private static readonly HashSet<string> s_hiddenParts = ["Knife", "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Throwable"];

    private static readonly Color s_help = new(210, 205, 220);
    private static readonly string[] s_pauseItems = ["Go on", "Start again", "Picture", "Back to the planets"];

    private static readonly OfferKind[] s_offers = Enum.GetValues<OfferKind>();

    private readonly SaveFile? _save;
    private readonly bool _isSilent;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly List<Particle> _particles = [];
    private readonly List<Piece> _farRocks = [];
    private Adventure _adventure;
    private FollowCamera _camera;
    private ModelRenderer _renderer = null!;
    private Animator _animator = null!;
    private CreatureView _creatures = null!;
    private BossView _bosses = null!;
    private Facets _facets = null!;
    private LightView _lights = null!;
    private WaterView? _water;
    private Flora? _flora;
    private HopperSounds? _sounds;
    private int _hand;
    private readonly Dictionary<PlanetKind, Texture2D> _grounds = [];
    private Screen _screen;
    private int _world;
    private int _row;
    private int _pauseItem;
    private int _offer;
    private bool _wasStickUsed;
    private bool _wasStickAside;
    private float _growTime;
    private float _hintTime;
    private float _time;
    private float _landTime;
    private float _amberShare;
    private float _swim;

    public PlanetHopperGame(SampleOptions options)
        : base("Planet Hopper", options)
    {
        LeavesOnEscape = false;
        HoldsMouse = true;
        _isSilent = options.IsScripted;
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.B, Keys.E);
        Input.Map(Buttons.RightTrigger, Keys.F);
        Input.Map(Buttons.RightShoulder, Keys.F);
        Input.Map(Buttons.LeftTrigger, Keys.R);
        Input.Map(Buttons.LeftShoulder, Keys.R);
        // leaves the file of the player alone in a scripted run, which must always show the same game
        _save = options.IsScripted ? null : SaveFile.CreateDefault();
        var backpack = _save?.Load() ?? new Backpack();
        // proposes the first level that is not finished
        Travel((Level.All.FirstOrDefault(level => backpack.GetRecord(level.Kind) is null) ?? Level.All[0]).Kind, backpack);
        ChooseLevel(_adventure.Level);
    }

    private enum Screen
    {
        Planets,
        Flight,
        Pause,
        Stall
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        _creatures = new CreatureView(Shapes);
        _bosses = new BossView(Shapes);
        _facets = new Facets(Shapes);
        _lights = new LightView(Shapes);
        // lets the lamps and the crystals light the air, and leaves the pale things as they are
        (Stage.Glow, Stage.GlowStart) = (0.55f, 0.86f);
        _sounds = _isSilent ? null : new HopperSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        _animator = new Animator(GetModel("hero/Rogue_Hooded.glb"), "Idle");
        _hand = _animator.Model.FindNode("handslot.r");
    }

    protected override void UnloadContent()
    {
        _save?.Save(_adventure.Backpack);
        _sounds?.Dispose();
        foreach (var ground in _grounds.Values)
        {
            ground.Dispose();
        }

        _water?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        switch (_screen)
        {
            case Screen.Planets:
                ChooseFlight();
                Animate(elapsed);
                break;
            case Screen.Pause:
                Pause();
                break;
            case Screen.Stall:
                Shop();
                break;
            default:
                Fly(elapsed);
                break;
        }

        if (_screen != Screen.Flight)
        {
            _sounds?.StopSteps();
        }

        _amberShare = MathHelper.Lerp(_amberShare, _adventure.Course.IsAmberMoon ? 1 : 0, 1 - MathF.Exp(-5 * elapsed));
        ShowEvents();
    }

    protected override Sun? GetSun()
    {
        // is weaker under the water, which spreads the light
        return new Sun(s_sunWay, ViewFocus, 40, _adventure.Course.Gorge is null ? 0.5f : 0.35f);
    }

    protected override void DrawWorld()
    {
        var view = Matrix.CreateLookAt(ViewPosition, ViewFocus, Vector3.Up);
        var projection = CreateProjection(60, 0.15f, 260);
        var sky = GetSky();
        var mist = GetFog();
        Stage.DrawSky(sky, view, projection);
        if (!IsUnderWater)
        {
            DrawMountains(view, projection);
            DrawFarLights(view, projection);
        }

        PrepareLevel();
        _renderer.Begin(view, projection);
        _renderer.SetFog(mist.Color, mist.Start, mist.End);
        var sun = s_sunWay;
        // keeps the ground darker than the rest, because its bright orange fills the screen and tires the eyes
        _renderer.SetLight(new Vector3(0.34f, 0.4f, 0.6f), new Vector3(0.36f, 0.36f, 0.34f), sun);
        _renderer.Replacement = GetGround(_adventure.Planet);
        _renderer.Grain = 0.3f;
        foreach (var piece in _adventure.Course.Pieces.Concat(_farRocks).Where(piece => IsGround(piece) && IsNear(piece) && !IsUnderCliffs))
        {
            DrawPiece(piece);
        }

        _renderer.Replacement = null;
        _renderer.Grain = 0;

        _renderer.SetLight(new Vector3(0.5f, 0.48f, 0.6f), new Vector3(0.62f, 0.5f, 0.4f), sun);
        foreach (var piece in _adventure.Course.Pieces.Where(piece => !IsGround(piece) && IsNear(piece)))
        {
            DrawPiece(piece);
        }

        foreach (var platform in _adventure.Course.Platforms)
        {
            var shake = platform.IsShaking ? MathF.Sin(_time * 45) * 0.05f : 0;
            var foot = platform.Top - new Vector3(shake, platform.Drop + FallingPlatform.Thickness, 0);
            DrawPiece(new Piece("platformer/platform-falling", foot, FallingPlatform.HalfWidth / 1.1f));
        }

        foreach (var board in _adventure.Course.Ferries.Cast<Block>().Concat(_adventure.Course.Rafts))
        {
            const float scale = Ferry.HalfWidth;
            DrawPiece(new Piece("platformer/platform", board.Top - new Vector3(0, 0.55f * scale, 0), scale));
        }

        foreach (var crate in _adventure.Crates)
        {
            DrawPiece(new Piece("space/cargo_A", crate, 1.95f));
        }

        foreach (var coin in _adventure.Coins)
        {
            DrawPiece(new Piece("platformer/coin", coin.Position - new Vector3(0, 0.3f, 0), 1.4f, (_time * 3) + coin.Position.Z));
        }

        DrawHero();
        Shapes.Begin(view, projection, mist.Color, mist.Start, mist.End);
        foreach (var creature in _adventure.Wildlife.Creatures)
        {
            _creatures.Draw(creature, _time + creature.Home.X);
        }

        if (_adventure.Boss is { } boss)
        {
            _bosses.Draw(boss, _time);
        }

        _flora!.Draw(Shapes, _facets, ViewPosition, _screen == Screen.Planets ? ViewPosition : _adventure.Hero.Position, _time);
        DrawThings();
        foreach (var jellyfish in _adventure.Course.Jellyfish)
        {
            _creatures.DrawJellyfish(jellyfish.Position, _time + jellyfish.Position.Z);
        }

        _creatures.DrawStall(_adventure.Course.Stall, _time);
        if (_adventure.Wildlife.Drone is { } drone)
        {
            _creatures.DrawDrone(drone.Position, _time * 2);
        }

        Shapes.End();
        DrawWater(view, projection, sky, mist);
        DrawEffects(view, projection);
        DrawLights(view, projection);
    }

    protected override void DrawHud()
    {
        if (_screen == Screen.Planets)
        {
            DrawPlanets();
            return;
        }

        Hud.Text(FormatCoins(_adventure.Backpack.Purse), 20, 20, Color.Gold, 4);
        Hud.Text($"Found {_adventure.CoinCount}/{_adventure.TotalCoins}   Time {(int)_adventure.Time / 60}:{_adventure.Time % 60:00}", 20, 62, Color.White);
        DrawHearts();
        DrawGadgets();
        if (_adventure.Boss is { IsAwake: true } boss)
        {
            DrawBossHealth(boss);
        }

        var drone = _adventure.Backpack.Drone.Level == 0 ? "" : Input.HasGamePad ? "LT: drone   " : "R: drone   ";
        Hud.Text((Input.HasGamePad ? "RT: bubble   X: spin   " : "F: bubble   Left click: spin   ") + drone + "Touch a bubble to pop it",
            20, ScreenHeight - 52, s_help);
        var keys = KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D);
        Hud.Text((Input.HasGamePad, _adventure.Hero.IsSwimming) switch
        {
            (true, true) => "Left stick: swim   Right stick: look   A: hold to rise, let go to sink   Start: pause",
            (true, false) => "Left stick: run   Right stick: look   A: jump, twice, then hold to glide   Start: pause",
            (false, true) => $"{keys}: swim   Mouse: look   Space, right click: hold to rise, let go to sink   Esc: pause",
            _ => $"{keys}: run   Mouse: look   Space, right click: jump twice, hold to glide   Esc: pause"
        }, 20, ScreenHeight - 28, s_help);
        if (_adventure.IsWon)
        {
            Hud.Banner(
                "Ready for take-off",
                $"{_adventure.CoinCount} coins of {_adventure.TotalCoins}.   "
                    + (_adventure.Level.GetNext() is { } next ? $"Fly on to {next.Name} ({StartName})" : $"Every planet is free. Go back to them ({StartName})"), Color.Gold);
        }
        else if (_screen == Screen.Pause)
        {
            DrawPause();
        }
        else if (_screen == Screen.Stall)
        {
            DrawShop();
        }
        else if (_adventure.IsAtStall)
        {
            Hud.CenteredText($"{(Input.HasGamePad ? "X" : "E")}: look at the goods", ScreenWidth / 2f, 150, Color.White, 3);
        }
        else if (_hintTime > 0)
        {
            Hud.CenteredText(
                _adventure.Boss?.Hint ?? "", ScreenWidth / 2f, 110, Color.White * MathF.Min(1, _hintTime));
        }
        else if (_adventure.IsAtShip && _adventure.Boss is not null)
        {
            Hud.CenteredText($"The ship cannot leave before {_adventure.Boss.Name} is calm", ScreenWidth / 2f, 110, Color.White);
        }
        else if (_growTime > 0)
        {
            Hud.CenteredText("A gadget has grown", ScreenWidth / 2f, 150, new Color(170, 215, 200) * MathF.Min(1, _growTime), 3);
        }
        else if (FindGate() is { } gate)
        {
            Hud.CenteredText(
                $"Ring the bells with a spin: {gate.Bells.Count(bell => bell.IsRung)} of {gate.Bells.Count}", ScreenWidth / 2f, 110, Color.White);
        }
        else if (_adventure.Time < 6)
        {
            Hud.CenteredText(_adventure.Level.Name, ScreenWidth / 2f, 110, Color.Gold, 4);
            Hud.CenteredText(_adventure.Level.Description, ScreenWidth / 2f, 156, Color.White);
        }
    }

    /// <summary>
    /// Gets the point that the view looks at. The menu shows the start of the planet from far away.
    /// </summary>
    private Vector3 ViewFocus => _screen == Screen.Planets ? _adventure.Course.Start + new Vector3(0, 2, -12) : _camera.Focus;

    // sways very slowly in the menu, because a view that turns all the time is tiring
    private float ViewYaw => _screen == Screen.Planets ? 0.35f + (MathF.Sin(_time * 0.12f) * 0.2f) : _camera.Yaw;

    private float ViewPitch => _screen == Screen.Planets ? 0.3f : _camera.Pitch;

    private Vector3 ViewPosition
    {
        get
        {
            var place = _screen == Screen.Planets
                ? ViewFocus + (Vector3.Transform(Vector3.Backward, Matrix.CreateRotationX(-ViewPitch) * Matrix.CreateRotationY(ViewYaw)) * (_adventure.Course.Gorge is null ? 30 : 11))
                : _camera.Position;
            // follows the hero under the surface and out of it, because the surface would hide the hero from the other side
            return _adventure.Course.Surface is not { } surface ? place
                : place with { Y = _adventure.Hero.IsSwimming ? MathF.Min(place.Y, surface - 0.4f) : MathF.Max(place.Y, surface + 0.4f) };
        }
    }

    private bool IsUnderWater => ViewPosition.Y < _adventure.Course.Surface;

    [MemberNotNull(nameof(_adventure), nameof(_camera))]
    private void Travel(LevelKind level, Backpack backpack)
    {
        _adventure = new Adventure(Random, backpack, level);
        _camera = new FollowCamera(_adventure.Hero.Position);
        Background = _adventure.Planet.SkyLow;
        (_growTime, _hintTime, _landTime, _amberShare) = (0, 0, 0, 0);
        _water?.Dispose();
        (_water, _flora) = (null, null);
        _particles.Clear();
        PlaceSky();
    }

    private void ChooseLevel(Level level)
    {
        _world = (int)level.Planet;
        _row = Level.Of(level.Planet).ToList().IndexOf(level);
    }

    private void ChooseFlight()
    {
        var levels = Level.Of(Planet.All[_world].Kind);
        var rows = levels.Count + 2;
        var (side, move) = (ReadSideMove(), ReadMenuMove());
        if (side != 0 || move != 0)
        {
            _world = (_world + side + Planet.All.Count) % Planet.All.Count;
            _row = (_row + move + rows) % rows;
            levels = Level.Of(Planet.All[_world].Kind);
            var shown = levels[Math.Min(_row, levels.Count - 1)];
            if (shown != _adventure.Level)
            {
                Travel(shown.Kind, _adventure.Backpack);
            }
        }

        if (Input.IsPressed(Keys.Escape) || (_row == levels.Count + 1 && IsChosen()))
        {
            Exit();
        }
        else if (_row == levels.Count && IsChosen())
        {
            OpenVideo();
        }
        else if (IsChosen())
        {
            _screen = Screen.Flight;
        }
    }

    private void Pause()
    {
        _pauseItem = (_pauseItem + ReadMenuMove() + s_pauseItems.Length) % s_pauseItems.Length;
        if (Input.IsPressed(Keys.Escape))
        {
            _screen = Screen.Flight;
        }
        else if (IsChosen())
        {
            if (_pauseItem == 2)
            {
                OpenVideo();
                return;
            }

            if (_pauseItem > 0)
            {
                Travel(_adventure.Level.Kind, _adventure.Backpack);
            }

            _screen = _pauseItem == s_pauseItems.Length - 1 ? Screen.Planets : Screen.Flight;
        }
    }

    private void Fly(float elapsed)
    {
        _landTime -= elapsed;
        _growTime -= elapsed;
        _hintTime -= elapsed;
        if (_adventure.IsWon && Input.IsPressed(Keys.Enter))
        {
            // keeps the gadgets for the next level, and shows the planets after the last one
            var next = _adventure.Level.GetNext();
            Travel((next ?? Level.All[0]).Kind, _adventure.Backpack);
            ChooseLevel(_adventure.Level);
            _screen = next is null ? Screen.Planets : Screen.Flight;
            return;
        }

        if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            (_screen, _pauseItem) = (Screen.Pause, 0);
            return;
        }

        if (_adventure.IsAtStall && Input.IsPressed(Keys.E))
        {
            // stops the world, so that nothing hurts a customer
            (_screen, _offer) = (Screen.Stall, 0);
            return;
        }

        var stick = Input.RightStick * StickSpeed * elapsed;
        var mouse = Input.MouseMove * MouseSpeed;
        var keys = ((Input.IsDown(Keys.Right) ? 1 : 0) - (Input.IsDown(Keys.Left) ? 1 : 0)) * StickSpeed * elapsed;
        _adventure.Update(ReadOrders(), elapsed);
        _camera.Update(
            _adventure.Hero, new Vector2(-stick.X - mouse.X - keys, (stick.Y * 0.7f) - mouse.Y), _adventure.Solids, elapsed, _adventure.Boss?.Bounds);
        Animate(elapsed);
        UpdateParticles(elapsed);
        _sounds?.Update(_adventure.Hero, elapsed);
    }

    private void ShowEvents()
    {
        foreach (var item in _adventure.TakeEvents())
        {
            _sounds?.Play(item.Kind);
            // does not wait for the end, because the window can be closed by the system
            if (item.Kind is AdventureEventKind.Bought or AdventureEventKind.LevelUp or AdventureEventKind.BossCalmed or AdventureEventKind.Won)
            {
                _save?.Save(_adventure.Backpack);
            }

            Show(item);
        }
    }

    private bool IsChosen()
    {
        return Input.IsPressed(Keys.Space, Keys.Enter) || Input.IsClicked;
    }

    /// <summary>
    /// Reads one move in a list from the keys or the stick: -1 up, 1 down.
    /// </summary>
    private int ReadMenuMove()
    {
        var isStickUsed = MathF.Abs(Input.Stick.Y) > 0.5f;
        var stick = isStickUsed && !_wasStickUsed ? -MathF.Sign(Input.Stick.Y) : 0;
        _wasStickUsed = isStickUsed;
        return stick + (Input.IsPressed(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsPressed(Keys.Up, Keys.W) ? 1 : 0);
    }

    /// <summary>
    /// Reads one move to the side from the keys or the stick: -1 left, 1 right.
    /// </summary>
    private int ReadSideMove()
    {
        var isStickAside = MathF.Abs(Input.Stick.X) > 0.5f;
        var stick = isStickAside && !_wasStickAside ? MathF.Sign(Input.Stick.X) : 0;
        _wasStickAside = isStickAside;
        return stick + (Input.IsPressed(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsPressed(Keys.Left, Keys.A) ? 1 : 0);
    }

    private void DrawPlanets()
    {
        const int width = 560;
        const int left = 60;
        var flat = new Color(26, 22, 38) * 0.9f;
        var planet = Planet.All[_world];
        var levels = Level.Of(planet.Kind);
        Hud.Text("Planet Hopper", left, 50, Color.Gold, 6);

        // shows that the planets are side by side
        Hud.Rectangle(left, 140, width, 76, flat);
        Hud.CenteredText(planet.Name, left + (width / 2f), 152, Color.White, 4);
        Hud.Text("<", left + 20, 156, Color.Gold, 4);
        Hud.Text(">", left + width - 36, 156, Color.Gold, 4);
        for (var i = 0; i < Planet.All.Count; i++)
        {
            var isDone = Level.Of(Planet.All[i].Kind).All(level => _adventure.Backpack.GetRecord(level.Kind) is not null);
            var x = left + (width / 2f) + ((i - ((Planet.All.Count - 1) / 2f)) * 26) - 7;
            Hud.Rectangle(x, 194, 14, 8, i == _world ? Color.White : isDone ? new Color(190, 154, 70) : new Color(84, 78, 104));
        }

        for (var i = 0; i < levels.Count; i++)
        {
            var y = 232 + (i * 78);
            var isChosen = i == _row;
            Hud.Rectangle(left, y, width, 70, isChosen ? new Color(98, 86, 134) * 0.95f : flat);
            Hud.Text($"{i + 1}  {levels[i].Name}", left + 20, y + 12, isChosen ? Color.White : s_help, 3);
            Hud.Text(levels[i].Description, left + 20, y + 43, new Color(190, 185, 205));
            var record = _adventure.Backpack.GetRecord(levels[i].Kind);
            var note = record is null ? "New" : $"{FormatTime(record.Time)}   {FormatCoins(record.Coins)}";
            Hud.Text(note, left + width - 20 - Hud.Measure(note, 2), y + 14, record is null ? new Color(150, 200, 190) : Color.Gold);
        }

        string[] others = ["Picture", "Leave"];
        for (var i = 0; i < others.Length; i++)
        {
            var isChosen = _row == levels.Count + i;
            Hud.Rectangle(left, 466 + (i * 50), width, 42, isChosen ? new Color(98, 86, 134) * 0.95f : flat);
            Hud.Text(others[i], left + 20, 477 + (i * 50), isChosen ? Color.White : s_help, 3);
        }

        var isPlace = _row < levels.Count;
        var action = isPlace ? "Fly" : _row == levels.Count ? "Set the picture" : "Leave the game";
        Hud.Text(
            Input.HasGamePad ? $"Choose a planet (left, right)   Choose a level (up, down)   {action} (A)" : $"Choose a planet (left, right)   Choose a level (up, down)   {action} (Space or click)",
            left, ScreenHeight - 40, s_help);
        Hud.Text(FormatCoins(_adventure.Backpack.Purse), ScreenWidth - 190, 30, Color.Gold, 3);
    }

    private void DrawPause()
    {
        const int width = 520;
        const int height = 314;
        var (left, top) = ((ScreenWidth - width) / 2f, (ScreenHeight - height) / 2f);
        Hud.Rectangle(left, top, width, height, new Color(26, 22, 38) * 0.92f);
        Hud.Text("Pause", left + 24, top + 20, Color.Gold, 3);
        for (var i = 0; i < s_pauseItems.Length; i++)
        {
            var y = top + 76 + (i * 54);
            if (i == _pauseItem)
            {
                Hud.Rectangle(left + 12, y - 10, width - 24, 44, new Color(70, 62, 96));
            }

            Hud.Text(s_pauseItems[i], left + 28, y, i == _pauseItem ? Color.White : s_help, 3);
        }
    }

    private static string FormatCoins(int count)
    {
        return count == 1 ? "1 coin" : $"{count} coins";
    }

    private static string FormatTime(float time)
    {
        return $"{(int)time / 60}:{(int)time % 60:00}";
    }

    /// <summary>
    /// Paints the texture of the ground with the color of the planet, and keeps its light and dark places.
    /// </summary>
    private Texture2D? GetGround(Planet planet)
    {
        if (planet.Ground is not { } color)
        {
            return null;
        }

        if (!_grounds.TryGetValue(planet.Kind, out var ground))
        {
            var source = _renderer.GetTexture(GetModel("space/terrain_low.gltf").Parts[0].Image);
            var pixels = new Color[source.Width * source.Height];
            source.GetData(pixels);
            for (var i = 0; i < pixels.Length; i++)
            {
                // compares with the orange of the models, which has this much light
                var light = Vector3.Dot(pixels[i].ToVector3(), new Vector3(0.3f, 0.59f, 0.11f)) / 0.52f;
                pixels[i] = new Color(color.ToVector3() * MathHelper.Clamp(light, 0.4f, 1.4f));
            }

            ground = new Texture2D(GraphicsDevice, source.Width, source.Height);
            ground.SetData(pixels);
            _grounds[planet.Kind] = ground;
        }

        return ground;
    }

    private static bool IsGround(Piece piece)
    {
        return piece.Model.StartsWith("space/terrain", StringComparison.Ordinal)
            || piece.Model.StartsWith("space/rock", StringComparison.Ordinal);
    }

    private Orders ReadOrders()
    {
        var move = Input.Stick + new Vector2(
            (Input.IsDown(Keys.D) ? 1 : 0) - (Input.IsDown(Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.W, Keys.Up) ? 1 : 0) - (Input.IsDown(Keys.S, Keys.Down) ? 1 : 0));
        // takes the mouse too, because many keyboards cannot send the space bar with several directions
        return new Orders(
            _camera.ToGround(move), Input.IsPressed(Keys.Space) || Input.IsRightClicked, Input.IsDown(Keys.Space) || Input.IsRightMouseDown,
            Input.IsPressed(Keys.E) || Input.IsClicked, Input.IsDown(Keys.F), Input.IsPressed(Keys.R));
    }

    private void Shop()
    {
        _offer = (_offer + ReadMenuMove() + s_offers.Length) % s_offers.Length;
        if (Input.IsPressed(Keys.Space, Keys.Enter))
        {
            _adventure.Buy(s_offers[_offer]);
        }
        else if (Input.IsPressed(Keys.E, Keys.Escape))
        {
            _screen = Screen.Flight;
        }
    }

    private void DrawShop()
    {
        const int width = 760;
        const int height = 300;
        var backpack = _adventure.Backpack;
        var (left, top) = ((ScreenWidth - width) / 2f, (ScreenHeight - height) / 2f);
        Hud.Rectangle(left, top, width, height, new Color(26, 22, 38) * 0.92f);
        Hud.Text("The stall", left + 24, top + 20, Color.Gold, 3);
        for (var i = 0; i < s_offers.Length; i++)
        {
            var offer = s_offers[i];
            var isSold = backpack.IsSold(offer);
            var y = top + 74 + (i * 58);
            if (i == _offer)
            {
                Hud.Rectangle(left + 12, y - 8, width - 24, 52, new Color(70, 62, 96));
            }

            var (name, help) = offer switch
            {
                OfferKind.Magnet => ("Magnet", "Pulls the coins from far away"),
                OfferKind.Drone => ("Beetle drone", "Keeps the creatures busy for a while"),
                _ => ("Heart", "One more heart, for good")
            };
            var color = isSold ? new Color(130, 125, 145) : Color.White;
            var canPay = backpack.Purse >= Backpack.GetPrice(offer);
            Hud.Text(name, left + 28, y, color);
            Hud.Text(help, left + 28, y + 20, new Color(170, 165, 185));
            Hud.Text(isSold ? "Sold" : $"{Backpack.GetPrice(offer)} coins", left + width - 150, y, isSold ? color : canPay ? Color.Gold : new Color(190, 110, 110));
        }

        Hud.Text(Input.HasGamePad ? "A: buy   X: leave" : "Up, down: choose   Space: buy   E: leave", left + 28, top + height - 34, s_help);
    }

    private void DrawGadgets()
    {
        const int width = 210;
        var wildlife = _adventure.Wildlife;
        var backpack = _adventure.Backpack;
        var y = 20;
        DrawGadget("Bubble", backpack.Bubble);
        DrawGadget("Magnet", backpack.Magnet);
        DrawGadget(wildlife.Drone is not null ? "Drone out" : wildlife.DronePause > 0 ? "Drone rests" : "Drone", backpack.Drone);

        void DrawGadget(string name, Gadget gadget)
        {
            if (gadget.Level == 0)
            {
                return;
            }

            var x = ScreenWidth - width - 20;
            Hud.Text(name, x, y, Color.White);
            Hud.Text(gadget.Level == Gadget.MaxLevel ? "Max" : $"Lv {gadget.Level}", x + width - 60, y, Color.Gold);
            Hud.Bar(x, y + 20, width, 6, gadget.Progress, new Color(110, 170, 165));
            y += 38;
        }
    }

    private GltfModel GetModel(string path)
    {
        if (!_models.TryGetValue(path, out var model))
        {
            model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", path));
            _models[path] = model;
        }

        return model;
    }

    private void PlaceSky()
    {
        _farRocks.Clear();
        // spreads the rocks along the whole way, which is not as long on each planet
        var (start, goal) = (_adventure.Course.Start, _adventure.Course.Goal);
        for (var i = 0; i < 40; i++)
        {
            var side = i % 2 == 0 ? 1 : -1;
            var position = new Vector3(
                side * (22 + (Random.NextSingle() * 50)), 0, 25 - (Random.NextSingle() * (60 - goal.Z)));
            position.Y = MathHelper.Lerp(start.Y, goal.Y, MathHelper.Clamp(position.Z / goal.Z, 0, 1)) - 16 + (Random.NextSingle() * 26);
            // keeps the way free, which turns aside in some levels
            if (_adventure.Course.Gorge is not null || _adventure.Course.Tops.Any(top => Vector2.Distance(new Vector2(top.X, top.Z), new Vector2(position.X, position.Z)) < 14))
            {
                continue;
            }

            if (_adventure.Planet.Sea is not null)
            {
                // makes small islands, because a rock cannot float over the sea
                position.Y = _adventure.Course.Depth + 0.3f + Random.NextSingle();
            }

            _farRocks.Add(new Piece(
                "space/terrain_low_curved", position, 1.5f + (Random.NextSingle() * 4), Random.NextSingle() * MathHelper.TwoPi));
        }
    }

    private void Show(AdventureEvent item)
    {
        switch (item.Kind)
        {
            case AdventureEventKind.Land:
                _landTime = 0.18f;
                Burst(item.Position, 7, 1.8f, 0.3f, new Color(120, 100, 105));
                break;
            case AdventureEventKind.Jump when !_adventure.Hero.IsGrounded:
                Burst(item.Position, 5, 1.2f, 0.26f, new Color(120, 100, 105));
                break;
            case AdventureEventKind.JellyBounce:
                Burst(item.Position, 10, 3, 0.25f, new Color(110, 140, 150));
                break;
            case AdventureEventKind.CrateBroken:
                Burst(item.Position, 16, 3.5f, 0.28f, new Color(120, 95, 70));
                break;
            case AdventureEventKind.Coin:
                Burst(item.Position, 4, 1.5f, 0.12f, new Color(150, 115, 40));
                break;
            case AdventureEventKind.Pop:
                Burst(item.Position, 8, 2.5f, 0.16f, new Color(120, 165, 170));
                break;
            case AdventureEventKind.Hit:
            case AdventureEventKind.SporeGone:
                Burst(item.Position, 6, 2, 0.24f, new Color(125, 105, 135));
                break;
            case AdventureEventKind.CreatureDefeated:
                Burst(item.Position, 14, 3, 0.3f, new Color(95, 125, 110));
                break;
            case AdventureEventKind.Splash:
            case AdventureEventKind.Geyser:
                Burst(item.Position + new Vector3(0, 0.5f, 0), 14, 3.5f, 0.3f, new Color(120, 150, 160));
                break;
            case AdventureEventKind.Swim:
                Burst(item.Position + new Vector3(0, 0.4f, 0), 4, 1.2f, 0.14f, new Color(120, 165, 170));
                break;
            case AdventureEventKind.SnowballBroken:
                Burst(item.Position, 16, 3, 0.3f, new Color(170, 180, 198));
                break;
            case AdventureEventKind.Returned:
            case AdventureEventKind.Blocked:
                Burst(item.Position, 8, 2.5f, 0.2f, new Color(150, 150, 165));
                break;
            case AdventureEventKind.CrystalBroken:
                Burst(item.Position, 24, 5, 0.32f, new Color(96, 140, 170));
                break;
            case AdventureEventKind.Bell:
                Burst(item.Position, 12, 2.4f, 0.2f, new Color(165, 135, 80));
                break;
            case AdventureEventKind.FloodCalled:
            case AdventureEventKind.Swallowed:
                _hintTime = 5;
                break;
            case AdventureEventKind.BossAwake:
                _hintTime = 8;
                break;
            case AdventureEventKind.Stomp:
                Burst(item.Position + new Vector3(0, 0.3f, 0), 16, 4.5f, 0.5f, new Color(120, 100, 95));
                break;
            case AdventureEventKind.BossHit:
            case AdventureEventKind.BossCalmed:
                Burst(item.Position, 20, 3.5f, 0.3f, new Color(165, 100, 118));
                break;
            case AdventureEventKind.MinionDefeated:
                Burst(item.Position, 14, 3, 0.3f, new Color(95, 125, 110));
                break;
            case AdventureEventKind.LevelUp:
                _growTime = 2.5f;
                Burst(item.Position, 10, 2, 0.2f, new Color(110, 160, 150));
                break;
            case AdventureEventKind.Healed:
                Burst(item.Position + Vector3.Up, 8, 1.5f, 0.2f, new Color(160, 85, 95));
                break;
            case AdventureEventKind.Fainted:
            case AdventureEventKind.Fall:
                _camera.Reset(item.Position);
                break;
        }
    }

    private void Burst(Vector3 position, int count, float speed, float size, Color color)
    {
        for (var i = 0; i < count; i++)
        {
            var direction = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() * 0.6f, Random.NextSingle() - 0.5f) * 2;
            _particles.Add(new Particle(position, direction * speed, 1, size * (0.7f + (Random.NextSingle() * 0.6f)), color));
        }
    }

    private void UpdateParticles(float elapsed)
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            _particles[i] = particle with
            {
                Position = particle.Position + (particle.Velocity * elapsed),
                Velocity = particle.Velocity * MathF.Exp(-3 * elapsed),
                Life = particle.Life - (elapsed * 1.9f)
            };
            if (_particles[i].Life <= 0)
            {
                _particles.RemoveAt(i);
            }
        }
    }

    private void Animate(float elapsed)
    {
        var hero = _adventure.Hero;
        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length() / Hero.Speed;
        if (_adventure.IsWon)
        {
            _animator.Play("Cheer", true);
        }
        else if (hero.IsSpinning)
        {
            _animator.Play("2H_Melee_Attack_Spinning", true, 2.2f);
        }
        else if (hero.IsSwimming && !hero.IsGrounded)
        {
            _animator.Play("Running_A", true, 0.35f + (speed * 0.45f));
        }
        else if (!hero.IsGrounded)
        {
            _animator.Play("Jump_Idle", true);
        }
        else if (speed > 0.12f)
        {
            _animator.Play(speed > 0.5f ? "Running_A" : "Walking_A", true, speed > 0.5f ? 0.5f + (speed * 0.8f) : 0.6f + speed);
        }
        else
        {
            _animator.Play(_landTime > 0 ? "Jump_Land" : "Idle", _landTime <= 0);
        }

        // lies down on the water when it swims ahead
        _swim = MathHelper.Lerp(_swim, hero.IsSwimming && !hero.IsGrounded && !hero.IsSpinning ? 0.35f + (MathF.Min(1, speed) * 0.75f) : 0, 1 - MathF.Exp(-6 * elapsed));
        _animator.Update(elapsed);
    }

    private void DrawPiece(Piece piece)
    {
        var path = piece.Model.StartsWith("platformer", StringComparison.Ordinal) ? $"{piece.Model}.glb" : $"{piece.Model}.gltf";
        var model = GetModel(path);
        var nodes = model.RestMatrices;
        if (piece.Model.Contains("windturbine"))
        {
            nodes = (Matrix[])nodes.Clone();
            var fan = model.FindNode($"{piece.Model[(piece.Model.IndexOf('/') + 1)..]}_fan");
            var isTall = piece.Model.EndsWith("tall", StringComparison.Ordinal);
            nodes[fan] = (isTall ? Matrix.CreateRotationZ(_time * 0.9f) : Matrix.CreateRotationY(_time * 0.9f)) * nodes[fan];
        }

        var world = Matrix.CreateScale(piece.Scale) * Matrix.CreateRotationY(piece.Yaw) * Matrix.CreateTranslation(piece.Position);
        _renderer.Draw(model, nodes, world);
    }

    private void DrawHero()
    {
        var hero = _adventure.Hero;
        // turns the model around, because it looks at +Z and a heading of zero at -Z
        var lie = Matrix.CreateTranslation(0, -0.7f, 0) * Matrix.CreateRotationX(_swim) * Matrix.CreateTranslation(0, 0.7f, 0);
        var world = Matrix.CreateScale(HeroScale) * lie * Matrix.CreateRotationY(hero.Heading + MathHelper.Pi)
            * Matrix.CreateTranslation(hero.Position);
        _renderer.Draw(_animator.Model, _animator.Matrices, world, s_hiddenParts);
        var staff = GetModel("hero/staff.gltf");
        _renderer.Draw(staff, staff.RestMatrices, _animator.Matrices[_hand] * world);
        if (hero.IsGliding)
        {
            // carries the hero under a solar panel
            var wing = GetModel("space/solarpanel.gltf");
            var sway = Matrix.CreateRotationZ(MathF.Sin(_time * 2) * 0.05f);
            _renderer.Draw(wing, wing.RestMatrices, Matrix.CreateScale(2.4f, 1.2f, 2.4f) * sway
                * Matrix.CreateRotationY(hero.Heading + MathHelper.Pi)
                * Matrix.CreateTranslation(hero.Position + new Vector3(0, 1.55f, 0)));
        }
    }

    private void DrawEffects(Matrix view, Matrix projection)
    {
        var hero = _adventure.Hero;
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        // shows where the hero will land, which is hard to judge otherwise
        if (_adventure.FindGround(hero.Position) is { } ground)
        {
            Shapes.Disc(new Vector3(hero.Position.X, ground + 0.04f, hero.Position.Z), 0.6f, Color.Black * (0.6f * Stage.SpotShare), Color.Transparent);
        }

        foreach (var crate in _adventure.Crates)
        {
            Shapes.Disc(crate + new Vector3(0, 0.03f, 0), 0.95f, Color.Black * (0.45f * Stage.SpotShare), Color.Transparent);
        }

        var camera = Matrix.Invert(view);
        foreach (var particle in _particles)
        {
            var size = particle.Size * (1.7f - (particle.Life * 0.7f));
            Shapes.Disc(
                particle.Position, camera.Right * size, camera.Up * size, particle.Color * (particle.Life * 0.8f), Color.Transparent);
        }

        foreach (var creature in _adventure.Wildlife.Creatures)
        {
            if (creature.State == CreatureState.Bubbled)
            {
                DrawBubble(creature.Center, 1 + (MathF.Sin(_time * 4) * 0.04f), camera);
            }

            if (_adventure.FindGround(creature.Position) is { } floor)
            {
                Shapes.Disc(creature.Position with { Y = floor + 0.04f }, 0.8f, Color.Black * (0.45f * Stage.SpotShare), Color.Transparent);
            }
        }

        if (_adventure.Boss is { } boss)
        {
            var bossGround = _adventure.FindGround(boss.Position) ?? boss.Position.Y;
            Shapes.Disc(boss.Position with { Y = bossGround + 0.04f }, 3, Color.Black * (0.5f * Stage.SpotShare), Color.Transparent);
            foreach (var wave in boss.Waves)
            {
                DrawWave(wave);
            }
        }

        DrawWeather(camera);
        foreach (var wind in _adventure.Course.Winds)
        {
            DrawWind(wind, camera);
        }

        foreach (var stream in _adventure.Course.Streams)
        {
            DrawStream(stream);
        }

        foreach (var bubble in _adventure.Wildlife.Bubbles)
        {
            DrawBubble(bubble.Position, 0.4f, camera);
        }

        foreach (var spore in _adventure.Wildlife.Spores)
        {
            Shapes.Disc(spore.Position, camera.Right * 0.5f, camera.Up * 0.5f, new Color(150, 112, 170) * 0.9f, Color.Transparent);
            Shapes.Disc(spore.Position, camera.Right * 0.24f, camera.Up * 0.24f, new Color(205, 180, 200), new Color(150, 112, 170));
        }

        if (_adventure.ShieldTime > 0)
        {
            // fades once instead of blinking, because a blinking hero is hard on the eyes
            var color = new Color(170, 130, 140) * (0.3f * MathF.Min(1, _adventure.ShieldTime));
            var center = hero.Position + new Vector3(0, 0.8f, 0);
            Shapes.Disc(center, camera.Right * 1.2f, camera.Up * 1.2f, Color.Transparent, color);
        }

        if (hero.IsSpinning)
        {
            DrawSpin(hero);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    /// <summary>
    /// Draws the mountains around the camera, too far to come nearer. Their feet have the color of the mist.
    /// </summary>
    private void DrawMountains(Matrix view, Matrix projection)
    {
        const int count = 26;
        const int slices = 6;
        const float distance = 200;
        if (_adventure.Planet.Mountains is not { } color)
        {
            return;
        }

        var mist = _adventure.Planet.SkyLow;
        var isSnowy = _adventure.Planet.Weather == Weather.Snow;
        Shapes.Begin(view, projection);
        for (var i = 0; i < count; i++)
        {
            // gives each mountain a size that looks random, but never changes
            var (a, b) = (i * 0.618f % 1, i * 0.414f % 1);
            var angle = (i + (a * 0.6f)) * MathHelper.TwoPi / count;
            var center = ViewPosition + new Vector3(MathF.Sin(angle) * distance, -30, MathF.Cos(angle) * distance);
            var side = new Vector3(MathF.Cos(angle), 0, -MathF.Sin(angle)) * (34 + (b * 22));
            var top = 46 + (a * 44);
            var lean = side * ((b - 0.5f) * 0.4f);
            for (var slice = 0; slice < slices; slice++)
            {
                var (low, high) = (slice / (float)slices, (slice + 1) / (float)slices);
                var shade = isSnowy && slice >= slices - 2 ? new Color(142, 152, 172) : color;
                shade = Color.Lerp(mist, shade, MathHelper.Clamp(low * 1.5f, 0, 0.85f));
                var (l, h) = (GetPoint(low), GetPoint(high));
                Shapes.Quad(l - (side * (1 - low)), h - (side * (1 - high)), h, l, shade);
                Shapes.Quad(l + (side * (1 - low)), h + (side * (1 - high)), h, l, new Color(shade.ToVector3() * (1 - (low * 0.25f))));
            }

            Vector3 GetPoint(float amount)
            {
                return center + new Vector3(0, top * amount, 0) + (lean * amount);
            }
        }

        Shapes.End();
        // lets the last islands show in front of the mountains, although they can be farther
        GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
    }

    /// <summary>
    /// Draws the snow or the dust in a box that follows the camera.
    /// </summary>
    private void DrawWeather(Matrix camera)
    {
        const float size = 34;
        var weather = _adventure.Planet.Weather;
        if (weather == Weather.Clear || (weather == Weather.Bubbles && !IsUnderWater))
        {
            return;
        }

        var isSnow = weather == Weather.Snow;
        var (count, drift, color) = isSnow
            ? (420, new Vector3(0.5f, -1.3f, 0.2f), new Color(200, 208, 220) * 0.7f)
            : weather == Weather.Petals ? (70, new Vector3(0.9f, -0.35f, 0.3f), new Color(214, 160, 160) * 0.6f)
            : weather == Weather.Bubbles ? (110, new Vector3(0.05f, 0.7f, 0), new Color(150, 200, 205) * 0.35f)
            : (90, new Vector3(1.6f, -0.12f, 0.5f), new Color(190, 140, 110) * 0.3f);
        var origin = ViewPosition - new Vector3(size / 2);
        for (var i = 0; i < count; i++)
        {
            // keeps each flake at its place in the world, and brings it back on the other side of the box
            var place = (new Vector3(i * 0.618f % 1, i * 0.414f % 1, i * 0.732f % 1) * size) + (drift * _time);
            place.X += MathF.Sin(_time + i) * 0.3f;
            var offset = new Vector3(Wrap(place.X - origin.X), Wrap(place.Y - origin.Y), Wrap(place.Z - origin.Z));
            var center = origin + offset;
            // fades at the sides of the box and near the eye, so that no flake appears at once
            var distance = Vector3.Distance(center, ViewPosition);
            var strength = MathHelper.Clamp((distance - 1.5f) / 2, 0, 1) * MathHelper.Clamp((size / 2) - distance, 0, 3) / 3;
            var (right, up) = (camera.Right * 0.06f, camera.Up * 0.06f);
            Shapes.Quad(center - right, center + up, center + right, center - up, color * strength);
        }

        static float Wrap(float value)
        {
            return ((value % size) + size) % size;
        }
    }

    /// <summary>
    /// Draws a wind as thin threads that rise and fade at both ends.
    /// </summary>
    private void DrawWind(Wind wind, Matrix camera)
    {
        const int threads = 26;
        const float length = 2.6f;
        var size = wind.Area.Max - wind.Area.Min;
        for (var i = 0; i < threads; i++)
        {
            // spreads the threads with numbers that never repeat, so that they need no memory
            var (a, b, c) = (i * 0.618f % 1, i * 0.414f % 1, i * 0.732f % 1);
            var amount = ((_time * 0.28f) + c) % 1;
            var foot = wind.Area.Min + new Vector3(a * size.X, amount * size.Y, b * size.Z);
            // fades next to the camera, where a thread would look like a spike
            var room = MathHelper.Clamp((Vector3.Distance(foot, ViewPosition) - 5) / 6, 0, 1);
            var color = new Color(170, 205, 200) * (0.4f * room * MathF.Sin(amount * MathF.PI));
            var side = camera.Right * 0.05f;
            var middle = foot + new Vector3(0, length / 2, 0);
            var top = foot + new Vector3(0, length, 0);
            Shapes.Triangle(foot, middle - side, middle + side, color);
            Shapes.Triangle(top, middle - side, middle + side, color);
        }
    }

    private void DrawWave(Wave wave)
    {
        const int parts = 64;
        var strength = 0.55f * (1 - (wave.Radius / (Wave.Reach + 1)));
        var color = new Color(196, 178, 140) * strength;
        for (var i = 0; i < parts; i++)
        {
            var (from, to) = (i * MathHelper.TwoPi / parts, (i + 1) * MathHelper.TwoPi / parts);
            // stops at the edge of the island
            if (_adventure.FindGround(GetPoint(from, wave.Radius, 0.05f)) is not { } ground || ground < wave.Center.Y - 0.1f)
            {
                continue;
            }

            var (inner, outer) = (wave.Radius - Wave.HalfWidth, wave.Radius + Wave.HalfWidth);
            Shapes.Quad(GetPoint(from, inner, 0.06f), GetPoint(from, wave.Radius, 0.4f), GetPoint(to, wave.Radius, 0.4f), GetPoint(to, inner, 0.06f), color);
            Shapes.Quad(GetPoint(from, outer, 0.06f), GetPoint(from, wave.Radius, 0.4f), GetPoint(to, wave.Radius, 0.4f), GetPoint(to, outer, 0.06f), color * 0.7f);
        }

        Vector3 GetPoint(float angle, float radius, float height)
        {
            return wave.Center + new Vector3(MathF.Cos(angle) * radius, height, MathF.Sin(angle) * radius);
        }
    }

    private void DrawBossHealth(Boss boss)
    {
        const int size = 26;
        var center = ScreenWidth / 2f;
        Hud.CenteredText(boss.Name, center, 20, Color.White, 3);
        for (var i = 0; i < Boss.MaxHealth; i++)
        {
            var x = center + ((i - ((Boss.MaxHealth - 1) / 2f)) * 40) - (size / 2f);
            var isLeft = i < boss.Health;
            Hud.Rectangle(x, 54, size, size, isLeft ? new Color(202, 122, 142) : new Color(24, 18, 34));
            Hud.Rectangle(x + 8, 62, size - 16, size - 16, isLeft ? new Color(222, 190, 110) : new Color(40, 32, 52));
        }
    }

    private void DrawBubble(Vector3 center, float radius, Matrix camera)
    {
        Shapes.Disc(center, camera.Right * radius, camera.Up * radius, new Color(120, 180, 190) * 0.08f, new Color(150, 205, 210) * 0.6f);
        var shine = center + (((camera.Up * 0.45f) - (camera.Right * 0.4f)) * radius);
        Shapes.Disc(shine, camera.Right * radius * 0.18f, camera.Up * radius * 0.18f, new Color(215, 230, 230) * 0.6f, Color.Transparent);
    }

    private void DrawHearts()
    {
        const int size = 4;
        string[] rows = [".##.##.", "#######", "#######", ".#####.", "..###..", "...#..."];
        for (var heart = 0; heart < _adventure.Backpack.MaxHealth; heart++)
        {
            var color = heart < _adventure.Health ? new Color(214, 92, 96) : new Color(24, 18, 34);
            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < rows[row].Length; column++)
                {
                    if (rows[row][column] == '#')
                    {
                        Hud.Rectangle(20 + (heart * 36) + (column * size), 90 + (row * size), size, size, color);
                    }
                }
            }
        }
    }

    private void DrawSpin(Hero hero)
    {
        const int parts = 14;
        var turn = hero.SpinLeft / Hero.SpinTime * MathHelper.TwoPi * 1.6f;
        for (var i = 0; i < parts; i++)
        {
            var (from, to) = (turn + (i * 0.16f), turn + ((i + 1) * 0.16f));
            var color = new Color(110, 170, 175) * (0.4f * (1 - (i / (float)parts)));
            Shapes.Quad(GetPoint(from, 1.15f), GetPoint(from, 1.7f), GetPoint(to, 1.7f), GetPoint(to, 1.15f), color);
        }

        Vector3 GetPoint(float angle, float radius)
        {
            return hero.Position + new Vector3(MathF.Cos(angle) * radius, 0.75f, MathF.Sin(angle) * radius);
        }
    }

    private readonly record struct Particle(Vector3 Position, Vector3 Velocity, float Life, float Size, Color Color);
}
