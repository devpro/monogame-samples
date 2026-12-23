using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Models;

namespace PlanetHopper;

public sealed class PlanetHopperGame : SampleGame
{
    private const float HeroScale = 0.62f;
    private const float MouseSpeed = 0.0024f;
    private const float StickSpeed = 2.6f;
    private const float FogStart = 45;
    private const float FogEnd = 150;

    private static readonly HashSet<string> s_hiddenParts = ["Knife", "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Throwable"];

    private static readonly Color s_help = new(210, 205, 220);
    private static readonly string[] s_pauseItems = ["Go on", "Start again", "Back to the planets"];

    private static readonly OfferKind[] s_offers = Enum.GetValues<OfferKind>();

    private readonly SaveFile? _save;
    private readonly bool _isSilent;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly List<Particle> _particles = [];
    private readonly List<Vector3> _stars = [];
    private readonly List<Piece> _farRocks = [];
    private Adventure _adventure;
    private FollowCamera _camera;
    private ModelRenderer _renderer = null!;
    private Animator _animator = null!;
    private CreatureView _creatures = null!;
    private HopperSounds? _sounds;
    private int _hand;
    private readonly Dictionary<PlanetKind, Texture2D> _grounds = [];
    private Screen _screen;
    private int _choice;
    private int _pauseItem;
    private int _offer;
    private bool _wasStickUsed;
    private float _growTime;
    private float _hintTime;
    private float _time;
    private float _landTime;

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
        Travel(PlanetKind.Rust, _save?.Load() ?? new Backpack());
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

        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        switch (_screen)
        {
            case Screen.Planets:
                ChoosePlanet();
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

        ShowEvents();
    }

    protected override void DrawWorld()
    {
        DrawSky();
        var view = Matrix.CreateLookAt(ViewPosition, ViewFocus, Vector3.Up);
        var projection = CreateProjection(60, 0.15f, 260);
        DrawMountains(view, projection);
        _renderer.Begin(view, projection);
        var fog = _adventure.Planet.SkyLow;
        _renderer.SetFog(fog, FogStart, FogEnd);
        var sun = new Vector3(-0.5f, -1, -0.35f);
        // keeps the ground darker than the rest, because its bright orange fills the screen and tires the eyes
        _renderer.SetLight(new Vector3(0.34f, 0.4f, 0.6f), new Vector3(0.36f, 0.36f, 0.34f), sun);
        _renderer.Replacement = GetGround(_adventure.Planet);
        foreach (var piece in _adventure.Course.Pieces.Concat(_farRocks).Where(IsGround))
        {
            DrawPiece(piece);
        }

        _renderer.Replacement = null;

        _renderer.SetLight(new Vector3(0.5f, 0.48f, 0.6f), new Vector3(0.62f, 0.5f, 0.4f), sun);
        foreach (var piece in _adventure.Course.Pieces.Where(piece => !IsGround(piece)))
        {
            DrawPiece(piece);
        }

        foreach (var platform in _adventure.Course.Platforms)
        {
            var shake = platform.IsShaking ? MathF.Sin(_time * 45) * 0.05f : 0;
            var foot = platform.Top - new Vector3(shake, platform.Drop + FallingPlatform.Thickness, 0);
            DrawPiece(new Piece("platformer/platform-falling", foot, FallingPlatform.HalfWidth / 1.1f));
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
        Shapes.Begin(view, projection, fog, FogStart, FogEnd);
        foreach (var creature in _adventure.Wildlife.Creatures)
        {
            _creatures.Draw(creature, _time + creature.Home.X);
        }

        if (_adventure.Boss is { } boss)
        {
            _creatures.DrawBoss(boss, _time);
        }

        DrawSea();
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
        DrawEffects(view, projection);
    }

    protected override void DrawHud()
    {
        if (_screen == Screen.Planets)
        {
            DrawPlanets();
            return;
        }

        Hud.Text($"{_adventure.Backpack.Purse} coins", 20, 20, Color.Gold, 4);
        Hud.Text($"Found {_adventure.CoinCount}/{_adventure.TotalCoins}   Time {(int)_adventure.Time / 60}:{_adventure.Time % 60:00}", 20, 62, Color.White);
        DrawHearts();
        DrawGadgets();
        if (_adventure.Boss is { IsAwake: true } boss)
        {
            DrawBossFlowers(boss);
        }

        var drone = _adventure.Backpack.Drone.Level == 0 ? "" : Input.HasGamePad ? "LT: drone   " : "R: drone   ";
        Hud.Text((Input.HasGamePad ? "RT: bubble   X: spin   " : "F: bubble   Left click: spin   ") + drone + "Touch a bubble to pop it",
            20, ScreenHeight - 52, s_help);
        Hud.Text(Input.HasGamePad
            ? "Left stick: run   Right stick: look   A: jump, twice, then hold to glide   Back: pause"
            : $"{KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D)}: run   Mouse: look   "
                + "Space, right click: jump twice, hold to glide   Esc: pause",
            20, ScreenHeight - 28, s_help);
        if (_adventure.IsWon)
        {
            Hud.Banner(
                "Ready for take-off",
                $"{_adventure.CoinCount} coins of {_adventure.TotalCoins}. Press {StartName} to choose a planet", Color.Gold);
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
                "Bounce on a bubble, jump again, and land on its flowers", ScreenWidth / 2f, 110, Color.White * MathF.Min(1, _hintTime));
        }
        else if (_adventure.IsAtShip && _adventure.Boss is not null)
        {
            Hud.CenteredText("The ship cannot leave before the Grandmoss is calm", ScreenWidth / 2f, 110, Color.White);
        }
        else if (_growTime > 0)
        {
            Hud.CenteredText("A gadget has grown", ScreenWidth / 2f, 150, new Color(170, 215, 200) * MathF.Min(1, _growTime), 3);
        }
        else if (_adventure.Time < 6)
        {
            Hud.CenteredText(_adventure.Planet.Name, ScreenWidth / 2f, 110, Color.Gold, 4);
            Hud.CenteredText(_adventure.Planet.Description, ScreenWidth / 2f, 156, Color.White);
        }
    }

    /// <summary>
    /// Gets the point that the view looks at. The menu shows the start of the planet from far away.
    /// </summary>
    private Vector3 ViewFocus => _screen == Screen.Planets ? _adventure.Course.Start + new Vector3(0, 2, -12) : _camera.Focus;

    // sways very slowly in the menu, because a view that turns all the time is tiring
    private float ViewYaw => _screen == Screen.Planets ? 0.35f + (MathF.Sin(_time * 0.12f) * 0.2f) : _camera.Yaw;

    private float ViewPitch => _screen == Screen.Planets ? 0.3f : _camera.Pitch;

    private Vector3 ViewPosition => _screen == Screen.Planets
        ? ViewFocus + (Vector3.Transform(Vector3.Backward, Matrix.CreateRotationX(-ViewPitch) * Matrix.CreateRotationY(ViewYaw)) * 30)
        : _camera.Position;

    [MemberNotNull(nameof(_adventure), nameof(_camera))]
    private void Travel(PlanetKind planet, Backpack backpack)
    {
        _adventure = new Adventure(Random, backpack, planet);
        _camera = new FollowCamera(_adventure.Hero.Position);
        Background = _adventure.Planet.SkyLow;
        (_growTime, _hintTime, _landTime) = (0, 0, 0);
        _particles.Clear();
        PlaceSky();
    }

    private void ChoosePlanet()
    {
        var move = ReadMenuMove();
        if (move != 0)
        {
            _choice = (_choice + move + Planet.All.Count + 1) % (Planet.All.Count + 1);
            if (_choice < Planet.All.Count)
            {
                Travel(Planet.All[_choice].Kind, _adventure.Backpack);
            }
        }

        var isLeaving = _choice == Planet.All.Count && IsChosen();
        if (isLeaving || Input.IsPressed(Keys.Escape))
        {
            Exit();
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
            if (_pauseItem > 0)
            {
                Travel(_adventure.Planet.Kind, _adventure.Backpack);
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
            // proposes the next planet, and keeps the gadgets for it
            _choice = ((int)_adventure.Planet.Kind + 1) % Planet.All.Count;
            Travel(Planet.All[_choice].Kind, _adventure.Backpack);
            _screen = Screen.Planets;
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

    private void DrawPlanets()
    {
        const int width = 620;
        const int left = 60;
        Hud.Text("Planet Hopper", left, 50, Color.Gold, 6);
        for (var i = 0; i <= Planet.All.Count; i++)
        {
            var y = 150 + (i * 78);
            var isChosen = i == _choice;
            Hud.Rectangle(left, y, width, i < Planet.All.Count ? 70 : 42, (isChosen ? new Color(98, 86, 134) : new Color(26, 22, 38)) * 0.9f);
            if (i == Planet.All.Count)
            {
                Hud.Text("Leave", left + 20, y + 12, isChosen ? Color.White : s_help, 3);
                continue;
            }

            var planet = Planet.All[i];
            Hud.Text(planet.Name, left + 20, y + 12, isChosen ? Color.White : s_help, 3);
            Hud.Text(planet.Description, left + 20, y + 43, new Color(190, 185, 205));
            if (_adventure.Backpack.GetRecord(planet.Kind) is { } record)
            {
                Hud.Text($"{FormatTime(record.Time)}   {record.Coins} coins", left + width - 200, y + 14, Color.Gold);
            }
            else
            {
                Hud.Text("New", left + width - 200, y + 14, new Color(150, 200, 190));
            }
        }

        Hud.Text(Input.HasGamePad ? "Left stick: choose   A: fly" : "Up, down: choose   Space or click: fly   F11: full screen", left, ScreenHeight - 40, s_help);
        Hud.Text($"{_adventure.Backpack.Purse} coins", ScreenWidth - 190, 30, Color.Gold, 3);
    }

    private void DrawPause()
    {
        const int width = 520;
        const int height = 260;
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
        _stars.Clear();
        _farRocks.Clear();
        // spreads the rocks along the whole way, which is not as long on each planet
        var (start, goal) = (_adventure.Course.Start, _adventure.Course.Goal);
        for (var i = 0; i < 140; i++)
        {
            _stars.Add(new Vector3(Random.NextSingle(), Random.NextSingle() * 0.55f, 0.3f + (Random.NextSingle() * 0.5f)));
        }

        for (var i = 0; i < 40; i++)
        {
            var side = i % 2 == 0 ? 1 : -1;
            var position = new Vector3(
                side * (22 + (Random.NextSingle() * 50)), 0, 25 - (Random.NextSingle() * (60 - goal.Z)));
            position.Y = MathHelper.Lerp(start.Y, goal.Y, MathHelper.Clamp(position.Z / goal.Z, 0, 1)) - 16 + (Random.NextSingle() * 26);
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
            case AdventureEventKind.BossAwake:
                _hintTime = 6;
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
        var world = Matrix.CreateScale(HeroScale) * Matrix.CreateRotationY(hero.Heading + MathHelper.Pi)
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
            Shapes.Disc(new Vector3(hero.Position.X, ground + 0.04f, hero.Position.Z), 0.6f, Color.Black * 0.6f, Color.Transparent);
        }

        foreach (var crate in _adventure.Crates)
        {
            Shapes.Disc(crate + new Vector3(0, 0.03f, 0), 0.95f, Color.Black * 0.45f, Color.Transparent);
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
                Shapes.Disc(creature.Position with { Y = floor + 0.04f }, 0.8f, Color.Black * 0.45f, Color.Transparent);
            }
        }

        if (_adventure.Boss is { } boss)
        {
            Shapes.Disc(boss.Position + new Vector3(0, 0.04f, 0), 3, Color.Black * 0.5f, Color.Transparent);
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
    /// Draws the sea around the camera, with long and slow waves.
    /// </summary>
    private void DrawSea()
    {
        const int half = 26;
        const float size = 6;
        if (_adventure.Planet.Sea is not { } color)
        {
            return;
        }

        var (left, front) = (MathF.Floor(ViewPosition.X / size), MathF.Floor(ViewPosition.Z / size));
        for (var i = -half; i < half; i++)
        {
            for (var j = -half; j < half; j++)
            {
                var (x, z) = ((left + i) * size, (front + j) * size);
                var light = 1 + (0.1f * MathF.Sin((x * 0.11f) + (z * 0.07f) + (_time * 0.35f))) + (0.06f * MathF.Sin((z * 0.19f) - (_time * 0.25f)));
                Shapes.Quad(GetPoint(x, z), GetPoint(x + size, z), GetPoint(x + size, z + size), GetPoint(x, z + size), new Color(color.ToVector3() * light));
            }
        }

        Vector3 GetPoint(float x, float z)
        {
            return new Vector3(x, _adventure.Course.Depth + 0.1f + (MathF.Sin((x * 0.21f) + (z * 0.13f) + (_time * 0.6f)) * 0.12f), z);
        }
    }

    /// <summary>
    /// Draws the snow or the dust in a box that follows the camera.
    /// </summary>
    private void DrawWeather(Matrix camera)
    {
        const float size = 34;
        var weather = _adventure.Planet.Weather;
        if (weather == Weather.Clear)
        {
            return;
        }

        var isSnow = weather == Weather.Snow;
        var (count, drift, color) = isSnow
            ? (420, new Vector3(0.5f, -1.3f, 0.2f), new Color(200, 208, 220) * 0.7f)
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
            var color = new Color(170, 205, 200) * (0.4f * MathF.Sin(amount * MathF.PI));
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

    private void DrawBossFlowers(Boss boss)
    {
        const int size = 26;
        var center = ScreenWidth / 2f;
        Hud.CenteredText("Grandmoss", center, 20, Color.White, 3);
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

    /// <summary>
    /// Draws the evening sky, which turns with the camera.
    /// </summary>
    private void DrawSky()
    {
        const int bands = 48;
        Hud.Begin();
        // moves the horizon as the camera looks up and down
        var horizon = ScreenHeight * (0.62f - (ViewPitch * 0.55f));
        for (var i = 0; i < bands; i++)
        {
            var y = ScreenHeight * i / (float)bands;
            var amount = MathHelper.Clamp((y - horizon + (ScreenHeight * 0.75f)) / (ScreenHeight * 0.75f), 0, 1);
            Hud.Rectangle(0, y, ScreenWidth, (ScreenHeight / (float)bands) + 1, Color.Lerp(_adventure.Planet.SkyTop, _adventure.Planet.SkyLow, amount * amount));
        }

        foreach (var star in _stars)
        {
            var x = (((star.X + (ViewYaw / MathHelper.TwoPi * 2)) % 1) + 1) % 1 * ScreenWidth;
            var y = horizon - (star.Y * ScreenHeight * 1.3f) - 60;
            Hud.Rectangle(MathF.Round(x), MathF.Round(y), 2, 2, new Color(200, 200, 225) * (star.Z * 0.7f));
        }

        Hud.End();
    }

    private readonly record struct Particle(Vector3 Position, Vector3 Velocity, float Life, float Size, Color Color);
}
