using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Reads the keys, runs the race, the lap or the free drive, and connects the rest.
/// </summary>
public sealed partial class WindyCityGame : SampleGame
{
    // starts a little before the line, so that the first lap begins at speed
    private const int StartPlace = -22;
    private const int MapWidth = 232;
    private const int MapHeight = 190;
    private const int MenuLine = 32;

    // is the distance from a start at which the free drive offers its race, in meters
    private const float StartReach = 40;

    // is the width of a pixel of the map of the city, in meters
    private const float CityScale = 14;

    private static readonly Color s_calm = new(86, 158, 214);
    private static readonly Color s_hot = new(236, 150, 90);
    private static readonly Color s_back = new(22, 26, 34);

    private static readonly (string Name, Vector3 Color)[] s_paints =
    [
        ("Red", new(0.42f, 0.008f, 0.01f)), ("Blue", new(0.012f, 0.06f, 0.24f)), ("Black", new(0.012f, 0.012f, 0.014f)), ("White", new(0.5f, 0.5f, 0.49f)),
        ("Orange", new(0.52f, 0.13f, 0.01f)), ("Green", new(0.01f, 0.1f, 0.045f)), ("Yellow", new(0.52f, 0.32f, 0.015f))
    ];

    private static readonly string[] s_rivals = ["Ada", "Milo", "June"];
    private static readonly (string Name, float Pace)[] s_levels = [("Easy", 0.84f), ("Normal", 0.92f), ("Hard", 0.98f)];
    private static readonly string[] s_places = ["1st", "2nd", "3rd", "4th"];

    private readonly bool _isScripted;
    private readonly float[] _lengths = [.. Track.All.Select(track => Circuit.FindCenter(track.Bends).Length * Circuit.Spacing)];
    private Circuit[] _circuits;
    private readonly Menu _mainMenu;
    private readonly Menu _pauseMenu;
    private readonly Menu _endMenu;
    private Circuit _circuit;
    private Car _car;
    private LapClock _clock;
    private Race? _race;
    private readonly TourFile? _tourFile;
    private Tour _tour = new(Tour.Chicago);
    private Obstacles _obstacles = null!;
    private Pavement _pavement = null!;
    private StreetFinder _streets = null!;
    private CityRenderer _city = null!;
    private CityLife? _life;
    private LifeView _lifeView = null!;
    private int _amount;
    private CarView[] _carViews = null!;
    private CarSounds _sounds = null!;
    private CitySounds _citySounds = null!;
    private MapPicture[] _trackPictures = null!;
    private MapPicture _cityPicture = null!;
    private CityMap _map = null!;

    // are the track of the menu, and the one for which the city stands
    private int _track = Track.All.Count - 1;
    private int _built;
    private Task<(Circuit[] Circuits, CityBuilder City)>? _building;
    private float _progress;
    private float _time;
    private float _cameraYaw;
    private float _cameraSpeed;
    private float _message;
    private string _street = "";
    private Sight? _sight;
    private Vector2 _look;
    private float _reach = 1;
    private float _wrongWay;
    private int _view;
    private Mode _mode;
    private bool _isDriving;
    private bool _isPaused;
    private bool _isOver;
    private readonly CarPose[] _poses = [new(), new(), new(), new()];
    private bool _isReading;
    private bool _isStickHeld;
    private int _model;
    private int _paint;
    private int _level = 1;
    private int _laps = 2;
    private bool _hasLine = true;
    private Handling _handling = Handling.Sport;
    private bool _hasVibration = true;
    private readonly Rumble _rumble = new();
    private float _rise;
    private Vector2 _sway;
    private readonly TyreTraces _traces = new();
    private readonly Precipitation _fall = new(700, new Random(3));
    private Weather _weather = new(Sky.Sun, false);

    public WindyCityGame(SampleOptions options)
        : base("Windy City", options)
    {
        _isScripted = options.IsScripted;
        // starts an empty visit for a picture, or two runs would differ
        _tourFile = _isScripted ? null : TourFile.CreateDefault();
        _tour = new Tour(Tour.Chicago, _tourFile?.Load() ?? []);
        _built = _track;
        _circuits = CreateCircuits(_track);
        _circuit = _circuits[0];
        _car = new Car(CarSpec.All[0], Vector2.Zero, 0) { Handling = _handling };
        var driving = new MenuItem("Driving", GetValue: () => $"{_handling}", Change: ChangeHandling);
        var weather = new MenuItem("Weather", GetValue: () => $"{_weather.Sky}", Change: ChangeSky);
        var time = new MenuItem("Time", GetValue: () => _weather.IsNight ? "Night" : "Day", Change: _ => SetWeather(_weather with { IsNight = !_weather.IsNight }));
        _mainMenu = new Menu(
            "Windy City",
            new MenuItem("Race", () => Start(Mode.Race)),
            new MenuItem("Time trial", () => Start(Mode.TimeTrial)),
            new MenuItem("Free drive", () => Start(Mode.Free)),
            new MenuItem("Circuit", GetValue: () => Track.All[_track].Name, Change: step => _track = (_track + step + Track.All.Count) % Track.All.Count),
            new MenuItem("Car", GetValue: () => _car.Setup.Name, Change: ChangeCar),
            new MenuItem("Paint", GetValue: () => _car.Setup.HasPaint ? s_paints[_paint].Name : "Its own", Change: step => _paint = (_paint + step + s_paints.Length) % s_paints.Length),
            weather,
            time,
            new MenuItem("City", GetValue: () => CityLife.GetAmountName(_amount), Change: ChangeAmount),
            driving,
            new MenuItem("Rivals", GetValue: () => s_levels[_level].Name, Change: step => _level = (_level + step + s_levels.Length) % s_levels.Length),
            new MenuItem("Laps", GetValue: () => $"{_laps}", Change: step => _laps = ((_laps - 1 + step + 5) % 5) + 1),
            new MenuItem("Vibration", GetValue: () => _hasVibration ? "On" : "Off", Change: ChangeVibration),
            new MenuItem("Controls", () => _isReading = true),
            new MenuItem("Quit", Exit));
        _pauseMenu = new Menu(
            "Paused",
            new MenuItem("Continue", () => _isPaused = false),
            driving,
            weather,
            time,
            new MenuItem("Start again", () => Start(_mode)),
            new MenuItem("Main menu", OpenMainMenu));
        _endMenu = new Menu("", new MenuItem("Race again", () => Start(Mode.Race)), new MenuItem("Next circuit", StartNext), new MenuItem("Main menu", OpenMainMenu));
        _clock = new LapClock(_circuit.Count, StartPlace);
        // stops the lap first, so that one key never loses it
        LeavesOnEscape = false;
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.B, Keys.Back);
        Input.Map(Buttons.Y, Keys.R);
        Input.Map(Buttons.X, Keys.L);
        Input.Map(Buttons.RightShoulder, Keys.C);
        Input.Map(Buttons.Start, Keys.Enter);
        Input.Map(Buttons.Back, Keys.M);
        Input.Map(Buttons.RightStick, Keys.F11);
        Restart();
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        _map = CityMap.Load(Path.Combine(assets, "City/chicago.json"));
        _streets = new StreetFinder(_map.Streets);
        Garage.Prepare(Path.Combine(assets, "Car"));
        Open(CreateCity(_circuit));
        _carViews = [.. CarSpec.All.Select(spec => new CarView(GraphicsDevice, Garage.Load(Path.Combine(assets, "Car"), spec.File)))];
        _lifeView = new LifeView(GraphicsDevice, assets);
        _sounds = new CarSounds(Path.Combine(assets, "Sounds"));
        _citySounds = new CitySounds(Path.Combine(assets, "Sounds"));
        (_trackPictures, _cityPicture) = ([.. Track.All.Select(PaintTrack)], PaintCity());
        PaintMaps();
    }

    protected override void UnloadContent()
    {
        _city.Dispose();
        _lifeView.Dispose();
        foreach (var view in _carViews)
        {
            view.Dispose();
        }

        _sounds.Dispose();
        _citySounds.Dispose();
        _cityPicture.Image.Dispose();
        foreach (var map in _maps)
        {
            map.Image.Dispose();
        }

        foreach (var picture in _trackPictures)
        {
            picture.Image.Dispose();
        }

        Images.Release();
        base.UnloadContent();
    }

    /// <summary>
    /// Finds the fast line once, and the speed of each car on it, so that the menu changes the car at once.
    /// </summary>
    private static Circuit[] CreateCircuits(int track)
    {
        var first = new Circuit(Track.All[track].Bends, CarSpec.All[0]);
        return [first, .. CarSpec.All.Skip(1).Select(spec => new Circuit(first, spec))];
    }

    private CityBuilder CreateCity(Circuit circuit)
    {
        // builds the same city for each game, whatever the seed
        return new CityBuilder(_map, circuit, new Random(7), Path.Combine(AppContext.BaseDirectory, "Assets"));
    }

    private void Open(CityBuilder city)
    {
        (_obstacles, _pavement) = (city.Obstacles, city.Pavement);
        // frees the old city first, because two of them take much memory
        _city?.Dispose();
        _city = new CityRenderer(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets"), city);
        _life = new CityLife(city, new Random(5));
        _guide = new Guide(new RoutePlanner(_map.Streets.Where(street => street.Points.All(IsInside)), place => city.Obstacles.FindWayBack(place, 1.1f) is null));
        StartLife();

        static bool IsInside(Vector2 place)
        {
            var (low, high) = CityBuilder.Border;
            return place.X > low.X && place.X < high.X && place.Y > low.Y && place.Y < high.Y;
        }
    }

    /// <summary>
    /// Waits until the walls, the lamps and the start of another circuit stand, then starts there.
    /// </summary>
    private void FinishBuilding()
    {
        // stops a scripted game here, so that it gives the same pictures on every computer
        if (!_isScripted && !_building!.IsCompleted)
        {
            return;
        }

        (_circuits, var city) = _building!.GetAwaiter().GetResult();
        (_building, _built, _circuit) = (null, _track, _circuits[_model]);
        Open(city);
        Start(_mode);
    }

    protected override void Step(float elapsed)
    {
        if (_building is not null)
        {
            Shake(null, elapsed);
            _sounds.Update(null, 0, elapsed);
            _sounds.UpdateRival(null, Vector2.Zero, elapsed);
            _citySounds.Quiet(elapsed);
            FinishBuilding();
            return;
        }

        if (!_isPaused && !_isMapOpen)
        {
            _time += elapsed;
            _city.MoveTrain(_time);
            _life?.Update(_car, elapsed);
        }

        // reads the map first, because its keys mean something else on the road
        var wasMapOpen = _isMapOpen;
        if (_isMapOpen)
        {
            StepMap(elapsed);
        }
        else if (_isDriving && !_isPaused && !_isOver && Input.IsPressed(Keys.M))
        {
            OpenMap();
        }

        if (wasMapOpen || _isMapOpen || ReadMenu())
        {
            UpdatePoses(0);
            Shake(null, elapsed);
            _sounds.Update(null, 0, elapsed);
            _sounds.UpdateRival(null, Vector2.Zero, elapsed);
            _citySounds.Quiet(elapsed);
            return;
        }

        if (Input.IsPressed(Keys.C))
        {
            _view = (_view + 1) % 3;
        }

        if (Input.IsPressed(Keys.L))
        {
            if (_mode == Mode.Free && FindStart() is { } start)
            {
                _track = start;
                Start(Mode.Race);
                return;
            }

            _hasLine = !_hasLine;
        }

        var pedals = ReadPedals();
        if (Input.IsPressed(Keys.R) && !_isOver)
        {
            PutBack();
        }

        ReadLook(elapsed);
        switch (_mode)
        {
            case Mode.Race:
                StepRace(pedals, elapsed);
                break;
            case Mode.Free:
                StepFree(pedals, elapsed);
                break;
            default:
                Contact.Move(_car, pedals, _circuit, _progress, elapsed);
                _progress = _circuit.FindProgress(_car.Position, _progress);
                _message = _clock.Update(_progress, elapsed) ? 4 : _message;
                break;
        }

        _message -= elapsed;
        if (_mode != Mode.Free)
        {
            _street = _circuit.GetStreet((int)MathF.Round(_progress));
            _wrongWay = Vector2.Dot(_car.Velocity, _circuit.GetForward((int)MathF.Round(_progress))) < -4 ? _wrongWay + elapsed : 0;
        }

        UpdatePoses(elapsed);
        _traces.Update(_car, elapsed);
        Shake(_isOver ? null : _car, elapsed);
        _sounds.Update(_car, _isOver ? 0.4f : pedals.Throttle, elapsed);
        _citySounds.Update(_car, _life!, _weather, _city.Train, elapsed);
        MoveCamera(elapsed);
    }

    /// <summary>
    /// Lets the hands feel the tyres, the brakes, the kerbs and the hits.
    /// </summary>
    private void Shake(Car? car, float elapsed)
    {
        var (heavy, light) = _rumble.Update(car, elapsed);
        Input.Vibrate(_hasVibration ? heavy : 0, _hasVibration ? light : 0);
    }

    private void ChangeVibration(int step)
    {
        _hasVibration = !_hasVibration;
        if (_hasVibration)
        {
            _rumble.Test();
        }
    }

    private void StepRace(Pedals pedals, float elapsed)
    {
        var race = _race!;
        var before = race.Countdown;
        race.Update(pedals, elapsed);
        _progress = race.Player.Progress;
        // counts 3, 2, 1, after a first moment to look around
        if (before > 0 && (race.Countdown == 0 || (race.Countdown < 3 && MathF.Ceiling(before) != MathF.Ceiling(race.Countdown))))
        {
            _sounds.Signal(race.Countdown == 0);
            _message = race.Countdown == 0 ? 1.2f : 0;
        }

        if (!_isOver && race.Player.FinishTime is not null)
        {
            // waits a moment before the menu listens, because the player may still press the drift button
            (_isOver, _message) = (true, 1.5f);
            _endMenu.Reset();
        }

        var rival = race.Racers.Skip(1).MinBy(racer => Vector2.DistanceSquared(racer.Car.Position, _car.Position))!.Car;
        var offset = rival.Position - _car.Position;
        _sounds.UpdateRival(rival, new Vector2(Vector2.Dot(offset, _car.Right), Vector2.Dot(offset, _car.Forward)), elapsed);
    }

    private void StepFree(Pedals pedals, float elapsed)
    {
        Contact.Move(_car, pedals, _obstacles, elapsed, _pavement);
        _street = _streets.FindName(_car.Position) ?? "";
        if (_tour.Visit(_car.Position) is { } sight)
        {
            (_sight, _message) = (sight, 9);
            _tourFile?.Save(_tour.Found);
        }

        StepGuide(elapsed);
    }

    /// <summary>
    /// Turns the head with the right stick or two keys, which shows the towers beside the road.
    /// </summary>
    private void ReadLook(float elapsed)
    {
        var side = Input.RightStick.X + (Input.IsDown(Keys.E) ? 1 : 0) - (Input.IsDown(Keys.Q) ? 1 : 0);
        var up = MathF.Max(0, Input.RightStick.Y) + (Input.IsDown(Keys.T) ? 1 : 0);
        _look = Vector2.Lerp(_look, new Vector2(MathHelper.Clamp(side, -1, 1), MathHelper.Clamp(up, 0, 1)), 1 - MathF.Exp(-5 * elapsed));
    }

    private void UpdatePoses(float elapsed)
    {
        _poses[0].Paint = s_paints[_paint].Color;
        _poses[0].WheelRadius = _carViews[_model].WheelRadius;
        _poses[0].Update(_car, elapsed);
        if (_race is null)
        {
            return;
        }

        for (var i = 1; i < _race.Racers.Count; i++)
        {
            // gives the rivals the paints after the one of the player, so that no two cars look the same
            _poses[i].Paint = s_paints[(_paint + i) % s_paints.Length].Color;
            _poses[i].WheelRadius = _carViews[Array.IndexOf(CarSpec.All, _race.Racers[i].Car.Setup)].WheelRadius;
            _poses[i].Update(_race.Racers[i].Car, elapsed);
        }
    }

    /// <summary>
    /// Reads the menus, and the key that stops the lap.
    /// </summary>
    /// <returns>True while a menu is open.</returns>
    private bool ReadMenu()
    {
        if (_isDriving && !_isPaused)
        {
            if (_isOver)
            {
                // lets the race go on behind the results
                if (_message <= 0)
                {
                    ReadChoice(_endMenu);
                }

                return !_isDriving;
            }

            _isPaused = Input.IsPressed(Keys.Enter, Keys.Escape);
            _pauseMenu.Reset();
            return _isPaused;
        }

        var isBack = Input.IsPressed(Keys.Escape, Keys.Back);
        if (_isReading)
        {
            _isReading = !Input.IsPressed(Keys.Enter, Keys.Space) && !isBack;
            return true;
        }

        if (isBack && _isPaused)
        {
            _isPaused = false;
            return true;
        }

        ReadChoice(_isPaused ? _pauseMenu : _mainMenu);
        // starts the lap one step later, so that the key that chose it does nothing on the road
        return true;
    }

    private void ReadChoice(Menu menu)
    {
        // reads the stick as four keys here only, because it must stay precise on the road
        var stick = MathF.Max(MathF.Abs(Input.Stick.X), MathF.Abs(Input.Stick.Y)) > 0.55f ? Input.Stick : Vector2.Zero;
        var isNew = !_isStickHeld && stick != Vector2.Zero;
        _isStickHeld = stick != Vector2.Zero;
        var isUpright = MathF.Abs(stick.Y) > MathF.Abs(stick.X);
        var down = (Input.IsPressed(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsPressed(Keys.Up, Keys.W) ? 1 : 0) - (isNew && isUpright ? MathF.Sign(stick.Y) : 0);
        var right = (Input.IsPressed(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsPressed(Keys.Left, Keys.A) ? 1 : 0) + (isNew && !isUpright ? MathF.Sign(stick.X) : 0);
        if (Input.IsPressed(Keys.Enter, Keys.Space))
        {
            menu.Choose();
        }
        else if (down != 0)
        {
            menu.Move(down);
        }
        else if (right != 0)
        {
            menu.Change(right);
        }
    }

    private void Start(Mode mode)
    {
        _mode = mode;
        // drives freely in the city that stands, because the other streets are the same there
        if (mode != Mode.Free && _track != _built)
        {
            var track = _track;
            _building = Task.Run(() =>
            {
                var circuits = CreateCircuits(track);
                return (circuits, CreateCity(circuits[0]));
            });
            return;
        }

        (_isDriving, _isPaused, _time) = (true, false, 0);
        Restart();
    }

    private void StartNext()
    {
        _track = (_track + 1) % Track.All.Count;
        Start(Mode.Race);
    }

    /// <summary>
    /// Finds the race whose start is near the car.
    /// </summary>
    private int? FindStart()
    {
        var near = Enumerable.Range(0, Track.All.Count).MinBy(i => Vector2.DistanceSquared(Track.All[i].Start, _car.Position));
        return Vector2.Distance(Track.All[near].Start, _car.Position) < StartReach ? near : null;
    }

    private void OpenMainMenu()
    {
        (_mode, _isDriving, _isPaused) = (Mode.TimeTrial, false, false);
        _mainMenu.Reset();
        Restart();
    }

    private void ChangeHandling(int step)
    {
        var count = Enum.GetValues<Handling>().Length;
        _handling = (Handling)(((int)_handling + step + count) % count);
        _car.Handling = _handling;
    }

    private void ChangeSky(int step)
    {
        var count = Enum.GetValues<Sky>().Length;
        SetWeather(_weather with { Sky = (Sky)(((int)_weather.Sky + step + count) % count) });
    }

    /// <summary>
    /// Changes the picture and the road together. Every car and every driver gets the same grip.
    /// </summary>
    private void SetWeather(Weather weather)
    {
        _weather = weather;
        _car.RoadGrip = weather.Grip;
        foreach (var racer in _race?.Racers ?? [])
        {
            racer.Car.RoadGrip = weather.Grip;
        }

        foreach (var circuit in _circuits)
        {
            circuit.RoadGrip = weather.Grip;
        }

        if (_city is not null)
        {
            _city.Weather = weather;
        }
    }

    private void ChangeAmount(int step)
    {
        _amount = (_amount + step + CityLife.AmountCount) % CityLife.AmountCount;
        StartLife();
    }

    private void StartLife()
    {
        if (_life is not null)
        {
            _life.Amount = _amount;
            _life.Start(_car.Position, _mode != Mode.Free);
        }
    }

    private void ChangeCar(int step)
    {
        _model = (_model + step + CarSpec.All.Length) % CarSpec.All.Length;
        _circuit = _circuits[_model];
        _car = new Car(CarSpec.All[_model], Vector2.Zero, 0) { Handling = _handling };
        Restart();
    }

    private enum Mode
    {
        TimeTrial,
        Race,
        Free
    }

    protected override void DrawWorld()
    {
        var projection = CreateProjection(_isDriving ? 56 + (_cameraSpeed * 0.14f) : 42, 0.25f, 5200);
        var (eye, target) = GetCamera();
        var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
        _city.Draw(view, projection, eye, MeshBuilder.At(_car.Position), Vector3.Normalize((target - eye) * new Vector3(1, 0, 1)), GetCars(), _time, _lifeView, _life);
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        _lifeView.DrawLights(Shapes, _life!, _weather, eye, new BoundingFrustum(view * projection), _time);
        Shapes.End();
        DrawTraces(view, projection, eye);
        if (_isDriving && _hasLine && _mode != Mode.Free && !_isOver)
        {
            Shapes.BlendState = BlendState.AlphaBlend;
            Shapes.Begin(view, projection);
            DrawLine();
            Shapes.End();
        }

        if (_isDriving && _mode == Mode.Free)
        {
            Shapes.BlendState = BlendState.AlphaBlend;
            Shapes.Begin(view, projection);
            DrawWay();
            Shapes.End();
        }

        DrawFall(view, projection, eye);
    }

    private void DrawTraces(Matrix view, Matrix projection, Vector3 eye)
    {
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        foreach (var (from, to, strength, ground) in _traces.Marks)
        {
            var way = Vector2.Normalize(to - from);
            var side = new Vector2(-way.Y, way.X) * 0.11f;
            var height = ground + 0.02f;
            Shapes.Quad(MeshBuilder.At(from - side, height), MeshBuilder.At(from + side, height), MeshBuilder.At(to + side, height), MeshBuilder.At(to - side, height), new Color(16, 16, 17) * (0.5f * strength * (1 - (0.7f * _weather.Wetness))));
        }

        var camera = Matrix.Invert(view);
        var light = 0.25f + (0.75f * _weather.Daylight);
        foreach (var (place, age, strength) in _traces.Smoke.OrderByDescending(cloud => Vector3.DistanceSquared(cloud.Place, eye)))
        {
            // grows and fades slowly, because a thick or bright cloud would tire the eyes
            var size = 0.35f + (1.5f * MathF.Sqrt(age));
            var color = new Color(new Vector3(0.59f, 0.6f, 0.61f) * light) * (0.2f * strength * MathF.Min(1, age * 8) * (1 - age));
            // clears the clouds that reach the camera, which would turn the whole picture white
            color *= MathHelper.Clamp((Vector3.Distance(place, eye) - 2.5f) / 3, 0, 1);
            Shapes.Disc(place + new Vector3(0, size * 0.5f, 0), camera.Right * size, camera.Up * size, color, Color.Transparent);
        }

        Shapes.End();
    }

    private void DrawFall(Matrix view, Matrix projection, Vector3 eye)
    {
        if (_weather.Sky is not (Sky.Rain or Sky.Snow))
        {
            return;
        }

        var isSnow = _weather.Sky == Sky.Snow;
        // keeps the drops faint, because bright lines that move fast tire the eyes
        var color = new Color((isSnow ? new Vector3(0.92f, 0.94f, 0.97f) : new Vector3(0.74f, 0.78f, 0.82f)) * (0.45f + (0.55f * _weather.Daylight))) * (isSnow ? 0.8f : 0.3f);
        var speed = _isDriving && !_isPaused ? MeshBuilder.At(_car.Velocity) : Vector3.Zero;
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        foreach (var (place, streak) in _fall.GetDrops(_weather.Sky, eye, speed, _time))
        {
            var distance = Vector3.Distance(place, eye);
            if (distance < 1.6f)
            {
                continue;
            }

            var side = Vector3.Normalize(Vector3.Cross(streak, place - eye)) * (isSnow ? 0.032f : 0.007f);
            var way = isSnow ? (Vector3.Normalize(streak) * 0.032f) + (streak * 0.5f) : streak * 0.5f;
            var fade = MathHelper.Clamp((12.5f - distance) / 4, 0, 1);
            Shapes.Triangle(place - way, place + side, place + way, color * fade);
            Shapes.Triangle(place - way, place + way, place - side, color * fade);
        }

        Shapes.End();
    }

    protected override void DrawHud()
    {
        var (width, height) = (ScreenWidth, ScreenHeight);
        if (_building is not null)
        {
            DrawNote(width / 2f, (height / 2f) - 30, $"Closing the streets for {Track.All[_track].Name}...", 3);
            return;
        }

        if (!_isDriving)
        {
            Hud.Text("Map: (c) OpenStreetMap contributors", width - 230, height - 18, new Color(210, 214, 220), 1);
            if (_isReading)
            {
                DrawControls(70, 60);
            }
            else
            {
                DrawMenu(_mainMenu, 70, 60, 480);
                Hud.Text(GetHint(), 98, 128, new Color(176, 206, 222), 2);
                DrawTrack(width - MapWidth - 40, 60);
            }

            return;
        }

        if (_isMapOpen)
        {
            DrawLargeMap(width, height);
            return;
        }

        DrawMap(24, height);
        DrawSpeed(width - 210, height - 130);
        if (_street.Length > 0)
        {
            var size = Hud.Measure(_street, 3) + 32;
            // stays on the right of the panel of the sights, because some names are very long
            var middle = MathF.Max(width / 2f, (_mode == Mode.Free ? 366 : 250) + (size / 2f));
            Hud.Rectangle(middle - (size / 2f), 24, size, 38, new Color(28, 74, 56) * 0.92f);
            Hud.CenteredText(_street, middle, 33, Color.White, 3);
        }

        switch (_mode)
        {
            case Mode.Race:
                DrawRace(width, height);
                break;
            case Mode.Free:
                DrawTour(width, height);
                DrawGuide(width);
                break;
            default:
                DrawClock();
                break;
        }

        if (_isPaused)
        {
            DrawMenu(_pauseMenu, (width / 2f) - 200, (height / 2f) - 160, 400);
        }
        else if (_wrongWay > 1.2f && !_isOver)
        {
            DrawNote(width / 2f, 130, "Wrong way: turn around", 3);
        }
        else if (_message > 0 && _mode == Mode.TimeTrial)
        {
            Hud.Banner(LapClock.Format(_clock.Last), _clock.Last <= _clock.Best ? "Best lap" : "Lap done", new Color(236, 200, 120));
        }
        else if ((_time < 14 || MathF.Abs(_car.Speed) < 1) && !_isOver && _message <= 0)
        {
            var view = _mode == Mode.Free ? "look around" : "line";
            DrawNote(
                width / 2f, height - 58,
                Input.Device == InputDevice.GamePad
                    ? $"Triggers: drive and brake   A: hand brake   Y: back on the road   RB: view   Back: map   {(_mode == Mode.Free ? "Right stick" : "X")}: {view}"
                    : $"Arrows: drive   Space: hand brake   R: back on the road   C: view   M: map   {(_mode == Mode.Free ? "Q, E, T" : "L")}: {view}",
                1);
        }
    }

    private void DrawNote(float x, float y, string text, int scale)
    {
        var size = Hud.Measure(text, scale) + 40;
        Hud.Rectangle(x - (size / 2f), y, size, 16 + (scale * 10), s_back * 0.85f);
        Hud.CenteredText(text, x, y + 9, Color.White, scale);
    }

    private string GetHint()
    {
        // says what the chosen line does, for a new player
        return _mainMenu.Items[_mainMenu.Index].Label switch
        {
            "Race" => $"Four cars on {Track.All[_track].Name}",
            "Circuit" => Track.All[_track].Hint,
            "Time trial" => "Alone against the clock",
            "Free drive" => $"Visit the city, find {Tour.Chicago.Length} sights",
            "City" => "How full the streets are",
            "Car" => CarSpec.All[_model].Hint,
            "Weather" => _weather.Sky switch
            {
                Sky.Rain => "Wet road: brake earlier",
                Sky.Snow => "Very slippery: drive softly",
                _ => "Dry road, full grip"
            },
            "Time" => _weather.IsNight ? "Street lamps and headlights" : "Daylight",
            "Driving" => _handling switch
            {
                Handling.Easy => "Stable, drifts by itself",
                Handling.Sport => "Real tyres, with some help",
                _ => "Real tyres, no help at all"
            },
            "Vibration" => _hasVibration ? "The pad shakes when you switch it on" : "The pad stays still",
            "Rivals" => "How fast they drive",
            "Laps" => $"{_lengths[_track] * _laps / 1000:0.0} km in a race",
            _ => "The streets of Chicago"
        };
    }

    private void DrawRace(int width, int height)
    {
        var race = _race!;
        var place = race.GetPlace(race.Player);
        Hud.Rectangle(24, 24, 214, 84, s_back * 0.8f);
        Hud.Text(s_places[place - 1], 38, 36, new Color(236, 200, 120), 5);
        Hud.Text($"of {race.Racers.Count}", 160, 56, new Color(158, 166, 188), 2);
        Hud.Text($"Lap {race.GetLap(race.Player)} of {race.Laps}", 38, 86, Color.White, 2);
        if (race.Countdown > 0)
        {
            var text = race.Countdown > 3 ? "Get ready" : $"{MathF.Ceiling(race.Countdown):0}";
            DrawNote(width / 2f, 170, text, race.Countdown > 3 ? 4 : 8);
        }
        else if (_message > 0 && !_isOver)
        {
            DrawNote(width / 2f, 170, "Go", 8);
        }

        if (!_isOver)
        {
            return;
        }

        var (x, y) = ((width / 2f) - 240, 120f);
        DrawMenu(_endMenu, x, y, 480, place == 1 ? "You win" : $"You are {s_places[place - 1]}", 100 + (race.Racers.Count * 30));
        foreach (var (i, racer) in race.Order.Index())
        {
            var color = racer == race.Player ? new Color(236, 200, 120) : Color.White;
            var line = y + 80 + (i * 30);
            Hud.Text($"{i + 1}", x + 28, line, color, 2);
            Hud.Text(racer.Name, x + 70, line, color, 2);
            Hud.Text(racer.FinishTime is { } time ? LapClock.Format(time) : "on the road", x + 300, line, color, 2);
        }
    }

    private void DrawTour(int width, int height)
    {
        var goal = _tour.FindNext(_car.Position);
        // grows with a long name, such as Marshall Field's Clock
        Hud.Rectangle(24, 24, MathF.Max(330, 28 + Hud.Measure($"Next: {goal?.Name}", 2)), 84, s_back * 0.8f);
        Hud.Text($"Sights: {_tour.Count} of {_tour.Sights.Count}", 38, 36, new Color(236, 200, 120), 2);
        if (goal is { } next)
        {
            var way = next.Place - _car.Position;
            var turn = MathHelper.WrapAngle(_car.Heading - Car.GetHeading(way));
            var side = MathF.Abs(turn) < 0.45f ? "ahead" : MathF.Abs(turn) > 2.5f ? "behind" : turn > 0 ? "on the right" : "on the left";
            Hud.Text($"Next: {next.Name}", 38, 62, Color.White, 2);
            Hud.Text($"{MathF.Round(way.Length() / 10) * 10:0} m, {side}", 38, 84, Color.White, 2);
        }
        else
        {
            Hud.Text("All found. Enjoy the city", 38, 62, Color.White, 2);
        }

        if (FindStart() is { } start)
        {
            DrawNote(width / 2f, 76, $"Start of {Track.All[start].Name}: press {(Input.Device == InputDevice.GamePad ? "X" : "L")} to race", 2);
        }

        if (_message > 0 && _sight is { } sight)
        {
            var lines = Hud.Wrap(sight.Fact, 640, 2);
            Hud.Rectangle((width / 2f) - 350, height - 190, 700, 66 + (lines.Count * 24), s_back * 0.9f);
            Hud.CenteredText(sight.Name, width / 2f, height - 174, new Color(236, 200, 120), 3);
            foreach (var (i, line) in lines.Index())
            {
                Hud.CenteredText(line, width / 2f, height - 136 + (i * 24), Color.White, 2);
            }
        }
    }

    private void DrawClock()
    {
        Hud.Rectangle(24, 24, 214, 84, s_back * 0.8f);
        Hud.Text("Lap", 38, 36, new Color(158, 166, 188), 2);
        Hud.Text(LapClock.Format(_clock.IsRunning ? _clock.Time : null), 100, 34, Color.White, 3);
        Hud.Text("Last", 38, 64, new Color(158, 166, 188), 2);
        Hud.Text(LapClock.Format(_clock.Last), 100, 64, Color.White, 2);
        Hud.Text("Best", 38, 84, new Color(158, 166, 188), 2);
        Hud.Text(LapClock.Format(_clock.Best), 100, 84, new Color(236, 200, 120), 2);
    }

    private List<(CarView View, CarPose Pose)> GetCars()
    {
        return _race is null
            ? [(_carViews[_model], _poses[0])]
            : [.. _race.Racers.Index().Select(racer => (_carViews[Array.IndexOf(CarSpec.All, racer.Item.Car.Setup)], _poses[racer.Index]))];
    }

    /// <param name="first">The height of the first line in the panel, below what else is written there.</param>
    private void DrawMenu(Menu menu, float x, float y, float width, string? title = null, int? first = null)
    {
        first ??= menu == _mainMenu ? 112 : 76;
        var isPad = Input.Device == InputDevice.GamePad;
        Hud.Rectangle(x, y, width, first.Value + (menu.Items.Count * MenuLine) + 44, s_back * 0.9f);
        Hud.Text(title ?? menu.Title, x + 28, y + 22, Color.White, 5);
        for (var i = 0; i < menu.Items.Count; i++)
        {
            var (item, line) = (menu.Items[i], y + first.Value + (i * MenuLine));
            var isHere = i == menu.Index;
            if (isHere)
            {
                Hud.Rectangle(x + 14, line - 9, width - 28, 34, new Color(44, 62, 92));
            }

            var color = isHere ? new Color(236, 200, 120) : Color.White;
            Hud.Text(item.Label, x + 28, line, color, 2);
            if (item.GetValue is { } getValue)
            {
                Hud.Text($"< {getValue()} >", x + 160, line, color, 2);
            }
        }

        var help = isPad ? "Stick: move and change   A: choose" : "Arrows: move and change   Enter: choose";
        Hud.Text(help, x + 28, y + first.Value + (menu.Items.Count * MenuLine) + 14, new Color(158, 166, 188), 1);
    }

    private void DrawControls(float x, float y)
    {
        (string Action, string Pad, string Key)[] lines =
        [
            ("Accelerate", "Right trigger", "Up"), ("Brake, drive back", "Left trigger", "Down"), ("Steer", "Left stick", "Left, right"),
            ("Hand brake: a short press", "A", "Space"), ("in a corner starts a slide", "", ""), ("Back on the road", "Y", "R"), ("Change the view", "RB", "C"),
            ("Look around", "Right stick", "Q, E, T"), ("Open the map, set a target", "Back", "M"),
            ("Show or hide the line", "X", "L"), ("Pause", "Start", "Enter")
        ];
        var isPad = Input.Device == InputDevice.GamePad;
        Hud.Rectangle(x, y, 560, 100 + (lines.Length * 32) + 40, s_back * 0.9f);
        Hud.Text("Controls", x + 28, y + 22, Color.White, 5);
        for (var i = 0; i < lines.Length; i++)
        {
            Hud.Text(lines[i].Action, x + 28, y + 90 + (i * 32), Color.White, 2);
            Hud.Text(isPad ? lines[i].Pad : lines[i].Key, x + 390, y + 90 + (i * 32), new Color(236, 200, 120), 2);
        }

        Hud.Text(isPad ? "B: back" : "Escape: back", x + 28, y + 100 + (lines.Length * 32) + 8, new Color(158, 166, 188), 2);
    }

    private void Restart()
    {
        (_progress, _isOver, _message, _wrongWay, _sight) = (StartPlace, false, 0, 0, null);
        _clock = new LapClock(_circuit.Count, StartPlace);
        _guide?.Clear();
        _arrival = 0;
        CloseMap();
        _traces.Clear();
        _race = null;
        PlaceOnCircuit();
        if (_mode == Mode.Race)
        {
            _race = new Race(
            [
                new Racer("You", _car, _circuit, 0),
                .. s_rivals.Select((name, i) =>
                {
                    // leaves the slow cars out, because nobody would race against them
                    var fast = Enumerable.Range(0, CarSpec.All.Length).Where(model => CarSpec.All[model].IsFast).ToArray();
                    var model = fast[(_model + i + 1) % fast.Length];
                    return new Racer(name, new Car(CarSpec.All[model], Vector2.Zero, 0), _circuits[model], s_levels[_level].Pace - (i * 0.015f));
                })
            ], _laps);
            _progress = _race.Player.Progress;
            _cameraYaw = _car.Heading;
        }

        SetWeather(_weather);
        if (_city is not null)
        {
            _city.HasBarriers = _mode != Mode.Free;
        }

        StartLife();
    }

    private void PutBack()
    {
        if (_race is not null)
        {
            _race.PutBack(_race.Player);
        }
        else if (_mode == Mode.Free)
        {
            var (place, heading) = _streets.FindFreePlace(_car.Position, _car.Heading, _obstacles);
            _car.Place(place, heading);
        }
        else
        {
            PlaceOnCircuit();
        }

        (_cameraYaw, _cameraSpeed) = (_car.Heading, 0);
    }

    private void PlaceOnCircuit()
    {
        var index = (int)MathF.Round(_progress);
        _car.Place(_circuit.GetCenter(index), Car.GetHeading(_circuit.GetForward(index)));
        (_cameraYaw, _cameraSpeed) = (_car.Heading, 0);
    }

    private Pedals ReadPedals()
    {
        var throttle = MathF.Max(ReadTrigger(Input.RightTrigger), Input.IsDown(Keys.Up, Keys.W, Keys.LeftShift) ? 1 : 0);
        var brake = MathF.Max(ReadTrigger(Input.LeftTrigger), Input.IsDown(Keys.Down, Keys.S) ? 1 : 0);
        var keys = (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0);
        // bends the stick, so that small moves are precise
        var stick = Input.Stick.X;
        var steering = keys != 0 ? keys : MathF.Sign(stick) * MathF.Pow(MathF.Abs(stick), 1.5f);
        return new Pedals(throttle, brake, steering, Input.IsDown(Keys.Space));
    }

    /// <summary>
    /// Leaves out both ends of a trigger, because few of them rest at zero or reach one.
    /// </summary>
    private static float ReadTrigger(float value)
    {
        return MathHelper.Clamp((value - 0.06f) / 0.8f, 0, 1);
    }

    private void MoveCamera(float elapsed)
    {
        // looks where the car goes more than where its nose points, so that a slide stays in the picture
        var wished = _car.Speed > 6 ? _car.Heading + (MathHelper.WrapAngle(Car.GetHeading(_car.Velocity) - _car.Heading) * 0.55f) : _car.Heading;
        _cameraYaw += MathHelper.WrapAngle(wished - _cameraYaw) * (1 - MathF.Exp(-6 * elapsed));
        // follows the weight of the car a little late, so that the eye feels the braking and the corner
        _rise = MathHelper.Lerp(_rise, _poses[0].Place.Y, 1 - MathF.Exp(-5 * elapsed));
        _sway = Vector2.Lerp(_sway, _car.Lean, 1 - MathF.Exp(-5 * elapsed));
        if (_mode == Mode.Free)
        {
            // comes closer at once before a house, and goes back slowly
            var way = Car.GetForward(_cameraYaw - (_look.X * 2.2f)) * -8.8f;
            var free = MathHelper.Clamp((_obstacles.FindFreeShare(_car.Position, _car.Position + way) * 8.8f / (_view == 0 ? 5.6f : 8.2f)) - 0.08f, 0.15f, 1);
            _reach = free < _reach ? free : MathHelper.Lerp(_reach, free, 1 - MathF.Exp(-3 * elapsed));
        }

        _cameraSpeed = MathHelper.Lerp(_cameraSpeed, MathF.Abs(_car.Speed), 1 - MathF.Exp(-1.5f * elapsed));
    }

    private (Vector3 Eye, Vector3 Target) GetCamera()
    {
        if (!_isDriving)
        {
            // walks slowly around the car, and keeps it on the right of the menu
            var angle = _car.Heading + 2.6f + (_time * 0.1f);
            var look = Car.GetForward(angle);
            var aside = new Vector2(-look.Y, look.X) * -1.5f;
            return (MeshBuilder.At(_car.Position - (look * 7) + aside, 1.35f), MeshBuilder.At(_car.Position + aside, 0.75f));
        }

        if (_view == 2)
        {
            var hood = MeshBuilder.At(_car.Position + (_car.Forward * 0.75f), 1.3f + _rise);
            return (hood, hood + MeshBuilder.At(Car.GetForward(_car.Heading - (_look.X * 1.6f)) * 10, -0.3f + (_sway.Y * 0.03f) + (_look.Y * 9)));
        }

        var forward = Car.GetForward(_cameraYaw - (_look.X * 2.2f));
        var (distance, height) = _view == 0 ? (5.6f, 1.75f) : (8.2f, 2.9f);
        // goes down to look up, so that the car stays in the picture
        height = MathHelper.Lerp(height, 0.9f, _look.Y);
        distance += MathHelper.Clamp(_sway.Y, -13, 13) * 0.05f;
        var eye = _car.Position - (new Vector2(-forward.Y, forward.X) * _sway.X * 0.025f) - (forward * distance * (_mode == Mode.Free ? _reach : 1));
        // keeps the eye between the walls when the car stands across the road
        eye += (_mode == Mode.Free ? null : _circuit.FindWayBack(eye, 0.4f, _progress)) ?? Vector2.Zero;
        return (MeshBuilder.At(eye, height + _rise), MeshBuilder.At(_car.Position + (forward * 6), 1.15f + _rise + (_look.Y * 6)));
    }

    /// <summary>
    /// Shows the fast way on the road, which turns orange where the car must brake.
    /// </summary>
    private void DrawLine()
    {
        const int length = 44;
        var first = (int)MathF.Ceiling(_progress) + 2;
        for (var i = first; i < first + length; i++)
        {
            var excess = _car.Speed - _circuit.GetSpeed(i);
            var color = Color.Lerp(s_calm, s_hot, MathHelper.SmoothStep(0, 1, MathHelper.Clamp((excess + 4) / 6, 0, 1)));
            var fade = MathF.Min(1, (first + length - i) / 14f);
            var (place, forward) = (_circuit.GetLine(i), Vector2.Normalize(_circuit.GetLine(i + 1) - _circuit.GetLine(i)));
            var right = new Vector2(-forward.Y, forward.X) * 0.8f;
            var (tip, back) = (forward * 1.1f, forward * -0.6f);
            foreach (var side in new[] { right, -right })
            {
                Shapes.Quad(
                    MeshBuilder.At(place + tip, 0.03f), MeshBuilder.At(place + side, 0.03f), MeshBuilder.At(place + side + back, 0.03f), MeshBuilder.At(place + tip + back, 0.03f),
                    color * (0.6f * fade * (_weather.IsNight ? 0.6f : 1)));
            }
        }
    }

    private void DrawSpeed(float x, float y)
    {
        Hud.Rectangle(x, y, 186, 106, s_back * 0.8f);
        var speed = $"{MathF.Abs(_car.Speed) * 3.6f:0}";
        Hud.Text(speed, x + 126 - Hud.Measure(speed, 6), y + 14, Color.White, 6);
        Hud.Text("km/h", x + 130, y + 46, new Color(158, 166, 188), 1);
        Hud.Text(_car.Speed < -0.5f ? "R" : $"{_car.Gear + 1}", x + 140, y + 14, new Color(236, 200, 120), 4);
        var turns = MathHelper.Clamp(_car.EngineSpeed / _car.Setup.Redline, 0, 1);
        Hud.Rectangle(x + 14, y + 74, 158, 10, new Color(44, 52, 76));
        Hud.Rectangle(x + 14, y + 74, 158 * turns, 10, Color.Lerp(s_calm, s_hot, MathHelper.Clamp((turns - 0.8f) * 6, 0, 1)));
        // shows how much of the grip is used, which the picture alone does not tell
        Hud.Rectangle(x + 14, y + 90, 158, 5, new Color(44, 52, 76));
        Hud.Rectangle(x + 14, y + 90, 158 * MathHelper.Clamp(_car.Slip / 1.5f, 0, 1), 5, new Color(214, 206, 196));
    }

    /// <summary>
    /// Shows the circuit of the menu, with its start.
    /// </summary>
    private void DrawTrack(float x, float y)
    {
        var picture = _trackPictures[_track];
        Hud.Rectangle(x, y, MapWidth, 52, s_back * 0.9f);
        Hud.Text(Track.All[_track].Name, x + 12, y + 10, Color.White, 2);
        Hud.Text($"{_lengths[_track] / 1000:0.0} km a lap   Checkered: start", x + 12, y + 35, new Color(158, 166, 188), 1);
        Hud.Picture(picture.Image, x, y + 52, 1);
        DrawStart(picture, x, y + 52, Track.All[_track], true);
    }

    /// <summary>
    /// Draws a small checkered flag at the start of a race, and dots that go the way of the cars.
    /// </summary>
    private void DrawStart(MapPicture picture, float x, float y, Track track, bool hasWay)
    {
        var place = picture.GetPlace(track.Start);
        DrawFlag(new Vector2(x, y) + place);
        for (var i = 0; i < 3 && hasWay; i++)
        {
            var (dot, size) = (place + (track.Forward * (12 + (i * 7))), 5 - i);
            Hud.Rectangle(x + dot.X - (size / 2f), y + dot.Y - (size / 2f), size, size, new Color(236, 200, 120));
        }
    }

    private void DrawFlag(Vector2 place)
    {
        const int square = 4;
        var (left, top) = (place.X - square, place.Y - square);
        Hud.Rectangle(left - 2, top - 2, (square * 2) + 4, (square * 2) + 4, new Color(236, 200, 120));
        for (var i = 0; i < 4; i++)
        {
            Hud.Rectangle(left + (i % 2 * square), top + (i / 2 * square), square, square, i is 0 or 3 ? Color.White : new Color(20, 22, 26));
        }
    }

    private void DrawMap(float x, float height)
    {
        var isCity = _mode == Mode.Free;
        var picture = isCity ? _cityPicture : _trackPictures[_built];
        var y = height - picture.Image.Height - 24;
        Hud.Picture(picture.Image, x, y, 1);
        Hud.Rectangle(x, y - 20, picture.Image.Width, 20, s_back * 0.8f);
        Hud.Text(isCity ? "Checkered: start of a race" : "Checkered: start", x + 8, y - 14, new Color(210, 214, 220), 1);
        foreach (var track in isCity ? Track.All : [Track.All[_built]])
        {
            DrawStart(picture, x, y, track, !isCity);
        }

        if (isCity && _guide.Route is { } route)
        {
            for (var along = _guide.Along; along < route.Length; along += picture.Scale)
            {
                var spot = picture.GetPlace(route.GetPlace(along));
                Hud.Rectangle(x + (int)spot.X - 1, y + (int)spot.Y - 1, 2, 2, s_way);
            }
        }

        if (isCity)
        {
            if (_guide.Target is { } target)
            {
                Mark(target, s_way, 7);
            }

            var next = _tour.FindNext(_car.Position);
            foreach (var sight in _tour.Sights)
            {
                Mark(sight.Place, _tour.IsFound(sight) ? new Color(112, 122, 140) : new Color(120, 196, 226), sight == next ? 7 : 5);
            }
        }

        foreach (var rival in _race?.Racers.Skip(1) ?? [])
        {
            Mark(rival.Car.Position, new Color(120, 196, 226), 5);
        }

        Mark(_car.Position, new Color(236, 200, 120), 7);

        void Mark(Vector2 position, Color color, int size)
        {
            var place = picture.GetPlace(position);
            Hud.Rectangle(x + (int)place.X - (size / 2) - 1, y + (int)place.Y - (size / 2) - 1, size + 2, size + 2, s_back);
            Hud.Rectangle(x + (int)place.X - (size / 2), y + (int)place.Y - (size / 2), size, size, color);
        }
    }

    /// <summary>
    /// Paints one circuit, as large as its picture allows.
    /// </summary>
    private MapPicture PaintTrack(Track track)
    {
        const int margin = 16;
        var points = Lines.Resample(Circuit.FindCenter(track.Bends), 2, true);
        var (low, high) = (points.Aggregate(Vector2.Min), points.Aggregate(Vector2.Max));
        var scale = MathF.Max((high.X - low.X) / (MapWidth - (2 * margin)), (high.Y - low.Y) / (MapHeight - (2 * margin)));
        low = ((low + high) / 2) - (new Vector2(MapWidth, MapHeight) * scale / 2);
        return Paint(low, scale, MapWidth, MapHeight, points, 2, new Color(226, 228, 232));
    }

    private MapPicture PaintCity()
    {
        var (low, high) = CityBuilder.Border;
        var points = _map.Streets.Where(street => street.Width > 7).SelectMany(street => Lines.Resample(street.Points, 6, false));
        return Paint(low, CityScale, (int)((high.X - low.X) / CityScale), (int)((high.Y - low.Y) / CityScale), points, 1, new Color(120, 128, 142));
    }

    /// <summary>
    /// Paints the water and the lines of a map.
    /// </summary>
    /// <param name="scale">The width of a pixel, in meters.</param>
    private MapPicture Paint(Vector2 low, float scale, int width, int height, IEnumerable<Vector2> line, int size, Color color)
    {
        var pixels = Enumerable.Repeat(s_back * 0.8f, width * height).ToArray();
        var water = _map.Water.Where(ring => MathF.Abs(Polygon.GetArea(ring)) > 4000).ToList();
        Parallel.For(0, pixels.Length, i =>
        {
            var place = low + (new Vector2(i % width, i / width) * scale);
            if (water.Count(ring => Polygon.Contains(ring, place)) % 2 == 1)
            {
                pixels[i] = new Color(52, 84, 108);
            }
        });

        foreach (var place in line)
        {
            var point = ((place - low) / scale).ToPoint();
            for (var i = 0; i < size * size; i++)
            {
                var (x, y) = (point.X + (i % size), point.Y + (i / size));
                if (x >= 0 && y >= 0 && x < width && y < height)
                {
                    pixels[(y * width) + x] = color;
                }
            }
        }

        var image = new Texture2D(GraphicsDevice, width, height);
        image.SetData(pixels);
        return new MapPicture(image, low, scale);
    }

    /// <summary>
    /// A painted map, which knows where each place of the city is on it.
    /// </summary>
    private sealed record MapPicture(Texture2D Image, Vector2 Low, float Scale)
    {
        public Vector2 GetPlace(Vector2 place)
        {
            return (place - Low) / Scale;
        }
    }
}
