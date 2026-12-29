using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace NightShift;

public sealed class NightShiftGame : SampleGame
{
    private const int PanelWidth = 550;
    private const int RowHeight = 30;
    private const float ResultDelay = 1.6f;

    private static readonly Color s_panel = new(22, 26, 42);
    private static readonly Color s_chosen = new(52, 70, 112);
    private static readonly Color s_quiet = new(158, 166, 188);
    private static readonly Color s_credits = new(236, 200, 120);
    private static readonly Color s_calm = new(86, 158, 214);
    private static readonly Color s_hot = new(236, 138, 66);
    private static readonly Color s_garage = new(110, 200, 150);

    private readonly NightMenu _menu = new();
    private readonly ProfileFile? _file;
    private readonly Dictionary<string, GltfModel> _models = [];

    // stays far from the city, so that the garage has nothing around it
    private readonly Vector3 _stage = new(0, 0, 3000);

    private Profile _profile = new();
    private ModelRenderer _renderer = null!;
    private CityView _city = null!;
    private CarView _cars = null!;
    private CarSounds _sounds = null!;
    private NightHud _drawing = null!;
    private Car _car = null!;
    private Session? _session;
    private IReadOnlyList<Barrier> _barriers = [];
    private Navigator? _navigator;
    private Traffic _traffic = null!;
    private Job? _job;
    private bool _isBestJob;
    private Screen _screen = Screen.Title;
    private Challenge? _card;
    private CarSpec? _offer;
    private Tuning? _preview;
    private int? _paintPreview;
    private int _view;
    private float _cameraYaw;
    private float _cameraSpeed;
    private float _time;
    private float _resultTime;
    private float _throttle;
    private int _reward;
    private float? _oldTime;
    private string _notice = "";
    private float _noticeTime;

    public NightShiftGame(SampleOptions options)
        : base("Night Shift", options)
    {
        LeavesOnEscape = false;
        Background = CityView.Haze;
        // plays without the saved game in a script, so that a picture never depends on it
        _file = options.IsScripted ? null : ProfileFile.CreateDefault();
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.B, Keys.Back);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.Y, Keys.R);
        Input.Map(Buttons.RightShoulder, Keys.C);
        // gives the stick keys that no pedal uses, because it also steers
        Input.Map(Buttons.LeftThumbstickUp, Keys.PageUp);
        Input.Map(Buttons.LeftThumbstickDown, Keys.PageDown);
        Input.Map(Buttons.LeftThumbstickLeft, Keys.Home);
        Input.Map(Buttons.LeftThumbstickRight, Keys.End);
    }

    private enum Screen
    {
        Title,
        Drive,
        Garage,
        Menu,
        Result
    }

    private string AcceptName => Input.HasGamePad ? "A" : "Enter";

    private string UseName => Input.HasGamePad ? "X" : "E";

    private string BackName => Input.HasGamePad ? "B" : "Escape";

    private string ResetName => Input.HasGamePad ? "Y" : "R";

    private string MenuName => Input.HasGamePad ? "Back" : "Escape";

    private Car Player => _session?.Player.Car ?? _car;

    private CarSetup OwnSetup => _job?.Kind == JobKind.Taxi ? new CarSetup(CarSpec.Cab, new Tuning()) : _profile.Setup;

    private Color Paint => CarView.Paints[(_paintPreview ?? _profile.Car.Paint) % CarView.Paints.Count].Color;

    internal static Color GetColor(JobKind kind)
    {
        return kind == JobKind.Taxi ? new Color(236, 204, 96) : new Color(104, 200, 214);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        _renderer.SetLight(new Vector3(0.62f, 0.62f, 0.76f), new Vector3(0.52f, 0.42f, 0.36f), new Vector3(0.5f, -0.8f, -0.3f));
        _city = new CityView(GraphicsDevice, _renderer, Load, new Scenery());
        _cars = new CarView(GraphicsDevice, _renderer, Load);
        _sounds = new CarSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds"));
        _drawing = new NightHud(GraphicsDevice, Hud);
        _profile = _file?.Load() ?? new Profile();
        PlaceCar(Gate.Garage, MathHelper.PiOver2);
        OpenTitle();
    }

    protected override void UnloadContent()
    {
        _renderer.Dispose();
        _city.Dispose();
        _cars.Dispose();
        _sounds.Dispose();
        _drawing.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        _noticeTime -= elapsed;
        if (_screen == Screen.Drive)
        {
            StepDrive(elapsed);
        }
        else
        {
            if (_screen == Screen.Title)
            {
                StepTraffic(elapsed);
            }

            StepMenu();
        }

        var isHeard = _screen is Screen.Drive;
        _sounds.Update(isHeard ? Player : null, _throttle, elapsed);
        MoveCamera(elapsed);
    }

    protected override Sun? GetSun()
    {
        // lets the last light of the evening come lower than the lamps, but not so low that a whole street lies in the shadow of its houses
        return _screen == Screen.Garage
            ? new Sun(new Vector3(0.5f, -1, -0.3f), _stage, 6, 0.4f)
            : new Sun(new Vector3(0.7f, -0.8f, -0.25f), At(Player.Position + (Player.Forward * 26), 0), 56, 0.4f);
    }

    protected override void DrawWorld()
    {
        var projection = CreateProjection(_screen == Screen.Garage ? 42 : 60 + (_cameraSpeed * 0.12f), 0.3f, 1500);
        if (_screen == Screen.Garage)
        {
            DrawStage(projection);
            return;
        }

        var (eye, target) = GetCamera();
        var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
        _city.Draw(view, projection, eye);
        DrawGroundLights(view, projection);
        _renderer.SetFog(CityView.Haze, 160, 900);
        _renderer.Begin(view, projection);
        foreach (var (car, paint) in GetCars())
        {
            if (car != Player || _view != 2 || _screen == Screen.Title)
            {
                _cars.Draw(car, paint);
            }
        }

        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection, CityView.Haze, 160, 900);
        foreach (var (car, _) in GetCars())
        {
            if (car != Player || _view != 2 || _screen == Screen.Title)
            {
                _cars.DrawLamps(Shapes, car);
            }
        }

        DrawBarriers();
        CityView.DrawSignals(Shapes, new Vector2(eye.X, eye.Z), (crossing, road) => _session is null ? _traffic.GetSignal(crossing, road) : Signal.Go);
        DrawPassenger();
        Shapes.End();
        DrawGates(view, projection);
        DrawGhost(view, projection);
    }

    protected override void DrawHud()
    {
        switch (_screen)
        {
            case Screen.Title:
                Hud.CenteredText("NIGHT SHIFT", ScreenWidth / 2f, 90, Color.White, 8);
                Hud.CenteredText("An evening, a city, and a car that gets better", ScreenWidth / 2f, 165, s_quiet);
                DrawMenu((ScreenWidth - PanelWidth) / 2f, _menu.Title == "How to drive" ? 210 : 260);
                break;
            case Screen.Garage:
                DrawGarage();
                break;
            case Screen.Drive:
                DrawDrive();
                break;
            case Screen.Result:
                DrawResult();
                break;
            default:
                DrawMenu(60, 90);
                break;
        }

        if (_noticeTime > 0)
        {
            Hud.Rectangle((ScreenWidth / 2f) - 260, 196, 520, 34, s_panel * 0.92f);
            Hud.CenteredText(_notice, ScreenWidth / 2f, 206, Color.White);
        }
    }

    private static string Format(float time)
    {
        return $"{(int)time / 60}:{time % 60:00.00}";
    }

    private static Color GetColor(Challenge challenge)
    {
        return challenge.Kind switch
        {
            ChallengeKind.Licence => new Color(120, 170, 232),
            ChallengeKind.Race => new Color(236, 150, 90),
            _ => new Color(186, 150, 224)
        };
    }

    private static Color GetColor(Medal medal)
    {
        return medal switch
        {
            Medal.Gold => new Color(240, 200, 96),
            Medal.Silver => new Color(200, 208, 220),
            Medal.Bronze => new Color(204, 138, 92),
            _ => s_quiet
        };
    }

    private static Vector3 At(Vector2 position, float height = 0.03f)
    {
        return new Vector3(position.X, height, position.Y);
    }

    private GltfModel Load(string name)
    {
        if (!_models.TryGetValue(name, out var model))
        {
            _models[name] = model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "City", $"{name}.gltf"));
        }

        return model;
    }

    private void Tell(string notice)
    {
        (_notice, _noticeTime) = (notice, 3);
    }

    private void Save()
    {
        if (_file?.Save(_profile) == false)
        {
            Tell("The game could not be saved");
        }
    }

    // Driving

    private void StepDrive(float elapsed)
    {
        var pedals = ReadPedals();
        _throttle = pedals.Throttle;
        if (Input.IsPressed(Keys.C))
        {
            _view = (_view + 1) % 3;
        }

        if (Input.IsPressed(Keys.R))
        {
            Rescue();
        }

        if (_session is null)
        {
            Contact.Move(_car, pedals, elapsed);
            _cars.Update(_car, elapsed);
            StepTraffic(elapsed);
            if (_job is not null)
            {
                StepJob(_job, elapsed);
                return;
            }

            var place = FindPlace();
            if (Input.IsPressed(Keys.Escape))
            {
                OpenPause();
            }
            else if (Input.IsPressed(Keys.E, Keys.Enter) && place is not null)
            {
                place();
            }
            else if (Input.IsPressed(Keys.Enter))
            {
                OpenPause();
            }

            return;
        }

        _session.Update(pedals, elapsed);
        foreach (var racer in _session.Racers)
        {
            _cars.Update(racer.Car, elapsed);
        }

        if (_session.State is SessionState.Finished or SessionState.Failed)
        {
            _resultTime += elapsed;
            if (_resultTime > ResultDelay)
            {
                OpenResult();
            }
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            OpenPause();
        }
    }

    private void StepTraffic(float elapsed)
    {
        _traffic.Update(_car, elapsed);
        foreach (var other in _traffic.Cars)
        {
            _cars.Update(other.Car, elapsed);
        }
    }

    private void StepJob(Job job, float elapsed)
    {
        var stop = job.Next;
        if (job.Update(_car, _car.LastHit, elapsed) && stop is not null)
        {
            Tell(stop.IsPickup ? $"{stop.Passenger!.Name}: hello!"
                : job.Kind == JobKind.Taxi ? $"{stop.Passenger!.Name} pays {job.LastPay} credits" : $"Parcel {job.Done}: {job.LastPay} credits");
            _navigator = job.Next is { } next ? new Navigator(next.Position) : null;
        }

        if (job.IsOver)
        {
            OpenJobResult(job);
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            OpenPause();
        }
    }

    private void StartJob(JobKind kind)
    {
        var stand = Gate.Stands.First(item => item.Kind == kind).Position;
        var job = new Job(kind, Random, stand);
        var way = new Navigator(job.Next!.Position);
        // starts with the nose to the first address
        var road = way.GetWay(stand).Take(3).ToList();
        _job = null;
        PlaceCar(stand, Car.GetHeading(road[^1] - road[0]));
        (_job, _navigator) = (job, way);
        Drive();
    }

    private void LeaveJob()
    {
        _job = null;
        PlaceCar(_car.Position, _car.Heading);
        Drive();
    }

    private Pedals ReadPedals()
    {
        var throttle = MathF.Max(Input.RightTrigger, Input.IsDown(Keys.Up, Keys.W, Keys.LeftShift) ? 1 : 0);
        var brake = MathF.Max(Input.LeftTrigger, Input.IsDown(Keys.Down, Keys.S) ? 1 : 0);
        var keys = (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0);
        // bends the stick, so that small moves are precise
        var stick = Input.Stick.X;
        var steering = keys != 0 ? keys : MathF.Sign(stick) * MathF.Pow(MathF.Abs(stick), 1.5f);
        return new Pedals(throttle, brake, steering, Input.IsDown(Keys.Space));
    }

    /// <summary>
    /// Finds what the use button does here, or nothing.
    /// </summary>
    private Action? FindPlace()
    {
        foreach (var (kind, position) in Gate.Stands)
        {
            if (Vector2.Distance(_car.Position, position) < Gate.Reach)
            {
                return () => OpenJob(kind, Drive);
            }
        }

        return Vector2.Distance(_car.Position, Gate.Garage) < Gate.Reach ? OpenGarage
            : Gate.All.FirstOrDefault(gate => Vector2.Distance(_car.Position, gate.Position) < Gate.Reach) is { } gate ? () => OpenGate(gate, Drive) : null;
    }

    private void Rescue()
    {
        if (_session is not null)
        {
            if (_session.State == SessionState.Running)
            {
                _session.Rescue();
            }

            return;
        }

        var place = Streets.FindAround(_car.Position).MinBy(item => item.Distance);
        var forward = place.Road.GetForward(place.Index);
        _car.Place(place.Point, Car.GetHeading(Vector2.Dot(forward, _car.Forward) < 0 ? -forward : forward));
    }

    private void PlaceCar(Vector2 position, float heading)
    {
        _cars.Forget();
        _car = new Car(_profile.Setup, position, heading) { HasAids = _profile.HasAids };
        (_cameraYaw, _cameraSpeed) = (heading, 0);
        _navigator = _profile.Next is { } next ? new Navigator(next.Start) : null;
        _traffic = new Traffic(Random, position);
    }

    private void Drive()
    {
        _car.Setup = OwnSetup;
        _car.HasAids = _profile.HasAids;
        if (_session is not null)
        {
            _session.Player.Car.HasAids = _profile.HasAids;
        }

        (_offer, _preview, _paintPreview) = (null, null, null);
        _screen = Screen.Drive;
    }

    private void Begin(Challenge challenge)
    {
        _cars.Forget();
        _session = new Session(challenge, _profile.Setup, Paint, _profile.HasAids);
        _barriers = Barrier.FindAll(challenge.Route);
        _resultTime = 0;
        (_cameraYaw, _cameraSpeed) = (Player.Heading, 0);
        Drive();
    }

    private void Leave()
    {
        var challenge = _session!.Challenge;
        (_session, _barriers) = (null, []);
        PlaceCar(challenge.Start, Car.GetHeading(challenge.Route.GetForward(0)));
        Drive();
    }

    // Menus

    private void StepMenu()
    {
        if (Input.IsRepeated(Keys.Up, Keys.W, Keys.PageUp))
        {
            _menu.Move(-1);
        }

        if (Input.IsRepeated(Keys.Down, Keys.S, Keys.PageDown))
        {
            _menu.Move(1);
        }

        if (Input.IsPressed(Keys.Left, Keys.A, Keys.Home))
        {
            _menu.Turn(-1);
        }

        if (Input.IsPressed(Keys.Right, Keys.D, Keys.End))
        {
            _menu.Turn(1);
        }

        if (Input.IsPressed(Keys.Enter, Keys.Space, Keys.E))
        {
            _menu.Choose();
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Back))
        {
            _menu.Back?.Invoke();
        }

        if (_screen == Screen.Garage)
        {
            _menu.Items[_menu.Index].Show?.Invoke();
        }
    }

    private void OpenTitle()
    {
        _screen = Screen.Title;
        var isNew = _profile.Medals.Count == 0 && _profile.Ranks.Count == 0 && _profile.Credits == Profile.FirstCredits;
        var items = new List<MenuItem>
        {
            new(isNew ? "Start" : "Go on", isNew ? "A small car, and 500 credits" : $"{_profile.Car.Name}, {_profile.Credits} credits", Drive),
            new("How to drive", "The buttons, and the way to be fast", () => OpenHelp(OpenTitle)),
            new("Settings", "The aids and the line on the road", () => OpenSettings(OpenTitle))
        };
        if (!isNew)
        {
            items.Add(new MenuItem("New game", "It replaces the saved game", OpenNewGame));
        }

        items.Add(new MenuItem("Quit", "The game is saved", Exit));
        _menu.Open("Night Shift", items, null);
    }

    private void OpenNewGame()
    {
        _menu.Open("New game?", [new("No, keep my cars", "Back to the first page", OpenTitle), new("Yes, start again", "The saved game is lost", () =>
        {
            _profile = new Profile { HasAids = _profile.HasAids, HasLine = _profile.HasLine };
            Save();
            PlaceCar(Gate.Garage, MathHelper.PiOver2);
            Drive();
        })], OpenTitle);
    }

    private void OpenPause()
    {
        _screen = Screen.Menu;
        if (_session is { } session)
        {
            _menu.Open("Pause", [
                new("Go on", "Back to the road", Drive), new("Start again", session.Challenge.Title, () => Begin(session.Challenge)),
                new("How to drive", "The buttons, and the way to be fast", () => OpenHelp(OpenPause)),
                new("Settings", "The aids and the line on the road", () => OpenSettings(OpenPause)), new("Give up", "Back to the free city", Leave)
            ], Drive);
            return;
        }

        if (_job is { } job)
        {
            _menu.Open("Pause", [
                new("Go on", "Back to the road", Drive), new("How to drive", "The buttons, and the way to be fast", () => OpenHelp(OpenPause)),
                new("Settings", "The aids and the line on the road", () => OpenSettings(OpenPause)), new("End the work", "What is done is paid", () =>
                {
                    job.End();
                    OpenJobResult(job);
                })
            ], Drive);
            return;
        }

        _menu.Open("Pause", [
            new("Go on", "Back to the road", Drive), new("Events", "All the events, and a quick way to each", OpenEvents), new("Garage", "Cars, parts and paint", OpenGarage),
            new("How to drive", "The buttons, and the way to be fast", () => OpenHelp(OpenPause)),
            new("Settings", "The aids and the line on the road", () => OpenSettings(OpenPause)), new("First page", "The game is saved", () =>
            {
                Save();
                OpenTitle();
            })
        ], Drive);
    }

    private void OpenHelp(Action back)
    {
        var isTitle = _screen == Screen.Title;
        _menu.Open("How to drive", [new("Back", "", back)], back);
        _screen = isTitle ? Screen.Title : Screen.Menu;
    }

    private void OpenSettings(Action back)
    {
        _menu.Open("Settings", [
            new("Driving aids", "The car stays straight, and never locks", ChangeAids, _profile.HasAids ? "On" : "Off", _ => ChangeAids()),
            new("Line on the road", "Blue: push. Orange: brake", ChangeLine, _profile.HasLine ? "On" : "Off", _ => ChangeLine()), new("Back", "", back)
        ], back);

        void ChangeAids()
        {
            _profile.HasAids = !_profile.HasAids;
            Save();
            OpenSettings(back);
        }

        void ChangeLine()
        {
            _profile.HasLine = !_profile.HasLine;
            Save();
            OpenSettings(back);
        }
    }

    private void OpenEvents()
    {
        _screen = Screen.Menu;
        var next = _profile.Next;
        _menu.Open("Events", [.. Challenge.All.Select(challenge => CreateItem(challenge, OpenEvents)),
            .. Gate.Stands.Select(stand => new MenuItem(GetTitle(stand.Kind), GetHint(stand.Kind), () => OpenJob(stand.Kind, OpenEvents), "Work")),
            new("Back", "", OpenPause)], OpenPause,
            next is null ? 0 : Challenge.All.ToList().IndexOf(next));
    }

    private static string GetTitle(JobKind kind)
    {
        return kind == JobKind.Taxi ? "Taxi" : "Parcels";
    }

    private static string GetHint(JobKind kind)
    {
        return kind == JobKind.Taxi ? "Three passengers, who like a soft ride" : "Five parcels, against the clock";
    }

    private void OpenJob(JobKind kind, Action back)
    {
        _screen = Screen.Menu;
        var best = _profile.Jobs.TryGetValue(kind, out var pay) ? $"Best: {pay}" : "";
        var car = kind == JobKind.Taxi ? "With the yellow taxi. Brake early" : $"With the {_profile.Car.Name}. Be quick";
        _menu.Open(GetTitle(kind), [new("Start", $"{GetHint(kind)}", () => StartJob(kind), best), new("Back", car, back)], back);
    }

    private void OpenJobResult(Job job)
    {
        _isBestJob = _profile.Settle(job);
        Save();
        _screen = Screen.Result;
        _menu.Open("Result", [
            new("Go on", "Back to the free city", LeaveJob), new("Work again", GetHint(job.Kind), () => StartJob(job.Kind)),
            new("Garage", $"{_profile.Credits} credits to spend", () =>
            {
                LeaveJob();
                OpenGarage();
            })
        ], LeaveJob);
        _menu.Move(-_menu.Index);
    }

    private void OpenGate(Gate gate, Action back)
    {
        _screen = Screen.Menu;
        _menu.Open(gate.Challenges[0].Title, [.. gate.Challenges.Select(challenge => CreateItem(challenge, back)), new("Drive on", "Back to the road", Drive)], Drive);
    }

    private MenuItem CreateItem(Challenge challenge, Action back)
    {
        var result = challenge.Kind == ChallengeKind.Race
            ? _profile.Ranks.TryGetValue(challenge.Id, out var rank) ? $"Place {rank}" : "New"
            : _profile.Medals.GetValueOrDefault(challenge.Id) is var medal && medal != Medal.None ? $"{medal}" : "New";
        var isOpen = _profile.IsOpen(challenge);
        return new MenuItem(challenge.Title, isOpen ? challenge.Hint : "Needs a medal in the three licences", () => OpenCard(challenge, back), isOpen ? result : "Closed",
            IsOpen: isOpen);
    }

    private void OpenCard(Challenge challenge, Action back)
    {
        _screen = Screen.Menu;
        var car = challenge.Loan is null ? $"With the {_profile.Car.Name}" : $"With a {challenge.Loan.Name}, lent for the test";
        _menu.Open(challenge.Title + " ", [
            new("Start", car, () => Begin(challenge)), new("Back", "", back)
        ], back);
        _card = challenge;
    }

    private void OpenResult()
    {
        _screen = Screen.Result;
        var session = _session!;
        _oldTime = _profile.Times.TryGetValue(session.Challenge.Id, out var time) ? time : null;
        _reward = _profile.Settle(session);
        Save();
        var again = new MenuItem("Try again", session.Challenge.Hint, () => Begin(session.Challenge));
        var leave = new MenuItem("Go on", "Back to the free city", Leave);
        var garage = new MenuItem("Garage", $"{_profile.Credits} credits to spend", () =>
        {
            Leave();
            OpenGarage();
        });
        _menu.Open("Result", _profile.IsDone(session.Challenge) ? [leave, garage, again] : [again, garage, leave], Leave);
        _menu.Move(-_menu.Index);
    }

    private void OpenGarage()
    {
        _screen = Screen.Garage;
        _menu.Open("Garage", [
            new("Cars", "Choose a car, or buy one", OpenCars, $"{_profile.Cars.Count} of {CarSpec.All.Count}", Show: ShowOwn),
            new("Parts", "More power, more grip", OpenParts, Show: ShowOwn),
            new("Paint", "Free, and as often as wished", OpenPaint, CarView.Paints[_profile.Car.Paint % CarView.Paints.Count].Name, Show: ShowOwn),
            new("Drive", "Back to the road", LeaveGarage, Show: ShowOwn)
        ], LeaveGarage);
        ShowOwn();
    }

    private void LeaveGarage()
    {
        Save();
        Drive();
    }

    private void ShowOwn()
    {
        (_offer, _preview, _paintPreview) = (null, null, null);
    }

    private void OpenCars()
    {
        _menu.Open("Cars", [
            .. CarSpec.All.Select(spec =>
            {
                var index = _profile.Cars.FindIndex(car => car.Name == spec.Name);
                return new MenuItem(spec.Name, spec.Story, () => Take(spec, index), index == _profile.Current ? "In use" : index >= 0 ? "Yours" : $"{spec.Price}",
                    Show: () => _offer = spec);
            }),
            new("Back", "", OpenGarage, Show: ShowOwn)
        ], OpenGarage, _profile.Current);

        void Take(CarSpec spec, int index)
        {
            if (index >= 0)
            {
                _profile.Current = index;
            }
            else if (!_profile.Buy(spec))
            {
                Tell($"{spec.Price - _profile.Credits} credits are missing");
                return;
            }
            else
            {
                Tell($"The {spec.Name} is yours");
            }

            Save();
            OpenCars();
        }
    }

    private void OpenParts()
    {
        var tuning = _profile.Car.Tuning;
        _menu.Open("Parts", [
            Item(Part.Engine, "Engine", "More power at every speed"), Item(Part.Tyres, "Tyres", "More grip, to turn and to brake later"),
            Item(Part.Brakes, "Brakes", "Shorter stops, with tyres that can follow"), Item(Part.Weight, "Weight", "Lighter, so better at everything"),
            new("Gears", "Left: a fast start. Right: a high speed", () => { }, $"< {tuning.Gearing:+0;-0;0} >", MoveGears, Show: ShowOwn),
            new("Back", "", OpenGarage, Show: ShowOwn)
        ], OpenGarage);

        MenuItem Item(Part part, string title, string hint)
        {
            var price = _profile.GetPrice(part);
            var level = Profile.GetLevel(tuning, part);
            return new MenuItem($"{title} {level}/{Tuning.MaxLevel}", hint, () => BuyPart(part), price is null ? "Best" : $"{price}",
                Show: () => (_offer, _preview) = (null, price is null ? null : Profile.Raise(tuning, part)));
        }

        void BuyPart(Part part)
        {
            if (_profile.Upgrade(part))
            {
                Save();
                OpenParts();
            }
            else if (_profile.GetPrice(part) is { } price)
            {
                Tell($"{price - _profile.Credits} credits are missing");
            }
        }

        void MoveGears(int step)
        {
            _profile.MoveGearing(step);
            OpenParts();
        }
    }

    private void OpenPaint()
    {
        _menu.Open("Paint", [
            .. CarView.Paints.Select((paint, i) => new MenuItem(paint.Name, "Free", () =>
            {
                _profile.Paint(i);
                Save();
                OpenGarage();
            }, i == _profile.Car.Paint % CarView.Paints.Count ? "In use" : "", Show: () => _paintPreview = i)),
            new("Back", "", OpenGarage, Show: ShowOwn)
        ], OpenGarage, _profile.Car.Paint % CarView.Paints.Count);
    }

    // World

    private IEnumerable<(Car Car, Color Paint)> GetCars()
    {
        return _session is null
            ? _traffic.Cars.Where(other => IsSeen(other.Car)).Select(other => (other.Car, other.Paint)).Prepend((_car, Paint))
            : _session.Racers.Select(racer => (racer.Car, racer.Paint));
    }

    /// <summary>
    /// Tells if a car of the traffic is in front of the camera, with some room for its shadow and its lights.
    /// </summary>
    private bool IsSeen(Car car)
    {
        var (eye, target) = GetCamera();
        var offset = At(car.Position) - eye;
        return offset.LengthSquared() < 300 * 300 && Vector3.Dot(offset, Vector3.Normalize(target - eye)) > MathF.Max(-30, (offset.Length() * 0.4f) - 30);
    }

    private void MoveCamera(float elapsed)
    {
        var car = Player;
        // looks where the car goes more than where its nose points, so that a slide stays in the picture
        var wished = car.Speed > 6 ? car.Heading + (MathHelper.WrapAngle(Car.GetHeading(car.Velocity) - car.Heading) * 0.5f) : car.Heading;
        _cameraYaw += MathHelper.WrapAngle(wished - _cameraYaw) * (1 - MathF.Exp(-5.5f * elapsed));
        _cameraSpeed = MathHelper.Lerp(_cameraSpeed, MathF.Abs(car.Speed), 1 - MathF.Exp(-1.5f * elapsed));
    }

    private (Vector3 Eye, Vector3 Target) GetCamera()
    {
        if (_screen == Screen.Title)
        {
            var angle = 0.6f + (_time * 0.05f);
            return (At(_car.Position, 2.2f) + (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 9), At(_car.Position, 2.4f));
        }

        var car = Player;
        if (_view == 2)
        {
            var hood = At(car.Position + (car.Forward * 0.5f), 1.32f);
            return (hood, hood + At(car.Forward * 10, -0.35f));
        }

        var forward = Car.GetForward(_cameraYaw);
        var (distance, height) = _view == 0 ? (7.6f, 3.5f) : (11f, 5.2f);
        var eye = car.Position - (forward * distance);
        // keeps the eye in the street when the car stands across it
        eye += Streets.FindWayBack(eye, 0.4f) ?? Vector2.Zero;
        return (At(eye, height), At(car.Position + (forward * 6), 0.9f));
    }

    private void DrawGroundLights(Matrix view, Matrix projection)
    {
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        DrawLine();
        foreach (var (car, _) in GetCars())
        {
            CarView.DrawShadow(Shapes, car.Position, car.Heading);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var (car, _) in GetCars())
        {
            CarView.DrawHeadlights(Shapes, car);
        }

        Shapes.End();
    }

    /// <summary>
    /// Draws the way to the next event in the free city, or the line of a fast driver in an event.
    /// </summary>
    private void DrawLine()
    {
        if (_session is null)
        {
            if (_navigator is not null && _screen != Screen.Title)
            {
                var way = _navigator.GetWay(_car.Position).Skip(2).Take(30).ToList();
                for (var i = 0; i < way.Count - 1; i++)
                {
                    DrawArrow(way[i], way[i + 1] - way[i], s_garage * (0.6f * (1 - (i / 30f))));
                }
            }

            return;
        }

        DrawStopBox();
        if (!_profile.HasLine)
        {
            return;
        }

        const int length = 46;
        var route = _session.Challenge.Route;
        var first = (int)MathF.Ceiling(_session.Player.Progress) + 1;
        for (var i = first; i < first + length; i++)
        {
            if (!route.IsClosed && (i < 0 || i >= route.Count - 1))
            {
                continue;
            }

            var excess = Player.Speed - _session.Plan.GetSpeed(i);
            var color = Color.Lerp(s_calm, s_hot, MathHelper.SmoothStep(0, 1, MathHelper.Clamp((excess + 4) / 5, 0, 1)));
            var fade = MathF.Min(1, (first + length - i) / 14f);
            DrawArrow(route.GetLine(i), route.GetLine(i + 1) - route.GetLine(i), color * (0.72f * fade));
        }
    }

    private void DrawArrow(Vector2 place, Vector2 direction, Color color)
    {
        var forward = Vector2.Normalize(direction);
        var right = new Vector2(-forward.Y, forward.X) * 1.05f;
        var (tip, back) = (forward * 1.2f, forward * -0.75f);
        Shapes.Quad(At(place + tip), At(place + right), At(place + right + back), At(place + tip + back), color);
        Shapes.Quad(At(place + tip), At(place - right), At(place - right + back), At(place + tip + back), color);
    }

    /// <summary>
    /// Shows who waits, or who just left the taxi, as a small figure that walks between the pavement and the car.
    /// </summary>
    private void DrawPassenger()
    {
        if (_job is not { Kind: JobKind.Taxi } job || job.Next is not { } next || _screen == Screen.Result)
        {
            return;
        }

        if (next.IsPickup)
        {
            Person(next, job.StopShare);
        }
        else if (job.StopShare > 0)
        {
            Person(next, 1 - job.StopShare);
        }

        void Person(JobStop stop, float share)
        {
            var place = Vector2.Lerp(stop.Side, _car.Position, share * 0.8f);
            var world = Matrix.CreateTranslation(At(place, 0));
            Solids.Column(Shapes.Triangle, world, 0.36f, 0.2f, 1.25f, 10, stop.Passenger!.Coat);
            Solids.Ball(Shapes.Triangle, Matrix.CreateScale(0.27f) * Matrix.CreateTranslation(0, 1.5f, 0) * world, new Color(232, 196, 164), 10);
        }
    }

    private void DrawStopBox()
    {
        var route = _session!.Challenge.Route;
        if (route.IsClosed || _session.Challenge.StopLength > 0)
        {
            var end = route.GetAny(route.Count - 1);
            var forward = route.GetForward(route.Count - 1);
            var right = new Vector2(-forward.Y, forward.X) * Route.HalfWidth;
            var back = forward * -_session.Challenge.StopLength;
            if (_session.Challenge.StopLength > 0)
            {
                Shapes.Quad(At(end - right), At(end + right), At(end + right + back), At(end - right + back), s_garage * 0.45f);
                return;
            }
        }

        DrawFinishLine(route.IsClosed ? 0 : route.Count - 1);
    }

    private void DrawFinishLine(int index)
    {
        var route = _session!.Challenge.Route;
        var (place, forward) = (route.GetAny(index), route.GetAnyForward(index));
        var right = new Vector2(-forward.Y, forward.X);
        for (var i = 0; i < 14; i++)
        {
            for (var row = 0; row < 2; row++)
            {
                var corner = place + (right * (i - 7)) + (forward * (row - 1));
                var color = (i + row) % 2 == 0 ? new Color(214, 214, 214) : new Color(40, 42, 50);
                Shapes.Quad(At(corner), At(corner + right), At(corner + right + forward), At(corner + forward), color * 0.9f);
            }
        }
    }

    private void DrawBarriers()
    {
        for (var i = 0; i < _barriers.Count; i++)
        {
            var (from, to) = (_barriers[i].From, _barriers[i].To);
            if (Vector2.DistanceSquared(from, Player.Position) > 250 * 250)
            {
                continue;
            }

            var color = i % 2 == 0 ? new Color(206, 116, 62) : new Color(210, 206, 200);
            Shapes.Quad(At(from, 0.35f), At(to, 0.35f), At(to, 1.05f), At(from, 1.05f), color);
        }
    }

    /// <summary>
    /// Shows the places to visit as soft columns of light, each with the color of its kind.
    /// </summary>
    private void DrawGates(Matrix view, Matrix projection)
    {
        if (_session is not null || _screen == Screen.Title)
        {
            return;
        }

        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        if (_job is not null)
        {
            if (_job.Next is { } stop)
            {
                Column(stop.Position, GetColor(_job.Kind));
            }

            Shapes.End();
            return;
        }

        foreach (var (kind, position) in Gate.Stands)
        {
            Column(position, GetColor(kind));
        }

        Column(Gate.Garage, s_garage);
        foreach (var gate in Gate.All)
        {
            Column(gate.Position, GetColor(gate.Challenges[0]) * (gate.Challenges.Any(_profile.IsOpen) ? 1 : 0.4f));
        }

        Shapes.End();

        void Column(Vector2 position, Color color)
        {
            const int sides = 24;
            // fades around the car, because a light in front of the eyes hides the road
            var near = MathHelper.Clamp((Vector2.Distance(position, _car.Position) - 14) / 14, 0, 1);
            for (var i = 0; i < sides; i++)
            {
                var (from, to) = (i * MathHelper.TwoPi / sides, (i + 1) * MathHelper.TwoPi / sides);
                var (a, b) = (new Vector2(MathF.Cos(from), MathF.Sin(from)) * 5, new Vector2(MathF.Cos(to), MathF.Sin(to)) * 5);
                var (low, clear) = (color * (0.42f * near), Color.Transparent);
                Shapes.Triangle(At(position + a), At(position + b), At(position + b, 7), low, low, clear);
                Shapes.Triangle(At(position + a), At(position + b, 7), At(position + a, 7), low, clear, clear);
                Shapes.Quad(At(position + a), At(position + b), At(position + (b * 0.9f)), At(position + (a * 0.9f)), color * 0.8f);
            }
        }
    }

    private void DrawGhost(Matrix view, Matrix projection)
    {
        if (_session is null || _session.Challenge.Kind == ChallengeKind.Race || !_profile.Ghosts.TryGetValue(_session.Challenge.Id, out var ghost))
        {
            return;
        }

        var place = _session.Time * 10;
        var index = (int)place;
        if (_session.State != SessionState.Running || index + 1 >= ghost.Count)
        {
            return;
        }

        var (from, to, share) = (ghost[index], ghost[index + 1], place - index);
        var position = Vector2.Lerp(new Vector2(from.X, from.Y), new Vector2(to.X, to.Y), share);
        if (Vector2.Distance(position, Player.Position) < 3)
        {
            // hides the ghost inside the car, where it would only blur the view
            return;
        }

        var heading = from.Heading + (MathHelper.WrapAngle(to.Heading - from.Heading) * share);
        _renderer.Begin(view, projection);
        GraphicsDevice.BlendState = BlendState.NonPremultiplied;
        _renderer.Alpha = 0.4f;
        _cars.Draw(Player.Setup.Spec.Model, new Color(150, 190, 220), CarView.GetPlace(position, heading));
        _renderer.Alpha = 1;
        GraphicsDevice.BlendState = BlendState.Opaque;
    }

    private void DrawStage(Matrix projection)
    {
        var angle = 0.7f + (_time * 0.12f);
        var target = _stage + new Vector3(0, 0.7f, 0);
        var eye = target + new Vector3(MathF.Cos(angle) * 8.2f, 2.1f, MathF.Sin(angle) * 8.2f);
        // moves the car to the right of the menu
        var side = Vector3.Normalize(Vector3.Cross(target - eye, Vector3.Up)) * 2.1f;
        var view = Matrix.CreateLookAt(eye - side, target - side, Vector3.Up);
        var hall = new Color(44, 50, 70);
        Stage.DrawSky(new Sky(hall, hall), view, projection);
        // blends the floor too, because an opaque one would cut the shadow that lies on it
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        Shapes.Disc(_stage, 14, new Color(74, 80, 100), new Color(44, 50, 70));
        CarView.DrawShadow(Shapes, new Vector2(_stage.X, _stage.Z), 0);
        Shapes.End();
        _renderer.SetFog(CityView.Haze, 160, 900);
        _renderer.Begin(view, projection);
        var name = _offer?.Name ?? _profile.Car.Name;
        var paint = _profile.Cars.Find(car => car.Name == name)?.Paint ?? _profile.Cars.Count;
        var color = _offer is null ? Paint : CarView.Paints[paint % CarView.Paints.Count].Color;
        _cars.Draw(CarSpec.Find(name).Model, color, CarView.GetPlace(new Vector2(_stage.X, _stage.Z), 0));
    }

    // Texts

    private void DrawMenu(float x, float y)
    {
        var height = 74 + (_menu.Items.Count * RowHeight) + 44;
        Hud.Rectangle(x, y, PanelWidth, height, s_panel * 0.94f);
        Hud.Text(_menu.Title.Trim(), x + 20, y + 18, Color.White, 3);
        for (var i = 0; i < _menu.Items.Count; i++)
        {
            var item = _menu.Items[i];
            var top = y + 60 + (i * RowHeight);
            if (i == _menu.Index)
            {
                Hud.Rectangle(x + 8, top, PanelWidth - 16, RowHeight - 2, s_chosen);
            }

            var color = item.IsOpen ? Color.White : s_quiet;
            Hud.Text(item.Title, x + 20, top + 7, color);
            Hud.Text(item.Value, x + PanelWidth - 20 - Hud.Measure(item.Value, 2), top + 7, GetValueColor(item.Value));
        }

        Hud.Text(_menu.Items[_menu.Index].Hint, x + 20, y + height - 40, s_quiet);
        Hud.Text($"{AcceptName}: choose{(_menu.Back is null ? "" : $"   {BackName}: back")}", x + 20, y + height + 12, Color.White);
        if (_menu.Title == "How to drive")
        {
            DrawHelp();
        }
        else if (_screen == Screen.Menu && _card is { } card && _menu.Title == card.Title + " ")
        {
            DrawCard(card, x, y + height + 44);
        }
    }

    private static Color GetValueColor(string value)
    {
        return Enum.TryParse<Medal>(value, out var medal) && !char.IsDigit(value[0]) ? GetColor(medal) : value is "Place 1" ? GetColor(Medal.Gold) : s_credits;
    }

    private void DrawCard(Challenge challenge, float x, float y)
    {
        var isRace = challenge.Kind == ChallengeKind.Race;
        var lines = isRace ? challenge.Rivals.Count + 2 : 5;
        Hud.Rectangle(x, y, PanelWidth, 28 + (lines * 24), s_panel * 0.94f);
        Hud.Text($"{challenge.Hint}", x + 20, y + 16, Color.White);
        var row = 1;
        Line($"{(challenge.Laps > 1 ? $"{challenge.Laps} laps, " : "")}{challenge.Route.Length * challenge.Laps / 1000:0.0} km", $"{challenge.Prize} credits", s_quiet, s_credits);
        if (isRace)
        {
            foreach (var rival in challenge.Rivals)
            {
                Line($"{rival.Name}, {rival.Spec.Name}", $"{new CarSetup(rival.Spec, rival.Tuning).Rating}", rival.Paint * 1.5f, Color.White);
            }
        }
        else
        {
            foreach (var medal in new[] { Medal.Gold, Medal.Silver, Medal.Bronze })
            {
                Line($"{medal}", Format(challenge.Times[(int)medal - 1]), GetColor(medal), Color.White);
            }
        }

        _drawing.DrawRoute(challenge.Route, x + PanelWidth + 30, 90, 330);

        void Line(string left, string right, Color color, Color value)
        {
            Hud.Text(left, x + 20, y + 16 + (row * 24), color with { A = 255 });
            Hud.Text(right, x + PanelWidth - 20 - Hud.Measure(right, 2), y + 16 + (row * 24), value);
            row++;
        }
    }

    private void DrawHelp()
    {
        var isPad = Input.HasGamePad;
        var lines = new (string Left, string Right)[]
        {
            (isPad ? "Right trigger" : "Up or W", "Go"), (isPad ? "Left trigger" : "Down or S", "Brake, then drive back"), (isPad ? "Left stick" : "Left, right", "Steer"),
            (isPad ? "A" : "Space", "Hand brake"), (UseName, "Enter a light on the road"), (ResetName, "Put the car back on the road"), (isPad ? "RB" : "C", "Change the view"),
            (MenuName, "Menu and events"), ("Tip 1", "Brake in a straight line, before the corner"), ("Tip 2", "Turn in from the outside, and touch the inside"),
            ("Tip 3", "Push again only when the car points out"), ("Tip 4", "A tyre that brakes has no grip left to turn")
        };
        var width = 760;
        var (x, y) = _screen == Screen.Title ? ((ScreenWidth - width) / 2f, 414f) : (60f, 290f);
        Hud.Rectangle(x, y, width, 24 + (lines.Length * 22), s_panel * 0.94f);
        for (var i = 0; i < lines.Length; i++)
        {
            Hud.Text(lines[i].Left, x + 18, y + 16 + (i * 22), s_credits);
            Hud.Text(lines[i].Right, x + 180, y + 16 + (i * 22), Color.White);
        }
    }

    private void DrawDrive()
    {
        _drawing.DrawSpeed(Player, ScreenWidth - 210, ScreenHeight - 130);
        _drawing.DrawMap(Player, _session, _job, _profile, 24, ScreenHeight - 24 - NightHud.MapSize);
        if (_session is not null)
        {
            DrawSession(_session);
            return;
        }

        if (_job is not null)
        {
            DrawJob(_job);
            return;
        }

        Hud.Text($"{_profile.Credits} credits", ScreenWidth - 24 - Hud.Measure($"{_profile.Credits} credits", 2), 24, s_credits);
        var center = ScreenWidth / 2f;
        foreach (var (kind, position) in Gate.Stands)
        {
            if (Vector2.Distance(_car.Position, position) < Gate.Reach)
            {
                Prompt(GetTitle(kind), GetHint(kind), GetColor(kind));
            }
        }

        if (Vector2.Distance(_car.Position, Gate.Garage) < Gate.Reach)
        {
            Prompt("Garage", "cars, parts and paint", s_garage);
        }
        else if (Gate.All.FirstOrDefault(gate => Vector2.Distance(_car.Position, gate.Position) < Gate.Reach) is { } gate)
        {
            Prompt(gate.Challenges[0].Title, $"{gate.Challenges[0].Hint}", GetColor(gate.Challenges[0]));
        }

        if (_profile.Next is { } next)
        {
            var distance = Vector2.Distance(next.Start, _car.Position);
            var text = $"Next: {next.Title}, {MathF.Round(distance / 10) * 10:0} m";
            Hud.Rectangle(center - 370, 20, 740, 52, s_panel * 0.8f);
            Hud.CenteredText(text, center, 30, GetColor(next));
            Hud.CenteredText($"Follow the green arrows, or press {MenuName} for all the events", center, 52, s_quiet);
        }
        else
        {
            Hud.CenteredText("Every event is won. The city is yours", center, 30, s_credits);
        }

        void Prompt(string title, string text, Color color)
        {
            Hud.Rectangle(center - 280, ScreenHeight - 190, 560, 76, s_panel * 0.92f);
            Hud.CenteredText($"{UseName}: {title}", center, ScreenHeight - 178, color, 3);
            Hud.CenteredText(text, center, ScreenHeight - 142, Color.White);
        }
    }

    private void DrawJob(Job job)
    {
        if (job.Next is not { } stop)
        {
            return;
        }

        var (center, color) = (ScreenWidth / 2f, GetColor(job.Kind));
        var pay = $"{job.Pay} credits";
        Hud.Text(pay, ScreenWidth - 24 - Hud.Measure(pay, 2), 24, s_credits);
        var left = $"{MathF.Round(Vector2.Distance(stop.Position, _car.Position) / 10) * 10:0} m";
        var isAt = Job.IsAtStop(stop, _car);
        Hud.Rectangle(center - 330, 20, 660, 84, s_panel * 0.85f);
        if (job.Kind == JobKind.Delivery)
        {
            Hud.CenteredText($"Parcel {job.Done + 1} of {job.Stops.Count}, {left}", center, 32, color);
            Hud.CenteredText($"{job.TimeLeft:0.0}", center, 58, job.TimeLeft < 8 ? s_hot : Color.White, 4);
        }
        else if (stop.IsPickup)
        {
            Hud.CenteredText($"Pick up {stop.Passenger!.Name}, {left}", center, 34, color, 3);
            Hud.CenteredText($"Passenger {(job.Done / 2) + 1} of {Job.Passengers}", center, 72, s_quiet);
        }
        else
        {
            Hud.CenteredText($"{stop.Passenger!.Name}: \"{stop.Passenger.Words}\"", center, 32, Color.White);
            Hud.CenteredText($"Drive softly, {left}", center - 120, 68, color);
            Hud.Text("Comfort", center + 40, 68, s_quiet);
            Hud.Bar(center + 134, 69, 170, 12, job.Comfort, Color.Lerp(s_hot, s_garage, job.Comfort));
        }

        if (isAt && _car.Speed > 0.6f)
        {
            Hud.CenteredText("Stop here", center, 130, color, 3);
        }
    }

    private void DrawJobResult(Job job)
    {
        var (x, y, center) = ((ScreenWidth - PanelWidth) / 2f, 60f, ScreenWidth / 2f);
        Hud.Rectangle(x, y, PanelWidth, 214, s_panel * 0.94f);
        Hud.CenteredText(GetTitle(job.Kind), center, y + 18, s_quiet);
        Hud.CenteredText(job.Done == job.Stops.Count ? "Good work!" : "End of the work", center, y + 52, GetColor(job.Kind), 4);
        var done = job.Kind == JobKind.Taxi ? $"{job.Done / 2} of {Job.Passengers} passengers" : $"{job.Done} of {job.Stops.Count} parcels";
        Hud.CenteredText(done, center, y + 104, Color.White);
        Hud.CenteredText(_isBestJob ? "Your best evening" : $"Your best: {_profile.Jobs.GetValueOrDefault(job.Kind)}", center, y + 132, s_quiet);
        Hud.CenteredText($"+{job.Pay} credits", center, y + 168, s_credits, 3);
        DrawMenu(x, y + 230);
    }

    private void DrawSession(Session session)
    {
        var challenge = session.Challenge;
        var center = ScreenWidth / 2f;
        Hud.Rectangle(24, 20, 250, challenge.Rivals.Count > 0 ? 62 + (session.Racers.Count * 22) : 132, s_panel * 0.8f);
        Hud.Text(Format(session.Time), 40, 34, Color.White, 3);
        if (challenge.Rivals.Count > 0)
        {
            var lap = $"Lap {session.Lap}/{challenge.Laps}";
            Hud.Text(lap, 258 - Hud.Measure(lap, 2), 38, s_quiet);
            var ranking = session.GetRanking();
            for (var i = 0; i < ranking.Count; i++)
            {
                var racer = ranking[i];
                Hud.Rectangle(40, 70 + (i * 22), 12, 12, racer.Paint);
                Hud.Text($"{i + 1}  {racer.Name}", 62, 69 + (i * 22), racer == session.Player ? s_credits : Color.White);
            }
        }
        else
        {
            foreach (var medal in new[] { Medal.Gold, Medal.Silver, Medal.Bronze })
            {
                var time = challenge.Times[(int)medal - 1];
                // turns grey when the medal is out of reach
                var color = session.Time <= time ? GetColor(medal) : new Color(96, 102, 120);
                Hud.Text($"{medal}", 40, 68 + ((3 - (int)medal) * 24), color);
                Hud.Text(Format(time), 258 - Hud.Measure(Format(time), 2), 68 + ((3 - (int)medal) * 24), color);
            }
        }

        if (session.State == SessionState.Countdown)
        {
            Hud.Rectangle(center - 280, 150, 560, 110, s_panel * 0.85f);
            Hud.CenteredText($"{MathF.Ceiling(session.Wait):0}", center, 166, Color.White, 6);
            Hud.CenteredText(challenge.Hint, center, 230, s_quiet);
        }
        else if (session.State == SessionState.Finished)
        {
            Hud.CenteredText("Finish", center, 170, Color.White, 6);
        }
        else if (session.State == SessionState.Failed)
        {
            Hud.CenteredText(session.Failure ?? "", center, 180, Color.White, 3);
        }
        else if (challenge.StopLength > 0)
        {
            var left = MathF.Max(0, ((session.Goal - session.Player.Progress) * Route.Spacing) - challenge.StopLength);
            Hud.CenteredText(left > 0 ? $"Box in {left:0} m" : "Stop here", center, 40, left > 0 ? Color.White : s_garage, 3);
        }
        else if (Vector2.Dot(Player.Forward, challenge.Route.GetAnyForward((int)session.Player.Progress)) < -0.4f && Player.Speed > 3)
        {
            Hud.CenteredText("Wrong way", center, 150, s_hot, 4);
            Hud.CenteredText($"{ResetName}: turn the car around", center, 195, Color.White);
        }
    }

    private void DrawResult()
    {
        if (_job is not null)
        {
            DrawJobResult(_job);
            return;
        }

        var session = _session!;
        var (x, y) = ((ScreenWidth - PanelWidth) / 2f, 60f);
        Hud.Rectangle(x, y, PanelWidth, 214, s_panel * 0.94f);
        var isRace = session.Challenge.Kind == ChallengeKind.Race;
        var isDone = session.State == SessionState.Finished;
        var (title, color) = !isDone ? ("Missed", s_quiet)
            : isRace ? (session.Rank == 1 ? "You win!" : $"Place {session.Rank}", GetColor((Medal)Math.Max(0, 4 - session.Rank)))
            : session.Medal == Medal.None ? ("No medal yet", s_quiet) : ($"{session.Medal} medal", GetColor(session.Medal));
        var center = ScreenWidth / 2f;
        Hud.CenteredText(session.Challenge.Title, center, y + 18, s_quiet);
        Hud.CenteredText(title, center, y + 48, color, 5);
        if (isDone)
        {
            var time = session.Player.FinishTime!.Value;
            Hud.CenteredText(Format(time), center, y + 100, Color.White, 3);
            var next = isRace || session.Medal == Medal.Gold ? null : $"{session.Medal + 1}: {Format(session.Challenge.Times[(int)session.Medal])}";
            var best = isRace ? $"Best lap {Format(session.Player.BestLap)}" : _oldTime is null || time < _oldTime ? "Your best time" : $"Your best: {Format(_oldTime.Value)}";
            Hud.CenteredText(next is null ? best : $"{best}   {next}", center, y + 134, s_quiet);
            Hud.CenteredText(_reward > 0 ? $"+{_reward} credits" : "No new credits", center, y + 168, s_credits, 3);
        }
        else
        {
            Hud.CenteredText(session.Failure ?? "", center, y + 110, Color.White);
        }

        DrawMenu(x, y + 230);
    }

    private void DrawGarage()
    {
        DrawMenu(40, 90);
        Hud.Text($"{_profile.Credits} credits", 40, 40, s_credits, 3);
        var isOwned = _offer is null || _profile.Cars.Any(car => car.Name == _offer.Name);
        var spec = _offer ?? CarSpec.Find(_profile.Car.Name);
        var tuning = _profile.Cars.Find(car => car.Name == spec.Name)?.Tuning ?? new Tuning();
        var setup = new CarSetup(spec, tuning);
        var after = _preview is null ? setup : new CarSetup(spec, _preview);
        var y = ScreenHeight - 226;
        Hud.Rectangle(ScreenWidth - 620, y, 580, 196, s_panel * 0.94f);
        Hud.Text(spec.Name, ScreenWidth - 600, y + 14, Color.White, 3);
        var wheels = spec.Drive switch { NightShift.Drive.Front => "front", NightShift.Drive.Rear => "rear", _ => "all" };
        var drive = $"{(isOwned ? "" : "For sale, ")}{wheels} wheels push";
        Hud.Text(drive, ScreenWidth - 60 - Hud.Measure(drive, 2), y + 20, s_quiet);
        Stat(0, "Power", setup.Power / 1000 * 1.36f, after.Power / 1000 * 1.36f, 440, "hp");
        Stat(1, "Grip", setup.Grip, after.Grip, 1.45f, "g", "0.00");
        Stat(2, "Brakes", setup.BrakeForce, after.BrakeForce, 1.45f, "g", "0.00");
        Stat(3, "Weight", setup.Mass, after.Mass, 1700, "kg");
        Stat(4, "Top speed", setup.TopSpeed * 3.6f, after.TopSpeed * 3.6f, 340, "km/h");
        Stat(5, "Rating", setup.Rating, after.Rating, 680, "");

        void Stat(int row, string name, float value, float next, float best, string unit, string format = "0")
        {
            var (x, top) = (ScreenWidth - 600, y + 52 + (row * 23));
            Hud.Text(name, x, top, s_quiet);
            var (low, high) = (MathF.Min(value, next), MathF.Max(value, next));
            Hud.Rectangle(x + 130, top + 1, 230, 12, new Color(44, 52, 76));
            Hud.Rectangle(x + 130, top + 1, 230 * MathF.Min(1, high / best), 12, s_garage);
            Hud.Rectangle(x + 130, top + 1, 230 * MathF.Min(1, low / best), 12, s_calm);
            var text = MathF.Abs(value - next) < 0.005f ? value.ToString(format) : $"{value.ToString(format)} > {next.ToString(format)}";
            Hud.Text($"{text} {unit}", x + 376, top, MathF.Abs(value - next) < 0.005f ? Color.White : s_garage);
        }
    }
}
