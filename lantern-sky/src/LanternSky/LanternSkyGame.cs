using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;

namespace LanternSky;

public sealed class LanternSkyGame : SampleGame
{
    private const float LineTime = 5.2f;
    private const float RibbonTime = 1.1f;

    private static readonly Color s_panel = new(20, 22, 40);
    private static readonly Color s_chosen = new(62, 74, 120);
    private static readonly Color s_gold = new(240, 200, 130);
    private static readonly Color s_pale = new(206, 210, 226);
    private static readonly Color s_mark = new(214, 176, 255);
    private static readonly Color s_flame = new(255, 196, 120);

    private readonly bool _isScripted;
    private readonly SaveFile _file = SaveFile.CreateDefault();
    private readonly Queue<string> _lines = [];
    private readonly List<(Vector3 Left, Vector3 Right, float Age)> _ribbon = [];
    private readonly List<(Vector3 Place, Vector3 Speed, float Life, float Size, Color Color)> _sparks = [];
    private readonly List<(Vector3 Place, Vector3 Speed, float Size, int Seed)> _pieces = [];
    private Progress _progress;
    private Screen _screen = Screen.Title;
    private Screen _home = Screen.Title;
    private Voyage _voyage = null!;
    private Look _look = null!;
    private Landscape? _landscape;
    private ShipModel _ship = null!;
    private SkySounds _sounds = null!;
    private Vector2 _mouse;
    // is the place of the sight, from -1 to 1 on each axis with up as positive, while the pilot aims
    private Vector2? _sight;
    private float _aimed;
    private float _lostTime;
    private Vector3 _eye;
    private Vector3 _aim;
    private Vector3 _lastPlace;
    private string _line = string.Empty;
    private float _lens = 58;
    private float _time;
    private float _lineTime;
    private float _dark = 1;
    private float _flown;
    private float _fired;
    private int _rolled;
    private int _row;
    private int _chosenRegion;
    private int _livery;
    private bool _isAutomatic;
    private bool _hidesTexts;
    private int? _nextRegion;

    public LanternSkyGame(SampleOptions options)
        : base("Lantern Sky", options)
    {
        _isScripted = options.IsScripted;
        // opens everything for a script, which must not depend on the games of the user
        _progress = _isScripted ? Progress.Start with { Open = Region.All.Count - 1 } : _file.Load();
        _chosenRegion = _progress.Region;
        LeavesOnEscape = false;
        Input.Map(Buttons.RightTrigger, Keys.Space);
        Input.Map(Buttons.RightShoulder, Keys.E);
        Input.Map(Buttons.LeftShoulder, Keys.E);
        Input.Map(Buttons.A, Keys.LeftShift);
        Input.Map(Buttons.LeftTrigger, Keys.LeftControl);
        Input.Map(Buttons.B, Keys.E);
        Input.Map(Buttons.Y, Keys.Tab);
        Input.Map(Buttons.X, Keys.C);
        // leaves the full screen to the settings, because a hard turn can press the stick by accident
        Input.Unmap(Buttons.RightStick);
    }

    private enum Screen
    {
        Title,
        Help,
        Flight,
        Pause,
        Settings,
        End
    }

    private bool HasMenu => _screen is Screen.Title or Screen.Pause or Screen.Settings;

    private bool IsPaused => _screen == Screen.Pause || (_screen == Screen.Settings && _home == Screen.Pause);

    private bool IsAtTitle => _screen == Screen.Title || (_screen == Screen.Settings && _home == Screen.Title);

    private bool IsLeaving => Input.IsPressed(Keys.Escape) || Input.IsButtonPressed(Buttons.B);

    private bool HasPad => Input.Device == InputDevice.GamePad;

    protected override void LoadContent()
    {
        base.LoadContent();
        (Stage.ShadeReach, Stage.ShadeEnd, Stage.Glow, Stage.GlowStart) = (5, 420, 0.42f, 0.95f);
        _look = Look.Get(Region.All[_chosenRegion].Kind);
        _ship = new ShipModel(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets", "Ship"), _look);
        _sounds = new SkySounds(Path.Combine(AppContext.BaseDirectory, "Assets"));
        Enter(_chosenRegion);
    }

    protected override void UnloadContent()
    {
        _landscape?.Dispose();
        _ship.Dispose();
        _sounds.Dispose();
        base.UnloadContent();
    }

    protected override Sun? GetSun()
    {
        return new Sun(-_look.Sky.SunWay, _voyage.Flight.Position + (_voyage.Flight.Forward * 110), 210, 1);
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        if (Input.IsPressed(Keys.H))
        {
            _hidesTexts = !_hidesTexts;
        }

        if (HasMenu)
        {
            StepMenu();
        }
        else if (_screen is Screen.Help or Screen.End)
        {
            if (Input.IsPressed(Keys.Enter, Keys.Space, Keys.LeftShift) || IsLeaving)
            {
                (_screen, _row) = (Screen.Title, 0);
            }
        }
        // keeps the key for the next region once every lantern burns, as the goal says
        else if (Input.IsPressed(Keys.Escape) || (Input.IsPressed(Keys.Enter) && !_voyage.IsDone))
        {
            (_screen, _row) = (Screen.Pause, 0);
        }

        HoldsMouse = _screen == Screen.Flight;
        ChoosesWithStick = _screen != Screen.Flight;
        var isFlying = !IsPaused;
        _sounds.Update(_voyage, isFlying, _screen == Screen.Flight, _dark, elapsed);
        Fade(elapsed);
        if (isFlying)
        {
            StepFlight(elapsed);
        }
    }

    protected override void DrawWorld()
    {
        var view = Matrix.CreateLookAt(_eye, _aim, Vector3.Up);
        var projection = CreateProjection(_lens, 1, 9500);
        Stage.DrawSky(_look.Sky with { Time = _time }, view, projection);
        DrawPlanet(view, projection);
        _landscape!.Draw(view, projection, _voyage, _time);
        foreach (var foe in _voyage.Foes)
        {
            _ship.DrawDark(Matrix.CreateScale(foe.Size) * Matrix.CreateWorld(foe.Position, GetWay(foe.Velocity), Vector3.Up), view, projection, foe.Mark);
        }

        DrawBoss(view, projection);
        DrawPieces(view, projection);
        DrawBirds(view, projection);
        Shapes.Begin(view, projection, _look.Sky.Low, _look.FogStart, _look.FogEnd);
        ErrandPainter.DrawBodies(Shapes, _voyage, _eye, _time);
        Shapes.End();

        if (_voyage.Dark < 0.98f)
        {
            _ship.Draw(_voyage.Flight.World, view, projection, _livery);
        }

        if (!Stage.IsShadow)
        {
            DrawLights(view, projection);
            Weather.Draw(Shapes, _look.Weather, view, projection, _time, _voyage.Flight.Forward * _voyage.Flight.Speed);
        }
    }

    protected override void DrawHud()
    {
        if (_screen == Screen.Flight && !_hidesTexts)
        {
            DrawFlightHud();
        }

        var dark = MathF.Max(_dark, _voyage.Dark);
        if (dark > 0)
        {
            Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, new Color(12, 12, 26) * dark);
        }

        switch (_screen)
        {
            case Screen.Title:
                DrawTitle();
                break;
            case Screen.Pause:
                DrawMenu("Pause", GetPauseRows(), 250, ScreenWidth / 2f);
                break;
            case Screen.Settings:
                DrawSettings();
                break;
            case Screen.Help:
                DrawHelp();
                break;
            case Screen.End:
                DrawEnd();
                break;
        }
    }

    private static Vector3 GetWay(Vector3 velocity)
    {
        return velocity.LengthSquared() > 0.01f ? Vector3.Normalize(velocity) : Vector3.Forward;
    }

    private void Enter(int region)
    {
        _chosenRegion = region;
        _voyage = new Voyage(Region.All[region], Random);
        _look = Look.Get(_voyage.Region.Kind);
        _landscape?.Dispose();
        _landscape = new Landscape(GraphicsDevice, _voyage, _look);
        _ship.SetLook(_look);
        Stage.GlowStart = _look.GlowStart;
        _sounds.StartMusic(_voyage.Region.Kind);
        _ribbon.Clear();
        _sparks.Clear();
        _pieces.Clear();
        _lines.Clear();
        _lineTime = 0;
        (_flown, _mouse, _sight, _isAutomatic, _nextRegion) = (0, Vector2.Zero, null, false, null);
        PlaceCamera(1);
        if (_screen == Screen.Flight)
        {
            foreach (var line in _voyage.Region.Opening)
            {
                _lines.Enqueue(line);
            }
        }
    }

    private void Save(Progress progress)
    {
        _progress = progress;
        if (!_isScripted)
        {
            _file.Save(progress);
        }
    }

    private void KeepMotes()
    {
        Save(_progress.WithMotes(_chosenRegion, _voyage.MotesFound));
    }

    /// <summary>
    /// Makes the picture dark before another region, and clear again after it.
    /// </summary>
    private void Fade(float elapsed)
    {
        _dark = MathHelper.Clamp(_dark + (_nextRegion is null ? -elapsed : elapsed * 1.4f), 0, 1);
        if (_nextRegion is { } region && _dark >= 1)
        {
            Enter(region);
        }
    }

    private void StepMenu()
    {
        var rows = _screen switch { Screen.Title => GetTitleRows(), Screen.Pause => GetPauseRows(), _ => GetSettingsRows() };
        var isUp = Input.IsRepeated(Keys.Up, Keys.W);
        var isDown = Input.IsRepeated(Keys.Down, Keys.S);
        _row = (_row + (isDown ? 1 : 0) - (isUp ? 1 : 0) + rows.Count) % rows.Count;
        var side = (Input.IsPressed(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsPressed(Keys.Left, Keys.A) ? 1 : 0);
        if (side != 0 && _screen == Screen.Title && _row == 0)
        {
            var region = Math.Clamp((_nextRegion ?? _chosenRegion) + side, 0, _progress.Open);
            _nextRegion = region != _chosenRegion ? region : null;
        }

        var isTurned = side != 0 && ((_screen == Screen.Title && _row == 1) || (_screen == Screen.Settings && _row is >= 0 and <= 3));
        if (IsLeaving && _screen == Screen.Pause)
        {
            _screen = Screen.Flight;
        }
        else if (IsLeaving && _screen == Screen.Settings)
        {
            LeaveSettings();
        }
        else if (Input.IsPressed(Keys.Enter, Keys.LeftShift) || isTurned)
        {
            Choose(_row);
        }
    }

    private void Choose(int row)
    {
        switch (_screen, row)
        {
            case (Screen.Title, 0):
                _screen = Screen.Flight;
                _nextRegion ??= _chosenRegion;
                break;
            case (Screen.Title, 1):
                _livery = (_livery + 1) % _ship.LiveryCount;
                break;
            case (Screen.Title, 2):
            case (Screen.Pause, 1):
                (_home, _screen, _row) = (_screen, Screen.Settings, 0);
                break;
            case (Screen.Settings, 0):
                Save(_progress with { IsInverted = !_progress.IsInverted });
                break;
            case (Screen.Settings, 1):
                Save(_progress with { HasFreeAim = !_progress.HasFreeAim });
                break;
            case (Screen.Settings, 2):
                _hidesTexts = !_hidesTexts;
                break;
            case (Screen.Settings, 3):
                ToggleFullScreen();
                break;
            case (Screen.Settings, 4):
                OpenVideo();
                break;
            case (Screen.Settings, _):
                LeaveSettings();
                break;
            case (Screen.Title, 3):
                _screen = Screen.Help;
                break;
            case (Screen.Title, _):
                Exit();
                break;
            case (_, 0):
                _screen = Screen.Flight;
                break;
            case (_, _):
                KeepMotes();
                (_screen, _row, _nextRegion) = (Screen.Title, 0, _chosenRegion);
                break;
        }
    }

    private void LeaveSettings()
    {
        // comes back to the row that led here
        (_screen, _row) = (_home, _home == Screen.Title ? 2 : 1);
    }

    private IReadOnlyList<string> GetTitleRows()
    {
        return
        [
            $"Fly: {Region.All[_nextRegion ?? _chosenRegion].Name}", $"Colors of the ship: {_livery + 1} of {_ship.LiveryCount}",
            "Settings", "How to fly", "Quit"
        ];
    }

    private IReadOnlyList<string> GetSettingsRows()
    {
        return
        [
            $"Invert up and down: {(_progress.IsInverted ? "Yes" : "No")}", $"Free aim: {(_progress.HasFreeAim ? "Yes" : "No")}",
            $"Texts in flight: {(_hidesTexts ? "Hidden" : "Shown")}",
            $"Full screen: {(IsFullScreen ? "Yes" : "No")}", "Video", "Back"
        ];
    }

    private IReadOnlyList<string> GetPauseRows()
    {
        return ["Fly on", "Settings", "Back to the title"];
    }

    private void StepFlight(float elapsed)
    {
        // starts the tale when the picture is clear, so that no line is missed
        var isTelling = _screen == Screen.Flight && _dark <= 0;
        _voyage.Step(isTelling ? ReadControls(elapsed) : AutoPilot.Decide(_voyage), elapsed);
        _flown += isTelling ? elapsed : 0;
        _lostTime -= isTelling ? elapsed : 0;
        foreach (var happened in _voyage.TakeEvents())
        {
            Handle(happened);
        }

        foreach (var place in _voyage.TakeGone())
        {
            Burst(place, new Color(136, 92, 206), 12, 60);
            Burst(place, new Color(226, 118, 50), 16, 36);
            Break(place);
        }

        _lineTime = isTelling ? MathF.Max(0, _lineTime - elapsed) : _lineTime;
        if (_lineTime <= 0 && _lines.Count > 0 && isTelling)
        {
            (_line, _lineTime) = (_lines.Dequeue(), LineTime);
        }

        if (isTelling && _voyage.IsDone && _nextRegion is null && Input.IsPressed(Keys.Enter))
        {
            FlyOn();
        }

        StepRibbon(elapsed);
        PlaceCamera(1 - MathF.Exp(-5.5f * elapsed));
        var isHurt = _voyage.ShieldLight > 0.9f && _voyage.Shield < Voyage.MaxShield;
        Input.Vibrate(isHurt ? 0.4f : 0, _voyage.Flight.IsBoosting ? 0.12f : 0);
    }

    private Controls ReadControls(float elapsed)
    {
        if (Input.IsPressed(Keys.Tab))
        {
            _isAutomatic = !_isAutomatic;
        }

        if (Input.IsPressed(Keys.C))
        {
            _livery = (_livery + 1) % _ship.LiveryCount;
        }

        MoveSight(elapsed);
        // keeps the move of the mouse for a moment, as a stick that comes back slowly
        _mouse += _sight is null ? Input.MouseMove / 260 : Vector2.Zero;
        _mouse = Vector2.Clamp(_mouse, -Vector2.One, Vector2.One) * MathF.Exp(-1.7f * elapsed);
        var keys = new Vector2(
            (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0) - (Input.IsDown(Keys.Down, Keys.S) ? 1 : 0));
        // leaves the right stick to the sight, so that the ship still steers while the pilot aims
        var stick = Input.Stick + (_sight is null ? Input.RightStick : Vector2.Zero);
        var turn = keys.X + stick.X + _mouse.X;
        var climb = (keys.Y + stick.Y - _mouse.Y) * (_progress.IsInverted ? -1 : 1);
        var isFiring = Input.IsDown(Keys.Space) || Input.IsMouseDown;
        _fired += isFiring ? elapsed : 0;
        // gives the ship back as soon as the pilot wants to steer
        _isAutomatic &= MathF.Abs(turn) < 0.4f && MathF.Abs(climb) < 0.4f;
        var controls = _isAutomatic ? AutoPilot.Decide(_voyage)
            : new Controls(turn, climb, Input.IsDown(Keys.LeftShift, Keys.RightShift), Input.IsDown(Keys.LeftControl, Keys.RightControl), isFiring, Input.IsPressed(Keys.E) || Input.IsRightClicked);
        return _sight is { } sight ? controls with { IsSlow = true, IsFast = false, IsFiring = isFiring, Sight = CreateSight(sight) } : controls;
    }

    /// <summary>
    /// Brings the sight up while the pilot holds the key of it, and moves it over the screen.
    /// </summary>
    private void MoveSight(float elapsed)
    {
        if (!_progress.HasFreeAim || !Input.IsDown(Keys.LeftControl, Keys.RightControl))
        {
            _sight = null;
            return;
        }

        if (_sight is null)
        {
            // starts on what the ship aims at, or far ahead of its nose
            var start = Project(_voyage.Target ?? (_voyage.Flight.Position + (_voyage.Flight.Forward * 460))) ?? new Vector2(ScreenWidth, ScreenHeight) / 2;
            _sight = new Vector2((start.X * 2 / ScreenWidth) - 1, 1 - (start.Y * 2 / ScreenHeight));
        }

        _aimed += elapsed;
        var aspect = ScreenWidth / (float)ScreenHeight;
        var stick = Input.RightStick;
        // moves slowly for a small push, which a fine aim needs
        var move = (stick * stick.Length() * 1.9f * elapsed) + (new Vector2(Input.MouseMove.X, -Input.MouseMove.Y) / 420);
        _sight = Vector2.Clamp(_sight.Value + new Vector2(move.X / aspect, move.Y), new Vector2(-0.9f, -0.85f), new Vector2(0.9f, 0.85f));
    }

    private Sight CreateSight(Vector2 place)
    {
        var ahead = Vector3.Normalize(_aim - _eye);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.Up));
        var up = Vector3.Cross(right, ahead);
        var height = MathF.Tan(MathHelper.ToRadians(_lens) / 2);
        var way = ahead + (right * (place.X * height * ScreenWidth / ScreenHeight)) + (up * (place.Y * height));
        return new Sight(_eye, Vector3.Normalize(way));
    }

    private void Handle(VoyageEvent happened)
    {
        _sounds.Play(happened);
        switch (happened)
        {
            case VoyageEvent.ErrandStep:
                Burst(_voyage.Flight.Position + (_voyage.Flight.Forward * _voyage.Flight.Speed * 0.1f), s_flame, 6, 26);
                break;
            case VoyageEvent.ErrandDone when _voyage.Next is { } next:
                Burst(next.Flame, s_flame, 26, 60);
                break;
            case VoyageEvent.ErrandLost:
                _lostTime = 5;
                break;
            case VoyageEvent.Rolled:
                _rolled++;
                break;
            case VoyageEvent.Lit when _screen == Screen.Flight:
                _lines.Clear();
                _lines.Enqueue(_voyage.LastLine!);
                _lineTime = 0;
                KeepMotes();
                break;
            case VoyageEvent.RegionDone when _screen == Screen.Flight:
                Save(_progress with { Open = Math.Max(_progress.Open, Math.Min(_chosenRegion + 1, Region.All.Count - 1)) });
                break;
            case VoyageEvent.Mote or VoyageEvent.Dodged:
                Burst(_voyage.Flight.Position + (_voyage.Flight.Forward * _voyage.Flight.Speed * 0.1f), s_flame, 8, 34);
                break;
        }
    }

    private void FlyOn()
    {
        KeepMotes();
        if (_chosenRegion == Region.All.Count - 1)
        {
            Save(_progress with { IsFinished = true });
            _screen = Screen.End;
            return;
        }

        Save(_progress with { Region = _chosenRegion + 1 });
        _nextRegion = _chosenRegion + 1;
    }

    private void Burst(Vector3 place, Color color, int count, float speed)
    {
        for (var i = 0; i < count; i++)
        {
            var way = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() - 0.5f, Random.NextSingle() - 0.5f);
            // stays with the ship when it is near, or the sparks would be behind the camera at once
            var follow = Vector3.Distance(place, _voyage.Flight.Position) < 30 ? _voyage.Flight.Forward * _voyage.Flight.Speed * 0.8f : Vector3.Zero;
            _sparks.Add((place, (way * speed) + follow, 1, (speed / 26) + Random.NextSingle(), color));
        }
    }

    /// <summary>
    /// Lets the parts of a foe fall to the ground.
    /// </summary>
    private void Break(Vector3 place)
    {
        for (var i = 0; i < 9; i++)
        {
            var way = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() * 0.8f, Random.NextSingle() - 0.5f);
            _pieces.Add((place + (way * 4), way * 58, 1.2f + (Random.NextSingle() * 2.4f), Random.Next(1, 90)));
        }
    }

    private void StepPieces(float elapsed)
    {
        for (var i = _pieces.Count - 1; i >= 0; i--)
        {
            var piece = _pieces[i];
            var speed = piece.Speed - new Vector3(0, 34 * elapsed, 0);
            _pieces[i] = piece with { Place = piece.Place + (speed * elapsed), Speed = speed };
            // goes on under the ground, so that no piece disappears in sight
            if (piece.Place.Y < _voyage.Land.GetFloor(new Vector2(piece.Place.X, piece.Place.Z)) - 8)
            {
                _pieces.RemoveAt(i);
            }
        }
    }

    private void StepRibbon(float elapsed)
    {
        StepPieces(elapsed);
        var world = _voyage.Flight.World;
        if (_voyage.Dark > 0)
        {
            _ribbon.Clear();
        }

        for (var i = 0; i < _ribbon.Count; i++)
        {
            _ribbon[i] = _ribbon[i] with { Age = _ribbon[i].Age + elapsed };
        }

        _ribbon.RemoveAll(part => part.Age > RibbonTime);
        // adds a point at a fixed distance, so that the ribbon is the same at each frame rate
        var left = Vector3.Transform(new Vector3(-2.5f, 0.35f, 2.4f), world);
        if (_ribbon.Count == 0 || Vector3.Distance(_ribbon[^1].Left, left) > 2.5f)
        {
            _ribbon.Add((left, Vector3.Transform(new Vector3(2.5f, 0.35f, 2.4f), world), 0));
        }

        var flight = _voyage.Flight;
        var floor = _voyage.Land.GetFloor(new Vector2(flight.Position.X, flight.Position.Z));
        // throws up some mist when the ship is close to the water or the clouds
        if (floor <= _voyage.Land.Surface && flight.Position.Y - floor < 13 && Random.NextSingle() < elapsed * 50)
        {
            var side = Random.Next(2) == 0 ? 1 : -1;
            var place = new Vector3(flight.Position.X, floor + 0.6f, flight.Position.Z) + (world.Right * side * 1.6f);
            _sparks.Add((place, (world.Right * side * 7) + new Vector3(0, 3, 0) + (flight.Forward * 14), 1, 2.4f, new Color(90, 100, 110)));
        }

        for (var i = _sparks.Count - 1; i >= 0; i--)
        {
            var spark = _sparks[i];
            _sparks[i] = spark with { Place = spark.Place + (spark.Speed * elapsed), Life = spark.Life - (elapsed * 1.1f) };
            if (_sparks[i].Life <= 0)
            {
                _sparks.RemoveAt(i);
            }
        }
    }

    private void PlaceCamera(float amount)
    {
        var flight = _voyage.Flight;
        var speed = MathHelper.Clamp((flight.Speed - Flight.Cruise) / (Flight.Fast - Flight.Cruise), 0, 1);
        // turns less up and down than the ship, which keeps the horizon calm
        var way = Flight.GetForward(flight.Yaw, flight.Pitch * 0.75f);
        var side = IsAtTitle ? Vector3.Cross(way, Vector3.Up) * 5 : Vector3.Zero;
        var eye = flight.Position - (way * ((IsAtTitle ? 14 : 21) + (speed * 5))) + new Vector3(0, 5.6f, 0) + side;
        var floor = _voyage.Land.GetFloor(new Vector2(eye.X, eye.Z)) + 3.5f;
        eye.Y = MathF.Max(eye.Y, floor);
        // follows the place at once and the angle slowly, or the ship would shake at a high speed
        var offset = Vector3.Lerp(_eye - _lastPlace, eye - flight.Position, amount);
        _eye = flight.Position + (amount >= 1 ? eye - flight.Position : offset);
        _eye.Y = MathF.Max(_eye.Y, _voyage.Land.GetFloor(new Vector2(_eye.X, _eye.Z)) + 3);
        _aim = flight.Position + (way * 46) + new Vector3(0, 4, 0) + (side * 0.6f);
        _lens = MathHelper.Lerp(_lens, 58 + (speed * 13), amount * 0.5f);
        _lastPlace = flight.Position;
    }

    private void DrawPlanet(Matrix view, Matrix projection)
    {
        if (Stage.IsShadow)
        {
            return;
        }

        const int sides = 64;
        var way = Vector3.Normalize(_look.PlanetWay);
        var center = _eye + (way * 6000);
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
        var up = Vector3.Cross(right, way);
        var (low, light) = (_look.Sky.Low.ToVector3(), _look.PlanetColor.ToVector3());
        var sun = Vector3.Normalize(_look.Sky.SunWay);
        // draws the far half of the ring, the ball, then the near half
        Shapes.BlendState = BlendState.NonPremultiplied;
        Shapes.Begin(view, projection);
        GraphicsDevice.DepthStencilState = DepthStencilState.None;
        DrawRing(true);
        for (var ring = 0; ring < 14; ring++)
        {
            for (var side = 0; side < sides; side++)
            {
                var (a, b, c, d) = (GetBall(ring, side), GetBall(ring, side + 1), GetBall(ring + 1, side + 1), GetBall(ring + 1, side));
                Shapes.Triangle(a.Place, b.Place, c.Place, a.Color, b.Color, c.Color);
                Shapes.Triangle(a.Place, c.Place, d.Place, a.Color, c.Color, d.Color);
            }
        }

        DrawRing(false);
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;

        (Vector3 Place, Color Color) GetBall(int ring, int side)
        {
            const float size = 760;
            var (sin, cos) = MathF.SinCos(MathHelper.PiOver2 * ring / 14);
            var (sideSin, sideCos) = MathF.SinCos(MathHelper.TwoPi * side / sides);
            var normal = (((right * sideCos) + (up * sideSin)) * sin) - (way * cos);
            // comes out of the haze only where the sun reaches it, as the moon does by day
            var shine = Noise.Smooth((Vector3.Dot(normal, Vector3.Normalize(sun - (way * 0.9f))) + 0.25f) / 1.1f);
            var band = 0.9f + (0.1f * MathF.Sin((Vector3.Dot(normal, up) * 17) + (Vector3.Dot(normal, right) * 2)));
            return (center + (normal * size), new Color(new Vector4(Vector3.Lerp(low, light * band, 0.85f), 0.12f + (0.66f * shine))));
        }

        void DrawRing(bool isFar)
        {
            var axis = Vector3.Normalize((up * 1f) + (right * 0.34f) - (way * 0.3f));
            var one = Vector3.Normalize(Vector3.Cross(axis, way));
            var other = Vector3.Cross(axis, one);
            foreach (var (inner, outer, alpha) in ((float, float, float)[])[(1010, 1190, 0.32f), (1215, 1420, 0.46f), (1440, 1530, 0.22f)])
            {
                for (var side = 0; side < sides * 2; side++)
                {
                    var (sin, cos) = MathF.SinCos(MathHelper.Pi * side / sides);
                    var (nextSin, nextCos) = MathF.SinCos(MathHelper.Pi * (side + 1) / sides);
                    var (first, next) = ((one * cos) + (other * sin), (one * nextCos) + (other * nextSin));
                    if (Vector3.Dot(first + next, way) > 0 == isFar)
                    {
                        Shapes.Quad(center + (first * inner), center + (next * inner), center + (next * outer), center + (first * outer), new Color(new Vector4(light, alpha)));
                    }
                }
            }
        }
    }

    private void DrawPieces(Matrix view, Matrix projection)
    {
        Shapes.Begin(view, projection, _look.Sky.Low, _look.FogStart, _look.FogEnd);
        foreach (var (place, _, size, seed) in _pieces)
        {
            var turn = Matrix.CreateFromYawPitchRoll(_time * (1 + (seed % 5)), (_time * 2.3f) + seed, 0);
            Shapes.Rock(turn * Matrix.CreateTranslation(place), new Vector3(size, size * 0.4f, size * 1.5f), new Color(58, 46, 84), seed);
        }

        Shapes.End();
    }

    private void DrawBoss(Matrix view, Matrix projection)
    {
        if (_voyage.Boss is not { } boss)
        {
            return;
        }

        if (boss.Kind == BossKind.Giant)
        {
            _ship.DrawDark(boss.World, view, projection, boss.Mark * 0.35f);
            return;
        }

        Shapes.Begin(view, projection, _look.Sky.Low, _look.FogStart, _look.FogEnd);
        if (boss.Kind == BossKind.Serpent)
        {
            DrawSerpent(boss);
        }
        else
        {
            foreach (var knot in boss.Knots)
            {
                var color = Color.Lerp(new Color(44, 34, 66), new Color(190, 140, 120), knot.Mark * 0.7f);
                var turn = Matrix.CreateFromYawPitchRoll(_time * 0.3f, (knot.Index * 1.26f) + (_time * 0.2f), 0) * Matrix.CreateTranslation(knot.Position);
                Shapes.Rock(turn, new Vector3(25), color, (knot.Index * 12) + 3);
            }
        }

        Shapes.End();
    }

    /// <summary>
    /// Draws a long smooth body with a fin on its back, two wide fins behind its head, and a tail.
    /// </summary>
    private void DrawSerpent(Boss boss)
    {
        const int sides = 12;
        const int parts = 4;
        var body = boss.Body;
        var count = (body.Count - 1) * parts;
        var (dark, light, edge) = (new Color(26, 26, 52), new Color(64, 68, 116), new Color(96, 210, 222));
        var rings = new (Vector3 Middle, Vector3 Side, Vector3 Up, float Size)[count + 1];
        for (var i = 0; i <= count; i++)
        {
            var (at, part) = (Math.Min(i / parts, body.Count - 2), 0f);
            part = (i - (at * parts)) / (float)parts;
            var middle = Vector3.CatmullRom(body[Math.Max(0, at - 1)], body[at], body[at + 1], body[Math.Min(body.Count - 1, at + 2)], part);
            var way = Vector3.Normalize(body[at] - body[at + 1]);
            var side = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
            var along = i / (float)count;
            // starts narrow at the mouth, is wide behind the head, and ends in a point
            var size = 10.5f * MathF.Pow(MathF.Min(1, (along * 13) + 0.1f), 0.6f) * MathF.Pow(1 - along, 0.55f);
            rings[i] = (middle, side, Vector3.Cross(side, way), size);
        }

        for (var i = 0; i < count; i++)
        {
            for (var j = 0; j < sides; j++)
            {
                var (a, b, c, d) = (GetSkin(i, j), GetSkin(i, j + 1), GetSkin(i + 1, j + 1), GetSkin(i + 1, j));
                Shapes.Triangle(a.Place, b.Place, c.Place, a.Color, b.Color, c.Color);
                Shapes.Triangle(a.Place, c.Place, d.Place, a.Color, c.Color, d.Color);
            }

            var (from, to) = (rings[i], rings[i + 1]);
            var (low, high) = (GetFin(i), GetFin(i + 1));
            var (foot, nextFoot) = (from.Middle + (from.Up * from.Size * 0.9f), to.Middle + (to.Up * to.Size * 0.9f));
            Shapes.Triangle(foot, nextFoot, nextFoot + (to.Up * high), light, light, edge);
            Shapes.Triangle(foot, nextFoot + (to.Up * high), foot + (from.Up * low), light, edge, edge);
        }

        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            Wing(rings[7], side, 26);
            Wing(rings[34], side, 14);
            Wing(rings[count - 3], side, 12);
            var head = rings[2];
            Shapes.Rock(Matrix.CreateTranslation(head.Middle + (head.Side * side * head.Size * 0.72f) + (head.Up * head.Size * 0.5f)), new Vector3(1.9f), new Color(255, 214, 150), 2);
        }

        (Vector3 Place, Color Color) GetSkin(int ring, int side)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * side / sides);
            var (middle, right, up, size) = rings[ring];
            var normal = (right * cos) + (up * sin);
            return (middle + (normal * size), Color.Lerp(dark, light, Noise.Smooth((normal.Y * 0.5f) + 0.45f)));
        }

        float GetFin(int ring)
        {
            var along = ring / (float)count;
            return 5.5f * MathF.Sin(MathF.Min(1, along * 1.15f) * MathHelper.Pi) * (0.75f + (0.25f * MathF.Sin(ring * 1.6f)));
        }

        void Wing((Vector3 Middle, Vector3 Side, Vector3 Up, float Size) ring, float side, float length)
        {
            var back = Vector3.Cross(ring.Up, ring.Side) * length;
            var beat = MathF.Sin((_time * 1.6f) + (length * 0.4f)) * 0.35f;
            var tip = ring.Middle + (ring.Side * side * length) + (ring.Up * beat * length);
            var root = ring.Middle + (ring.Side * side * ring.Size * 0.8f);
            Shapes.Triangle(root, tip - (back * 0.5f), root - (back * 0.5f), light, edge, dark);
            Shapes.Triangle(root, tip + (back * 0.1f), tip - (back * 0.5f), light, edge, edge);
        }
    }

    /// <summary>
    /// Draws a few flocks far away, which make the sky alive. They need no rules, because nothing touches them.
    /// </summary>
    private void DrawBirds(Matrix view, Matrix projection)
    {
        if (Stage.IsShadow || _voyage.Region.Kind is RegionKind.Night or RegionKind.Ember or RegionKind.Clouds)
        {
            return;
        }

        Shapes.Begin(view, projection, _look.Sky.Low, _look.FogStart, _look.FogEnd);
        var color = Color.Lerp(new Color(44, 44, 58), _look.Sky.Low, 0.15f);
        for (var flock = 0; flock < 5; flock++)
        {
            var angle = (_time * 0.045f) + (flock * 1.7f);
            var middle = new Vector2(MathF.Cos(flock * 2.4f), MathF.Sin(flock * 2.4f)) * 760;
            for (var bird = 0; bird < 9; bird++)
            {
                // flies in the shape of an arrow
                var row = (bird + 1) / 2 * (bird % 2 == 0 ? 1 : -1);
                var turn = angle - (Math.Abs(row) * 0.028f);
                var radius = 330 + (row * 9);
                var place = new Vector3(middle.X + (MathF.Cos(turn) * radius), 175 + (flock * 24) + (4 * MathF.Sin((_time * 0.8f) + bird)), middle.Y + (MathF.Sin(turn) * radius));
                var way = new Vector3(-MathF.Sin(turn), 0, MathF.Cos(turn));
                var side = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn));
                var lift = new Vector3(0, 1.5f * MathF.Sin((_time * 5) + (bird * 1.3f) + flock), 0);
                Shapes.Triangle(place + (way * 1.5f), place - (way * 1.1f), place + (side * 4.2f) + lift, color);
                Shapes.Triangle(place + (way * 1.5f), place - (way * 1.1f), place - (side * 4.2f) + lift, color);
            }
        }

        Shapes.End();
    }

    private void DrawLights(Matrix view, Matrix projection)
    {
        var camera = Matrix.Invert(view);
        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var lantern in _voyage.Lanterns)
        {
            DrawLantern(lantern);
        }

        foreach (var mote in _voyage.Motes.Where(mote => Vector3.Distance(mote, _eye) < 1500))
        {
            var lift = new Vector3(0, MathF.Sin((_time * 1.3f) + mote.X) * 1.2f, 0);
            Light(mote + lift, 5.5f, new Color(120, 86, 40));
            Light(mote + lift, 1.5f, new Color(255, 226, 170));
        }

        foreach (var shot in _voyage.Shots)
        {
            Streak(shot, 14, 0.2f, new Color(255, 206, 130));
        }

        foreach (var shot in _voyage.FoeShots)
        {
            Light(shot.Position, 7, new Color(92, 44, 140));
            Light(shot.Position, 2.6f, new Color(226, 170, 255));
        }

        foreach (var foe in _voyage.Foes)
        {
            if (foe.Kind == FoeKind.Thief)
            {
                // carries its flame behind it, as a mark for the chase
                var tail = foe.Position - (GetWay(foe.Velocity) * 5);
                Light(tail, 3.4f, s_flame);
                Light(tail, 17, new Color(110, 70, 30));
                Streak(new Shot(tail, foe.Velocity, 1), 34, 1.3f, new Color(196, 128, 62));
                continue;
            }

            Light(foe.Position, 12 * foe.Size, new Color(26, 13, 44));
            Light(foe.Position - (GetWay(foe.Velocity) * 3.4f * foe.Size), 1.8f * foe.Size, new Color(110, 66, 160));
        }

        foreach (var knot in _voyage.Boss?.Knots ?? [])
        {
            // breathes slowly, which shows where the great one can be broken
            var breath = 0.75f + (0.25f * MathF.Sin((_time * 1.8f) + knot.Index));
            Light(knot.Position, knot.Reach * 2.6f, new Color(58, 28, 92) * breath);
            if (_voyage.Boss!.Kind != BossKind.Nest)
            {
                Light(knot.Position, knot.Reach * 0.75f, Color.Lerp(new Color(176, 110, 240), new Color(255, 214, 160), knot.Mark) * breath);
            }
        }

        foreach (var (place, _, life, size, color) in _sparks)
        {
            Light(place, size * (2 - life), color * (life * life * 0.8f));
        }

        ErrandPainter.DrawLights(Shapes, _voyage, _eye, _time, Light);
        DrawRibbon();
        if (_voyage.Dark < 0.98f)
        {
            DrawEngines();
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;

        void Light(Vector3 place, float size, Color color)
        {
            Shapes.Disc(place, camera.Right * size, camera.Up * size, color, Color.Transparent);
        }

        void Streak(Shot shot, float length, float width, Color color)
        {
            var way = Vector3.Normalize(shot.Velocity);
            var side = Vector3.Normalize(Vector3.Cross(way, shot.Position - _eye)) * width;
            var end = shot.Position - (way * length);
            var head = shot.Position + (way * length * 0.25f);
            Shapes.Triangle(shot.Position - side, shot.Position + side, end, color, color, Color.Transparent);
            Shapes.Triangle(shot.Position - side, shot.Position + side, head, color, color, Color.Transparent);
            Light(shot.Position, width * 7, color * 0.35f);
        }

        void DrawLantern(Lantern lantern)
        {
            if (lantern.Warmth <= 0)
            {
                // shows where the light has to go, by a calm and weak ember
                Light(lantern.Flame, 7, new Color(60, 44, 90) * (0.6f + (0.2f * MathF.Sin(_time * 1.2f))));
                return;
            }

            var warmth = Noise.Smooth(lantern.Warmth);
            Light(lantern.Flame, 5.4f, s_flame * warmth);
            Light(lantern.Flame, 34 * warmth, new Color(120, 78, 36) * warmth);
            Light(lantern.Flame, 120 * warmth, new Color(46, 30, 15) * warmth);
            // stands as a soft column that is seen from the whole region
            var side = Vector3.Normalize(Vector3.Cross(Vector3.Up, lantern.Flame - _eye)) * 9;
            var (bottom, top) = (lantern.Flame + new Vector3(0, 8, 0), lantern.Flame + new Vector3(0, 720 * warmth, 0));
            var glow = new Color(74, 52, 27) * warmth;
            Shapes.Triangle(bottom, top, bottom + (side * 0.8f), glow, Color.Transparent, Color.Transparent);
            Shapes.Triangle(bottom, top, bottom - (side * 0.8f), glow, Color.Transparent, Color.Transparent);
        }

        void DrawRibbon()
        {
            for (var i = 1; i < _ribbon.Count; i++)
            {
                var (from, to) = (_ribbon[i - 1], _ribbon[i]);
                Band(from.Left, to.Left, from.Age, to.Age);
                Band(from.Right, to.Right, from.Age, to.Age);
            }
        }

        void Band(Vector3 from, Vector3 to, float fromAge, float toAge)
        {
            var side = Vector3.Cross(to - from, from - _eye);
            if (side.LengthSquared() < 0.0001f)
            {
                return;
            }

            side = Vector3.Normalize(side) * 0.08f;
            var strength = 0.5f + (_voyage.Flight.IsBoosting ? 0.5f : 0);
            var color = new Color(118, 128, 146) * strength;
            var (old, young) = (color * Fall(fromAge), color * Fall(toAge));
            Shapes.Triangle(from - side, to - side, to + side, old, young, young);
            Shapes.Triangle(from - side, to + side, from + side, old, young, old);
        }

        float Fall(float age)
        {
            var part = MathHelper.Clamp(1 - (age / RibbonTime), 0, 1);
            // starts softly behind the wing
            return part * part * MathF.Min(1, age * 9);
        }

        void DrawEngines()
        {
            var flight = _voyage.Flight;
            var strength = 0.35f + (0.65f * MathHelper.Clamp((flight.Speed - Flight.Slow) / (Flight.Fast - Flight.Slow), 0, 1));
            foreach (var side in (ReadOnlySpan<float>)[-0.42f, 0.42f])
            {
                // makes a flame of soft lights that get smaller, because a flat shape shows its borders
                for (var i = 0; i < 9; i++)
                {
                    var place = Vector3.Transform(new Vector3(side, 0.3f, 2 + (i * 0.75f * strength)), flight.World);
                    var part = 1 - (i / 9f);
                    Light(place, (0.35f + (0.55f * part)) * (0.6f + (strength * 0.4f)), new Color(150, 92, 46) * (part * strength));
                }

                Light(Vector3.Transform(new Vector3(side, 0.3f, 2), flight.World), 3.2f * strength, new Color(70, 42, 20) * strength);
            }

            if (_voyage.ShieldLight > 0 && _voyage.Shield < Voyage.MaxShield)
            {
                Light(flight.Position, 8, new Color(60, 90, 140) * _voyage.ShieldLight);
            }
        }
    }

    private void DrawFlightHud()
    {
        var lit = _voyage.Lanterns.Count(lantern => lantern.IsLit);
        Hud.Rectangle(10, 10, MathF.Max(150, Hud.Measure(_voyage.Region.Name, 3) + 22), 96, s_panel);
        Hud.Rectangle(10, ScreenHeight - 84, 276, 72, s_panel);
        Hud.Text(_voyage.Region.Name, 20, 16, Color.White, 3);
        Hud.Text($"Lanterns {lit}/{_voyage.Lanterns.Count}", 20, 52, s_gold);
        Hud.Text($"Motes {_voyage.MotesFound}/{_voyage.MoteCount}", 20, 78, s_pale);
        Hud.Text("Shield", 20, ScreenHeight - 72, s_pale);
        Hud.Bar(100, ScreenHeight - 68, 170, 12, _voyage.Shield / (float)Voyage.MaxShield, new Color(110, 170, 210));
        Hud.Text("Boost", 20, ScreenHeight - 44, s_pale);
        Hud.Bar(100, ScreenHeight - 40, 170, 12, _voyage.Flight.Boost, new Color(226, 160, 90));
        DrawTarget();
        DrawSight();
        DrawBossBar();
        DrawErrandBar();
        DrawTitleCard();
        DrawMarker();
        var goal = GetGoal();
        WriteNote(goal, 14);
        if (GetHint() is { } hint)
        {
            WriteNote(hint, ScreenHeight - 48);
        }

        if (_lineTime > 0)
        {
            var width = Hud.Measure(_line, 3) + 48;
            Hud.Rectangle((ScreenWidth - width) / 2f, ScreenHeight - 136, width, 56, s_panel);
            Hud.CenteredText(_line, ScreenWidth / 2f, ScreenHeight - 122, s_pale, 3);
        }
    }

    /// <summary>
    /// Writes a line on a plain ground, because the snow and the clouds are as bright as the letters.
    /// </summary>
    private void WriteNote(string text, float y)
    {
        var width = Hud.Measure(text, 2) + 28;
        Hud.Rectangle((ScreenWidth - width) / 2f, y, width, 32, s_panel);
        WriteKeys(text, (ScreenWidth - width) / 2f + 14, y + 7);
    }

    /// <summary>
    /// Writes a line with the names between brackets in another color, so that a key is not read as a word.
    /// </summary>
    private void WriteKeys(string text, float x, float y)
    {
        var start = 0;
        while (start < text.Length)
        {
            var isKey = text[start] == '(';
            var end = isKey ? text.IndexOf(')', start) + 1 : text.IndexOf('(', start);
            end = end <= 0 ? text.Length : end;
            // measures all that comes before, because a space at the end of a part would be lost
            Hud.Text(text[start..end], x + Hud.Measure(text[..start], 2), y, isKey ? s_gold : Color.White);
            start = end;
        }
    }

    private void WriteCenteredKeys(string text, float y)
    {
        WriteKeys(text, MathF.Round((ScreenWidth - Hud.Measure(text, 2)) / 2f), y);
    }

    /// <summary>
    /// Tells what comes next, in one line.
    /// </summary>
    private string GetGoal()
    {
        if (_voyage.Next is not { } next)
        {
            var name = HasPad ? "Start" : "Enter";
            return _chosenRegion == Region.All.Count - 1 ? $"Every lantern burns. See the end of the tale ({name})" : $"All lanterns burn. Fly on to {GetNameInLine(Region.All[_chosenRegion + 1])} ({name})";
        }

        var guards = _voyage.CountGuards(next);
        var isNear = Vector3.Distance(next.Flame, _voyage.Flight.Position) < 800;
        if (_voyage.Errand is { IsSeen: true } errand && (guards == 0 || errand.IsRunning))
        {
            return GetErrandGoal(errand);
        }

        if (guards == 0 && isNear)
        {
            return "Fly close to the top of the lantern to light it";
        }

        return !isNear ? "Follow the motes to the next lantern"
            : _voyage.Boss is { } boss && boss.Lantern == _voyage.Lanterns.ToList().IndexOf(next) ? $"{GetBossAdvice(boss.Kind)}: {guards} left"
            : GetThief() is not null ? $"Chase the thief with the flame! Foes left: {guards}" : $"Chase the dark copies away: {guards} left";
    }

    private string GetErrandGoal(Errand errand)
    {
        return errand.Kind switch
        {
            ErrandKind.Race when _lostTime > 0 => "The next ring faded. Start again at the first one",
            ErrandKind.Race => errand.Count == 0 ? "Fly through the first ring, then follow the others" : $"Fly through the next ring before it fades: {errand.Count}/{errand.Total}",
            ErrandKind.Carry when _lostTime > 0 => "The rain put the flame out. Fetch another one at the fire",
            ErrandKind.Carry => errand.IsCarrying ? "Bring the flame to the lantern before the rain puts it out" : "Fly close to the old fire to take a flame",
            ErrandKind.Gather => $"Gather the small lights that drift in the valley: {errand.Count}/{errand.Total}",
            ErrandKind.Escort => errand.Count == 0 ? "Fly to the bird of light"
                : Vector3.Distance(errand.Guide, _voyage.Flight.Position) > 230 ? "The bird waits. Come closer to it" : "Stay close to the bird, it knows the way",
            ErrandKind.Wake => $"Fire at the lamp buds to wake them: {errand.Count}/{errand.Total}",
            _ => Vector3.Distance(_voyage.Lanterns[errand.Lantern].Flame, _voyage.Flight.Position) < Errand.HoldRange
                ? "Stay near the lantern until it is warm" : "The lantern gets cold. Come closer to it"
        };
    }

    private static string GetNameInLine(Region region)
    {
        return region.Name.StartsWith("The ", StringComparison.Ordinal) ? $"the {region.Name[4..]}" : region.Name;
    }

    private static string GetBossAdvice(BossKind kind)
    {
        return kind switch
        {
            BossKind.Nest => "Break the knots of the nest",
            BossKind.Serpent => "Follow the serpent, and hit its bright hearts",
            _ => "Hit the wings and the head of the great copy"
        };
    }

    /// <summary>
    /// Finds the thief of the next lantern once it flees.
    /// </summary>
    private Foe? GetThief()
    {
        var index = _voyage.Next is { } next ? _voyage.Lanterns.ToList().IndexOf(next) : -1;
        return _voyage.Foes.Where(foe => foe.Kind == FoeKind.Thief && foe.IsAwake && foe.Lantern == index).MinBy(foe => Vector3.Distance(foe.Position, _voyage.Flight.Position));
    }

    private string? GetHint()
    {
        if (_voyage.FoeShots.Count > 0 && _rolled < 3 && !_isAutomatic)
        {
            return HasPad ? "Roll through the dark shots (B)" : "Roll through the dark shots (E or right button)";
        }

        if (_progress.HasFreeAim && _aimed < 2 && _voyage.Target is not null && !_isAutomatic)
        {
            return HasPad ? "Aim with the right stick (hold LT)" : "Aim with the mouse (hold Ctrl)";
        }

        if (GetThief() is not null && _voyage.Flight.Boost > 0.3f && !_voyage.Flight.IsBoosting && !_isAutomatic)
        {
            return HasPad ? "Fly fast to catch the thief (hold A)" : "Fly fast to catch the thief (hold Shift)";
        }

        if (_isAutomatic)
        {
            return HasPad ? "The ship flies by itself. Steer to take it back (left stick)" : "The ship flies by itself. Steer to take it back";
        }

        if (_chosenRegion > 0 || _flown > 40)
        {
            return _voyage.Next is { } next && _fired < 0.5f && _voyage.CountGuards(next) > 0 && Vector3.Distance(next.Flame, _voyage.Flight.Position) < 600
                ? HasPad ? "Fire (hold RT)" : "Fire (hold Space or left button)" : null;
        }

        var steer = HasPad ? "Steer (left stick)" : $"Steer ({KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D)}, arrows or mouse)";
        return _flown < 14 ? steer : _flown < 24 ? (HasPad ? "Fly fast (hold A)   Fly slowly (hold LT)" : "Fly fast (hold Shift)   Fly slowly (hold Ctrl)")
            : _flown < 32 ? (HasPad ? "Let the ship fly by itself (Y)" : "Let the ship fly by itself (Tab)") : HasPad ? "Menu and settings (Start)" : "Menu and settings (Escape)   Full screen (F11)";
    }

    private Vector2? Project(Vector3 place)
    {
        var spot = Vector4.Transform(new Vector4(place, 1), Matrix.CreateLookAt(_eye, _aim, Vector3.Up) * CreateProjection(_lens, 1, 9500));
        return spot.W < 1 ? null : new Vector2((spot.X / spot.W) + 1, 1 - (spot.Y / spot.W)) * new Vector2(ScreenWidth, ScreenHeight) / 2;
    }

    /// <summary>
    /// Shows what the next shot flies to, by four small corners.
    /// </summary>
    private void DrawTarget()
    {
        if (_voyage.Target is not { } target || Project(target) is not { } place)
        {
            return;
        }

        var size = MathHelper.Clamp(9000 / Vector3.Distance(target, _eye), 20, 64);
        foreach (var (x, y) in ((float, float)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
        {
            var (left, top) = (place.X + (x * size), place.Y + (y * size));
            Hud.Rectangle(x < 0 ? left : left - 10, top - 1, 10, 2, s_mark);
            Hud.Rectangle(left - 1, y < 0 ? top : top - 10, 2, 10, s_mark);
        }
    }

    /// <summary>
    /// Shows where the light goes while the pilot aims. The middle stays free, so that a small foe is seen in it.
    /// </summary>
    private void DrawSight()
    {
        if (_sight is not { } sight)
        {
            return;
        }

        var (x, y) = (MathF.Round((sight.X + 1) * ScreenWidth / 2f), MathF.Round((1 - sight.Y) * ScreenHeight / 2f));
        // has a dark border, because the snow and the clouds are bright
        foreach (var (border, color) in ((int, Color)[])[(1, s_panel), (0, s_gold)])
        {
            Hud.Rectangle(x - 20 - border, y - 1 - border, 12 + (border * 2), 2 + (border * 2), color);
            Hud.Rectangle(x + 8 - border, y - 1 - border, 12 + (border * 2), 2 + (border * 2), color);
            Hud.Rectangle(x - 1 - border, y - 20 - border, 2 + (border * 2), 12 + (border * 2), color);
            Hud.Rectangle(x - 1 - border, y + 8 - border, 2 + (border * 2), 12 + (border * 2), color);
            Hud.Rectangle(x - 1 - border, y - 1 - border, 2 + (border * 2), 2 + (border * 2), color);
        }
    }

    private void DrawBossBar()
    {
        if (_voyage.Boss is not { } boss || !_voyage.IsBossNear)
        {
            return;
        }

        const float width = 460;
        var left = (ScreenWidth - width) / 2;
        Hud.Rectangle(left - 14, 54, width + 28, 52, s_panel);
        Hud.CenteredText(boss.Name, ScreenWidth / 2f, 60, s_pale);
        Hud.Bar(left, 86, width, 10, boss.GetHealth(), new Color(156, 110, 210));
    }

    /// <summary>
    /// Shows what is left of the time or of the flame, or how warm the lantern is.
    /// </summary>
    private void DrawErrandBar()
    {
        if (_voyage.Errand is not { IsSeen: true } errand || !(errand.Kind == ErrandKind.Hold || (errand.IsRunning && errand.Kind != ErrandKind.Escort)))
        {
            return;
        }

        const float width = 300;
        var left = (ScreenWidth - width) / 2;
        Hud.Rectangle(left - 14, 52, width + 28, 26, s_panel);
        Hud.Bar(left, 60, width, 10, errand.Share, new Color(226, 160, 90));
    }

    /// <summary>
    /// Shows the name of a region for a moment, after the way to it.
    /// </summary>
    private void DrawTitleCard()
    {
        var strength = MathHelper.Clamp(MathF.Min(_flown * 0.8f, (4.6f - _flown) * 0.8f), 0, 1);
        if (strength > 0)
        {
            Hud.CenteredText(_voyage.Region.Name, ScreenWidth / 2f, ScreenHeight * 0.24f, Color.White * strength, 7);
        }
    }

    /// <summary>
    /// Shows where the next lantern is, at the edge of the screen when it is not in sight.
    /// </summary>
    private void DrawMarker()
    {
        if (_voyage.Next is not { } next)
        {
            return;
        }

        // points at a thief that flees, because the flame of the lantern is there
        // or at what the lantern needs
        var goal = GetThief()?.Position ?? (_voyage.Errand is { } errand && (_voyage.CountGuards(next) == 0 || errand.IsRunning) ? errand.GetGoal(_voyage.Flight.Position) : next.Flame);
        var spot = Vector4.Transform(new Vector4(goal, 1), Matrix.CreateLookAt(_eye, _aim, Vector3.Up) * CreateProjection(_lens, 1, 9500));
        var place = new Vector2(spot.X, -spot.Y) / MathF.Max(MathF.Abs(spot.W), 0.01f);
        // brings what is behind to the lower edge, on its own side
        place = spot.W < 0 ? new Vector2(spot.X > 0 ? 1 : -1, 0.3f) : place;
        var (x, y) = ((MathHelper.Clamp(place.X, -0.94f, 0.94f) + 1) * ScreenWidth / 2f, (MathHelper.Clamp(place.Y, -0.8f, 0.6f) + 1) * ScreenHeight / 2f);
        for (var i = -5; i <= 5; i++)
        {
            var width = 11 - (2 * Math.Abs(i));
            Hud.Rectangle(x - (width / 2f), y + i - 26, width, 1, s_gold);
        }

        Hud.CenteredText($"{Vector3.Distance(goal, _voyage.Flight.Position):0}", x, y - 58, s_gold);
    }

    private void DrawTitle()
    {
        Hud.CenteredText("LANTERN SKY", ScreenWidth / 2f, 84, Color.White, 8);
        Hud.CenteredText("One old ship carries the light back", ScreenWidth / 2f, 176, s_pale, 3);
        // leaves the ship free, which flies on the left
        DrawMenu(string.Empty, GetTitleRows(), 330, ScreenWidth * 0.74f);
        var motes = _progress.Motes[_chosenRegion];
        var name = HasPad ? "A" : "Enter";
        var regions = _progress.Open > 0 ? "Another region (left, right)   " : string.Empty;
        // needs a plain ground, because the water behind has the color of the keys
        WriteNote($"{regions}Choose ({name})   Most motes here: {motes}", ScreenHeight - 48);
    }

    private void DrawMenu(string title, IReadOnlyList<string> rows, float top, float center)
    {
        const float width = 460;
        var left = center - (width / 2);
        var head = title.Length > 0 ? 58 : 12;
        Hud.Rectangle(left, top, width, head + (rows.Count * 38) + 12, s_panel);
        Hud.CenteredText(title, center, top + 16, s_gold, 4);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = top + head + (i * 38);
            if (i == _row)
            {
                Hud.Rectangle(left + 12, y, width - 24, 36, s_chosen);
            }

            Hud.CenteredText(rows[i], center, y + 9, i == _row ? Color.White : s_pale);
        }
    }

    private void DrawSettings()
    {
        DrawMenu("Settings", GetSettingsRows(), 250, ScreenWidth / 2f);
        var note = _row switch
        {
            0 => $"Stick, mouse and keys: up {(_progress.IsInverted ? "dives, as in a plane" : "climbs")}",
            1 => HasPad ? "In flight, slow down and aim with the right stick (hold LT)" : "In flight, slow down and aim with the mouse (hold Ctrl)",
            2 => HasPad ? "Hides everything but the sky" : "Hides everything but the sky (H)",
            3 => HasPad ? "Fills the whole screen" : "Fills the whole screen (F11)",
            4 => "How fine the picture is, for a small or a strong computer",
            _ => HasPad ? "Go back (B)" : "Go back (Escape)"
        };
        WriteNote(note, 564);
    }

    private void DrawHelp()
    {
        (string Name, string Keys)[] rows =
        [
            ("Steer", $"{KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D)}, arrows, mouse or left stick"),
            ("Fast flight, which uses the boost", "Shift or A"),
            ("Slow flight, and free aim if it is on", "Hold Ctrl or LT"),
            ("Fire light, which finds what is ahead", "Hold Space, left button or RT"),
            ("Roll through the dark shots", "E, right button, B or RB"),
            ("Let the ship fly by itself", "Tab or Y"),
            ("Other colors", "C or X"),
            ("Hide the texts", "H, or the settings"),
            ("Video settings, full screen", "F10, F11, or the settings"),
            ("Menu and settings", "Escape, Enter or Start")
        ];
        const float width = 800;
        var (left, top) = ((ScreenWidth - width) / 2, 90f);
        Hud.Rectangle(left, top, width, 562, s_panel);
        Hud.Text("How to fly", left + 32, top + 24, s_gold, 4);
        for (var i = 0; i < rows.Length; i++)
        {
            Hud.Text(rows[i].Name, left + 32, top + 88 + (i * 32), s_pale);
            Hud.Text(rows[i].Keys, left + 430, top + 88 + (i * 32), Color.White);
        }

        Hud.Text("Motes fill the boost and show the way to a lantern. A shot that a roll throws aside fills it too.", left + 32, top + 432, s_pale);
        Hud.Text("The shield comes back in a calm moment. A lantern that burns stays lit.", left + 32, top + 460, s_pale);
        WriteKeys(HasPad ? "Go back (A)" : "Go back (Enter)", left + 32, top + 512);
    }

    private void DrawEnd()
    {
        string[] lines =
        [
            "The great lantern burned above the clouds, and one by one the others answered.",
            "In the harbours, in the canyons and in the snow, doors opened again.",
            "Nobody saw who had carried the light. Some spoke of a small blue ship.",
            "It still flies there, on clear evenings."
        ];
        const float width = 1000;
        var (left, top) = ((ScreenWidth - width) / 2, 170f);
        Hud.Rectangle(left, top, width, 350, s_panel);
        Hud.CenteredText("The sky has its lanterns back", ScreenWidth / 2f, top + 30, s_gold, 5);
        for (var i = 0; i < lines.Length; i++)
        {
            Hud.CenteredText(lines[i], ScreenWidth / 2f, top + 112 + (i * 34), s_pale, 2);
        }

        WriteCenteredKeys($"Motes {_progress.Motes.Sum()}   Back to the title ({(HasPad ? "A" : "Enter")})", top + 290);
    }
}
