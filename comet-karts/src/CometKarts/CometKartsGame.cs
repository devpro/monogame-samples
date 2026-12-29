using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace CometKarts;

public sealed class CometKartsGame : SampleGame
{
    // leaves dust and sparks at a fixed pace, so that a fast screen does not get more of them
    private const float TrailInterval = 1 / 30f;

    private static readonly Color s_text = new(226, 222, 214);
    private static readonly Color s_help = new(178, 178, 184);
    private static readonly Color s_gold = new(222, 180, 104);
    private static readonly string[] s_pauseItems = ["Go on", "Race again", "Back to the menu"];
    private static readonly Color[] s_driftColors = [new(150, 146, 140), new(104, 156, 200), new(212, 148, 84), new(176, 118, 196)];

    private readonly bool _isSilent;
    private readonly Records _records;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly List<KartView> _views = [];
    private readonly List<Puff> _puffs = [];
    private ModelRenderer _renderer = null!;
    private KartSounds? _sounds;
    private Landscape? _landscape;
    private KartRace _race = null!;
    private Screen _screen = Screen.Menu;
    private int _world;
    private int _driver;
    private int _menuRow;
    private int _pauseItem;
    private ItemIcons? _icons;
    private bool _wasStickUsed;
    private bool _wasAirborne;
    private bool _isNewRecord;
    private float _time;
    private float _trailTime;
    private float _wrongTime;
    private float _cameraYaw;
    private float _cameraHeight;
    private float _view = 66;

    public CometKartsGame(SampleOptions options)
        : base("Comet Karts", options)
    {
        LeavesOnEscape = false;
        // uses letters without a role, because the arrows also move in the menu
        Input.Map(Buttons.A, Keys.J);
        Input.Map(Buttons.B, Keys.K);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.LeftShoulder, Keys.LeftControl);
        Input.Map(Buttons.RightShoulder, Keys.Space);
        _isSilent = options.IsScripted;
        _records = new Records(options.IsScripted ? null : Records.DefaultPath);
    }

    private static readonly Vector3 s_sunWay = new(-0.45f, -0.8f, -0.35f);

    private enum Screen
    {
        Menu,
        Race,
        Pause
    }

    private World CurrentWorld => World.All[_world];

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        var folder = Path.Combine(AppContext.BaseDirectory, "Assets");
        foreach (var driver in Driver.All)
        {
            _models[driver.Model] = GltfModel.Load(Path.Combine(folder, $"{driver.Model}.glb"));
        }

        _sounds = _isSilent ? null : new KartSounds(Path.Combine(folder, "sounds"));
        StartRace(true);
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _landscape?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        switch (_screen)
        {
            case Screen.Menu:
                UpdateMenu();
                break;
            case Screen.Pause:
                UpdatePause();
                return;
            default:
                UpdateRace(elapsed);
                break;
        }

        foreach (var view in _views)
        {
            view.Update(_race.Track, elapsed);
        }

        UpdateEffects(elapsed);
        UpdateCamera(elapsed);
    }

    protected override Sun? GetSun()
    {
        var kart = _race.Player.Kart;
        var ahead = new Vector2(-MathF.Sin(_cameraYaw), -MathF.Cos(_cameraYaw)) * (_screen == Screen.Menu ? 0 : 26);
        return new Sun(s_sunWay, ToWorld(kart.Position + ahead, kart.Height), 48, 0.42f);
    }

    protected override void DrawWorld()
    {
        var (camera, target) = GetCamera();
        var view = Matrix.CreateLookAt(camera, target, Vector3.Up);
        var projection = CreateProjection(_view, 0.4f, 1600);
        var mist = CurrentWorld.Colors.SkyLow;
        _landscape!.Draw(view, projection, camera);

        Shapes.Begin(view, projection, mist, Landscape.FogStart, Landscape.FogEnd);
        foreach (var kart in _views)
        {
            kart.DrawKart(Shapes);
        }

        DrawItems();
        Shapes.End();

        _renderer.Begin(view, projection);
        _renderer.SetFog(mist, Landscape.FogStart, Landscape.FogEnd);
        _renderer.SetLight(new Vector3(0.6f, 0.6f, 0.66f), new Vector3(0.5f, 0.46f, 0.4f), s_sunWay);
        foreach (var kart in _views)
        {
            kart.DrawDriver(_renderer);
        }

        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        DrawEffects(Matrix.Invert(view));
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    protected override void DrawHud()
    {
        if (_screen == Screen.Menu)
        {
            DrawMenu();
            return;
        }

        DrawRaceHud();
        if (_screen == Screen.Pause)
        {
            DrawPause();
        }
        else if (_race.IsFinished)
        {
            DrawResults();
        }
    }

    private static string FormatTime(float seconds)
    {
        return $"{(int)seconds / 60}:{seconds % 60:00.00}";
    }

    private static string GetPlace(int rank)
    {
        return rank switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{rank}th" };
    }

    private static Color GetColor(Item item)
    {
        return item switch
        {
            Item.Turbo => new Color(214, 142, 84),
            Item.Comet => new Color(206, 110, 96),
            Item.Jelly => new Color(116, 176, 112),
            Item.Bubble => new Color(112, 164, 200),
            _ => new Color(204, 176, 112)
        };
    }

    private void StartRace(bool isNewWorld)
    {
        _race = new KartRace(Random, CurrentWorld, _driver);
        if (isNewWorld)
        {
            _landscape?.Dispose();
            _landscape = new Landscape(GraphicsDevice, _race.Track, _race.Pads);
            Background = CurrentWorld.Colors.SkyLow;
        }

        _views.Clear();
        _views.AddRange(_race.Racers.Select(racer => new KartView(racer, _models[racer.Kart.Driver.Model])));
        _puffs.Clear();
        _cameraYaw = _race.Player.Kart.Heading;
        _cameraHeight = _race.Player.Kart.Height;
        _isNewRecord = false;
        _wrongTime = 0;
    }

    private void UpdateMenu()
    {
        if (Input.IsPressed(Keys.Escape))
        {
            Exit();
            return;
        }

        var move = ReadMenuMove();
        _menuRow = (_menuRow + (int)move.Y + 2) % 2;
        if (move.X != 0)
        {
            var isWorld = _menuRow == 0;
            if (isWorld)
            {
                _world = (_world + (int)move.X + World.All.Count) % World.All.Count;
            }
            else
            {
                _driver = (_driver + (int)move.X + Driver.All.Count) % Driver.All.Count;
            }

            StartRace(isWorld);
        }

        if (Input.IsPressed(Keys.Enter, Keys.Space, Keys.J))
        {
            _screen = Screen.Race;
        }
    }

    private void UpdatePause()
    {
        _pauseItem = (_pauseItem + (int)ReadMenuMove().Y + s_pauseItems.Length) % s_pauseItems.Length;
        if (Input.IsPressed(Keys.Escape, Keys.K))
        {
            _screen = Screen.Race;
        }
        else if (Input.IsPressed(Keys.Enter, Keys.Space, Keys.J))
        {
            _screen = _pauseItem == 2 ? Screen.Menu : Screen.Race;
            if (_pauseItem > 0)
            {
                StartRace(false);
            }
        }
    }

    private void UpdateRace(float elapsed)
    {
        if (_race.IsFinished)
        {
            if (Input.IsPressed(Keys.Enter))
            {
                StartRace(false);
                return;
            }

            if (Input.IsPressed(Keys.Escape))
            {
                _screen = Screen.Menu;
                StartRace(false);
                _sounds?.Pause();
                return;
            }
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            (_screen, _pauseItem) = (Screen.Pause, 0);
            _sounds?.Pause();
            return;
        }

        var throttle = Input.RightTrigger - Input.LeftTrigger + (Input.IsDown(Keys.Up, Keys.W, Keys.J) ? 1 : 0) - (Input.IsDown(Keys.Down, Keys.S, Keys.K) ? 1 : 0);
        var steering = Input.Stick.X + (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0);
        var wasFinished = _race.IsFinished;
        _race.Update(new Orders(throttle, steering, Input.IsPressed(Keys.Space, Keys.LeftControl), Input.IsDown(Keys.Space, Keys.LeftControl),
            Input.IsPressed(Keys.E, Keys.RightShift)), elapsed);
        var player = _race.Player;
        if (!wasFinished && _race.IsFinished)
        {
            _isNewRecord = _records.Add(CurrentWorld, player.FinishTime!.Value, player.BestLap!.Value);
        }

        var nearest = _race.Track.FindNearest(player.Kart.Position);
        var isWrong = Vector2.Dot(player.Kart.Forward, _race.Track.GetDirection(nearest)) < -0.4f && player.Kart.SpinTime <= 0 && player.Kart.Speed > 2;
        _wrongTime = isWrong ? _wrongTime + elapsed : 0;
        PlaySounds(throttle, elapsed);
    }

    private void PlaySounds(float throttle, float elapsed)
    {
        var kart = _race.Player.Kart;
        _sounds?.Update(kart, throttle, _race.PlayerImpact, elapsed);
        if (kart.IsAirborne && !_wasAirborne && Input.IsPressed(Keys.Space, Keys.LeftControl))
        {
            _sounds?.Play("jump", 0.25f, 0.3f);
        }

        _wasAirborne = kart.IsAirborne;
        foreach (var (kind, racer) in _race.TakeEvents())
        {
            if (racer == _race.Player || kind == RaceEventKind.Slow)
            {
                _sounds?.Play(kind);
            }

            if (kind is RaceEventKind.Hit or RaceEventKind.Blocked or RaceEventKind.Box)
            {
                Scatter(racer.Kart, kind == RaceEventKind.Box ? s_gold : new Color(196, 170, 150));
            }
        }
    }

    /// <summary>
    /// Reads one step in the menu, from the arrows, the letters or the stick.
    /// </summary>
    private Vector2 ReadMenuMove()
    {
        var stick = Input.Stick;
        var isStickUsed = stick.Length() > 0.5f;
        var move = isStickUsed && !_wasStickUsed
            ? MathF.Abs(stick.X) > MathF.Abs(stick.Y) ? new Vector2(MathF.Sign(stick.X), 0) : new Vector2(0, -MathF.Sign(stick.Y))
            : Vector2.Zero;
        _wasStickUsed = isStickUsed;
        return move + new Vector2(
            (Input.IsPressed(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsPressed(Keys.Left, Keys.A) ? 1 : 0),
            (Input.IsPressed(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsPressed(Keys.Up, Keys.W) ? 1 : 0));
    }

    private void UpdateCamera(float elapsed)
    {
        var kart = _race.Player.Kart;
        // follows the path more than the nose, so that a drift shows the side of the kart and a spin does not turn the view
        var yaw = kart.SpinTime > 0 || kart.Speed < 3 ? kart.Heading : Kart.GetHeading(Vector2.Lerp(kart.Forward, Vector2.Normalize(kart.Velocity), 0.6f));
        _cameraYaw += MathHelper.WrapAngle(yaw - _cameraYaw) * (1 - MathF.Exp(-6 * elapsed));
        // softens the hops and the jumps
        _cameraHeight = MathHelper.Lerp(_cameraHeight, kart.IsAirborne ? _race.Track.GetGround(kart.Position) + ((kart.Height - _race.Track.GetGround(kart.Position)) * 0.4f)
            : kart.Height, 1 - MathF.Exp(-9 * elapsed));
        _view = MathHelper.Lerp(_view, kart.BoostTime > 0 && _screen == Screen.Race ? 71 : 66, 1 - MathF.Exp(-3 * elapsed));
    }

    private (Vector3 Position, Vector3 Target) GetCamera()
    {
        var kart = _race.Player.Kart;
        if (_screen == Screen.Menu)
        {
            // shows the front of the kart first, and leaves the left side of the screen to the menu
            var angle = kart.Heading + MathHelper.Pi + 0.5f + (0.35f * MathF.Sin(_time * 0.2f));
            var back = new Vector2(MathF.Sin(angle), MathF.Cos(angle));
            var side = new Vector2(-back.Y, back.X);
            return (ToWorld(kart.Position + (back * 6.2f), kart.Height + 2), ToWorld(kart.Position + (side * 2.1f), kart.Height + 1));
        }

        var forward = new Vector2(-MathF.Sin(_cameraYaw), -MathF.Cos(_cameraYaw));
        var position = kart.Position - (forward * 6.4f);
        var height = MathF.Max(_cameraHeight + 3, _race.Track.GetGround(position) + 1.5f);
        return (ToWorld(position, height), ToWorld(kart.Position + (forward * 5), _cameraHeight + 1.3f));
    }

    private static Vector3 ToWorld(Vector2 position, float height)
    {
        return new Vector3(position.X, height, position.Y);
    }

    private Vector3 OnGround(Vector2 position, float height)
    {
        return ToWorld(position, _race.Track.GetGround(position) + height);
    }

    private void Scatter(Kart kart, Color color)
    {
        for (var i = 0; i < 10; i++)
        {
            var move = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() * 0.8f, Random.NextSingle() - 0.5f) * 7;
            _puffs.Add(new Puff(ToWorld(kart.Position, kart.Height + 0.8f), move + ToWorld(kart.Velocity * 0.6f, 0), 0.7f, 0.22f, color));
        }
    }

    private void UpdateEffects(float elapsed)
    {
        for (var i = _puffs.Count - 1; i >= 0; i--)
        {
            var puff = _puffs[i];
            _puffs[i] = puff with { Position = puff.Position + (puff.Move * elapsed), Life = puff.Life - elapsed };
            if (_puffs[i].Life <= 0)
            {
                _puffs.RemoveAt(i);
            }
        }

        _trailTime += elapsed;
        if (_trailTime < TrailInterval * 0.99f || _screen != Screen.Race)
        {
            return;
        }

        _trailTime = 0;
        foreach (var kart in _race.Racers.Select(racer => racer.Kart).Where(kart => !kart.IsAirborne))
        {
            var isOnRoad = _race.Track.GetDistance(kart.Position) < Track.HalfWidth + 0.5f;
            if (kart.Drift == 0 && (isOnRoad || kart.Speed < 6))
            {
                continue;
            }

            var color = isOnRoad ? s_driftColors[kart.DriftLevel] : Color.Lerp(CurrentWorld.Colors.Ground, Color.White, 0.2f);
            foreach (var side in (float[])[-1, 1])
            {
                var wheel = kart.Position - (kart.Forward * 1.1f) + (kart.Right * side * 0.9f);
                var move = new Vector3(Random.NextSingle() - 0.5f, 0.8f + Random.NextSingle(), Random.NextSingle() - 0.5f);
                _puffs.Add(new Puff(ToWorld(wheel, kart.Height + 0.2f), move + ToWorld(kart.Velocity * 0.3f, 0), 0.4f, isOnRoad ? 0.3f : 0.5f, color));
            }
        }
    }

    private void DrawItems()
    {
        foreach (var box in _race.Boxes.Where(box => box.IsReady))
        {
            var turn = (_time * 1.2f) + box.Position.X;
            var place = OnGround(box.Position, 1.15f + (0.12f * MathF.Sin((_time * 1.8f) + box.Position.Y)));
            var world = Matrix.CreateRotationZ(0.6f) * Matrix.CreateRotationX(0.6f) * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(place);
            Shapes.Box(world, new Vector3(1.05f), new Color(104, 132, 178));
            foreach (var size in (Vector3[])[new(1.1f, 0.3f, 1.1f), new(0.3f, 1.1f, 1.1f), new(1.1f, 1.1f, 0.3f)])
            {
                Shapes.Box(world, size, s_gold);
            }
        }

        foreach (var comet in _race.Comets)
        {
            var world = Matrix.CreateScale(0.6f) * Matrix.CreateRotationX(_time * 6) * Matrix.CreateTranslation(OnGround(comet.Position, 0.9f));
            Solids.Ball(Shapes.Triangle, world, GetColor(Item.Comet), 10);
        }

        foreach (var jelly in _race.Jellies)
        {
            var wobble = 0.08f * MathF.Sin((_time * 3) + jelly.Position.X);
            var place = Matrix.CreateTranslation(OnGround(jelly.Position, 0.35f));
            Solids.Ball(Shapes.Triangle, Matrix.CreateScale(0.95f - wobble, 0.75f + wobble, 0.95f - wobble) * place, GetColor(Item.Jelly), 10);
            foreach (var side in (float[])[-1, 1])
            {
                var eye = Matrix.CreateScale(0.14f) * Matrix.CreateTranslation(side * 0.3f, 0.5f, 0.68f);
                Solids.Ball(Shapes.Triangle, eye * Matrix.CreateRotationY(_time * 0.5f) * place, new Color(48, 52, 56), 6);
            }
        }
    }

    private void DrawEffects(Matrix camera)
    {
        var (right, up) = (camera.Right, camera.Up);
        foreach (var kart in _race.Racers.Select(racer => racer.Kart))
        {
            Shapes.Disc(OnGround(kart.Position, 0.1f), 1.9f, Color.Black * (0.5f * Stage.SpotShare), Color.Transparent);
            if (kart.ShieldTime > 0)
            {
                // fades at the end, to tell that the bubble is about to go
                var strength = MathHelper.Clamp(kart.ShieldTime, 0.3f, 1);
                Shapes.Disc(ToWorld(kart.Position, kart.Height + 0.9f), right * 1.9f, up * 1.9f, GetColor(Item.Bubble) * 0.08f, GetColor(Item.Bubble) * (0.4f * strength));
            }

            if (kart.SlowTime > 0)
            {
                Shapes.Disc(ToWorld(kart.Position, kart.Height + 0.9f), right * 1.8f, up * 1.8f, GetColor(Item.Hourglass) * 0.35f, Color.Transparent);
            }
        }

        foreach (var comet in _race.Comets)
        {
            for (var i = 0; i < 8; i++)
            {
                var size = 1.1f - (i * 0.11f);
                var place = OnGround(comet.Position - (comet.Direction * i * 0.6f), 0.9f);
                Shapes.Disc(place, right * size, up * size, new Color(214, 150, 96) * (0.4f - (i * 0.045f)), Color.Transparent);
            }
        }

        foreach (var puff in _puffs)
        {
            var strength = MathHelper.Clamp(puff.Life * 2, 0, 0.7f);
            Shapes.Disc(puff.Position, right * puff.Size, up * puff.Size, puff.Color * strength, Color.Transparent);
        }
    }

    private void DrawMenu()
    {
        Hud.Rectangle(0, 0, 500, ScreenHeight, new Color(16, 18, 28) * 0.72f);
        Hud.Text("Comet Karts", 44, 60, s_gold, 6);
        var record = _records.Get(CurrentWorld);
        DrawChoice(0, 180, "World", CurrentWorld.Name, CurrentWorld.Description);
        Hud.Text(record is null ? "No time yet" : $"Best race {FormatTime(record.RaceTime)}   Best lap {FormatTime(record.LapTime)}", 44, 296, s_help);
        DrawChoice(1, 370, "Driver", Driver.All[_driver].Name, Driver.All[_driver].Description);
        Hud.Text(Input.HasGamePad ? "A: race   Back: quit" : "Space or Enter: race   Esc: quit", 44, ScreenHeight - 84, s_text);
        Hud.Text(Input.HasGamePad ? "Left stick: choose" : "Arrows: choose   F11: full screen", 44, ScreenHeight - 56, s_help);
    }

    private void DrawChoice(int row, float top, string title, string name, string description)
    {
        var isChosen = row == _menuRow;
        if (isChosen)
        {
            Hud.Rectangle(28, top - 12, 444, 106, Color.White * 0.08f);
            Hud.Rectangle(28, top - 12, 4, 106, s_gold);
        }

        Hud.Text(title, 44, top, s_help);
        Hud.Text(isChosen ? $"< {name} >" : name, 44, top + 26, isChosen ? s_gold : s_text, 3);
        Hud.Text(description, 44, top + 66, s_text);
    }

    private void DrawRaceHud()
    {
        var player = _race.Player;
        Hud.Text(GetPlace(_race.GetRank(player)), 24, 20, s_gold, 7);
        Hud.Text($"Lap {Math.Min(player.Counter.Laps + 1, KartRace.Laps)}/{KartRace.Laps}", 24, 92, s_text, 3);
        Hud.Text($"{FormatTime(player.FinishTime ?? _race.Time)}   Best lap {(player.BestLap is { } best ? FormatTime(best) : "-")}", 24, 126, s_text);
        DrawItem(player);
        DrawMap();
        Hud.Text(Input.HasGamePad
            ? "RT, LT: drive   Hold LB and turn: drift   RB in a drift: boost   X: item   Start: pause"
            : "Up, down: drive   Hold Space and turn: drift   Ctrl in a drift: boost   E: item   Esc: pause", 24, ScreenHeight - 30, s_help);

        if (_race.Countdown > 0)
        {
            Hud.CenteredText($"{MathF.Ceiling(_race.Countdown):0}", ScreenWidth / 2f, 170, s_gold, 13);
        }
        else if (_race.Time < 1.2f)
        {
            Hud.CenteredText("Go!", ScreenWidth / 2f, 170, new Color(136, 190, 128), 13);
        }
        else if (_wrongTime > 0.8f && !_race.IsFinished)
        {
            Hud.CenteredText("Turn around", ScreenWidth / 2f, 190, s_gold, 5);
        }
        else if (_race.Comets.Any(comet => comet.Target == player && Vector2.Distance(comet.Position, player.Kart.Position) < 45))
        {
            Hud.CenteredText("A comet comes!", ScreenWidth / 2f, 190, GetColor(Item.Comet), 4);
        }

        if (player.Kart.Drift != 0)
        {
            var ratio = player.Kart.DriftTime / Kart.DriftTimes[^1];
            Hud.Bar((ScreenWidth / 2f) - 130, ScreenHeight - 78, 260, 12, ratio, s_driftColors[player.Kart.DriftLevel]);
            var help = player.Kart.DriftLevel == 0 ? "Drift" : Input.HasGamePad ? "RB: boost" : "Ctrl: boost";
            Hud.CenteredText(help, ScreenWidth / 2f, ScreenHeight - 104, s_driftColors[player.Kart.DriftLevel], 3);
        }
    }

    private void DrawItem(Racer player)
    {
        const int size = 64;
        const int margin = 8;
        const int side = size + (2 * margin);
        var left = MathF.Round((ScreenWidth - side) / 2f);
        Hud.Rectangle(left - 3, 13, side + 6, side + 6, player.Item is { } held ? GetColor(held) * 0.7f : s_help * 0.35f);
        Hud.Rectangle(left, 16, side, side, new Color(16, 18, 28) * 0.85f);
        if (player.Item is { } item)
        {
            _icons ??= new ItemIcons(GraphicsDevice);
            Hud.Picture(_icons.Get(item, (int)MathF.Round(size * Hud.Scale)), left + margin, 16 + margin);
            Hud.CenteredText($"{item}", ScreenWidth / 2f, 16 + side + 9, GetColor(item));
        }
    }

    private void DrawMap()
    {
        const float scale = 0.72f;
        var track = _race.Track;
        var points = Enumerable.Range(0, track.Count).Select(i => track[i]).ToList();
        var origin = new Vector2(ScreenWidth - 28 - (points.Max(point => point.X) * scale), 28 - (points.Min(point => point.Y) * scale));
        foreach (var point in points.Select(point => origin + (point * scale)))
        {
            Hud.Rectangle(point.X - 3, point.Y - 3, 7, 7, new Color(16, 18, 28) * 0.45f);
        }

        foreach (var racer in _race.Racers.Reverse())
        {
            var point = origin + (racer.Kart.Position * scale);
            var size = racer == _race.Player ? 6 : 4;
            Hud.Rectangle(point.X - size - 1, point.Y - size - 1, (size * 2) + 2, (size * 2) + 2, racer == _race.Player ? s_text : new Color(24, 24, 32));
            Hud.Rectangle(point.X - size + 1, point.Y - size + 1, (size * 2) - 2, (size * 2) - 2, racer.Kart.Driver.Color);
        }
    }

    private void DrawPause()
    {
        Hud.Rectangle(0, 0, ScreenWidth, ScreenHeight, new Color(16, 18, 28) * 0.6f);
        Hud.CenteredText("Pause", ScreenWidth / 2f, 200, s_gold, 6);
        for (var i = 0; i < s_pauseItems.Length; i++)
        {
            Hud.CenteredText(i == _pauseItem ? $"> {s_pauseItems[i]} <" : s_pauseItems[i], ScreenWidth / 2f, 300 + (i * 44), i == _pauseItem ? s_gold : s_text, 3);
        }
    }

    private void DrawResults()
    {
        const float width = 560;
        var left = (ScreenWidth - width) / 2;
        Hud.Rectangle(left, 150, width, 350, new Color(16, 18, 28) * 0.78f);
        Hud.CenteredText(_race.GetRank(_race.Player) == 1 ? "Victory!" : $"{GetPlace(_race.GetRank(_race.Player))} place", ScreenWidth / 2f, 172, s_gold, 5);
        Hud.CenteredText(_isNewRecord ? "The best race here so far" : $"Best race {FormatTime(_records.Get(CurrentWorld)!.RaceTime)}", ScreenWidth / 2f, 222, s_text);
        var top = 258f;
        foreach (var (racer, i) in _race.Rank().Select((racer, i) => (racer, i)))
        {
            var color = racer == _race.Player ? s_gold : s_text;
            Hud.Rectangle(left + 40, top, 14, 14, racer.Kart.Driver.Color);
            Hud.Text($"{i + 1}  {racer.Kart.Driver.Name}", left + 68, top, color);
            Hud.Text(racer.FinishTime is { } time ? FormatTime(time) : "still racing", left + 380, top, color);
            top += 30;
        }

        Hud.CenteredText(Input.HasGamePad ? "Start: race again   Back: menu" : "Enter: race again   Esc: menu", ScreenWidth / 2f, 464, s_help);
    }

    private readonly record struct Puff(Vector3 Position, Vector3 Move, float Life, float Size, Color Color);
}
