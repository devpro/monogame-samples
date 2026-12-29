using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace CarRace;

public sealed class CarRaceGame : SampleGame
{
    // leaves smoke and marks at a fixed pace, so that a fast screen does not get more of them
    private const float TrailInterval = 1 / 60f;
    private const int MaxMarks = 600;
    private const float SceneryScale = 1.2f;
    private const float SceneryRadius = 9 * SceneryScale;
    private const float CarScale = 1.35f;
    private const float WheelRadius = 0.3f * CarScale;

    private static readonly Vector3 s_sunWay = new(-0.55f, -0.85f, -0.5f);

    private readonly bool _isSilent;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly List<(string Model, Matrix World)> _scenery = [];
    private readonly List<Smoke> _smoke = [];
    private readonly Queue<(Vector3 A, Vector3 B, Vector3 C, Vector3 D)> _marks = [];
    private readonly Dictionary<Car, float> _wheelTurns = [];
    private ModelRenderer _renderer = null!;
    private CarSounds? _sounds;
    private Race _race;
    private Vector3 _camera;
    private float _trailTime;

    public CarRaceGame(SampleOptions options)
        : base("Car race", options)
    {
        Background = new Color(150, 200, 235);
        Input.Map(Buttons.A, Keys.Up);
        Input.Map(Buttons.B, Keys.Down);
        _isSilent = options.IsScripted;
        _race = new Race(Random);
        PlaceScenery();
        _camera = GetCameraTarget();
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        var folder = Path.Combine(AppContext.BaseDirectory, "Assets");
        foreach (var path in Directory.GetFiles(folder, "*.glb"))
        {
            _models[Path.GetFileNameWithoutExtension(path)] = GltfModel.Load(path);
        }

        _sounds = _isSilent ? null : new CarSounds(Path.Combine(folder, "Sounds"));
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        if (_race.IsFinished && Input.IsPressed(Keys.Enter))
        {
            _race = new Race(Random);
            _marks.Clear();
            _wheelTurns.Clear();
            _camera = GetCameraTarget();
        }

        var throttle = Input.RightTrigger - Input.LeftTrigger + (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0) - (Input.IsDown(Keys.Down, Keys.S, Keys.Space) ? 1 : 0);
        var steering = Input.Stick.X + (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0);
        _race.Update(new Controls(throttle, steering), elapsed);
        _sounds?.Update(_race.Player.Car, throttle, _race.PlayerImpact, elapsed);
        UpdateEffects(elapsed);
        _camera = Vector3.Lerp(_camera, GetCameraTarget(), 1 - MathF.Exp(-9 * elapsed));
    }

    protected override Sun? GetSun()
    {
        var car = _race.Player.Car;
        return new Sun(s_sunWay, ToWorld(car.Position + (car.Forward * 32)), 62, 0.42f);
    }

    protected override void DrawWorld()
    {
        var car = _race.Player.Car;
        var view = Matrix.CreateLookAt(_camera, ToWorld(car.Position + (car.Forward * 6), 1.5f), Vector3.Up);
        var projection = CreateProjection(65, 0.5f, 500);
        Stage.DrawSky(new Sky(Background, new Color(92, 148, 208))
        {
            Light = new Color(120, 104, 74),
            SunWay = -s_sunWay,
            CloudColor = new Color(226, 232, 238),
            Clouds = 0.5f,
            Time = _race.Time
        }, view, projection);
        Shapes.Begin(view, projection, Background, 120, 420);
        // makes the grass and the asphalt uneven, because large plain colors look empty on a fine screen
        Shapes.Grain = 0.2f;
        DrawGround();
        DrawRoad();
        foreach (var (a, b, c, d) in _marks)
        {
            Shapes.Quad(a, b, c, d, new Color(48, 48, 52));
        }

        Shapes.End();
        Shapes.Grain = 0;

        _renderer.Begin(view, projection);
        _renderer.SetFog(Background, 120, 420);
        _renderer.SetLight(new Vector3(0.62f, 0.64f, 0.7f), new Vector3(0.6f, 0.56f, 0.48f), s_sunWay);
        _renderer.Shine = 0.12f;
        // skips the scenery out of sight, which is most of it and would take most of the time
        var frustum = Stage.GetFrustum(view, projection);
        foreach (var (model, world) in _scenery)
        {
            if (!frustum.Intersects(new BoundingSphere(world.Translation, SceneryRadius)))
            {
                continue;
            }

            _renderer.Draw(_models[model], _models[model].RestMatrices, world);
        }

        foreach (var racer in _race.Racers)
        {
            DrawCar(racer);
        }

        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        foreach (var racer in _race.Racers)
        {
            Shapes.Disc(ToWorld(racer.Car.Position, 0.08f), 2.6f, Color.Black * (0.55f * Stage.SpotShare), Color.Transparent);
        }

        var camera = Matrix.Invert(view);
        var (right, up) = (camera.Right, camera.Up);
        foreach (var smoke in _smoke)
        {
            var color = smoke.Color * (smoke.Life * 0.5f);
            var size = 1.7f - smoke.Life;
            Shapes.Disc(smoke.Position, right * size, up * size, color, Color.Transparent);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    protected override void DrawHud()
    {
        var player = _race.Player;
        Hud.Text($"Lap {Math.Min(player.Counter.Laps + 1, Race.Laps)}/{Race.Laps}", 20, 20, Color.White, 4);
        Hud.Text($"Position {_race.PlayerRank}/{_race.Racers.Count}", 20, 62, Color.Gold, 3);
        Hud.Text($"Time {FormatTime(player.LapTime)}", 20, 98, Color.White);
        Hud.Text($"Best {(player.BestLap is { } best ? FormatTime(best) : "-")}", 20, 122, Color.White);

        var speed = $"{Math.Abs(player.Car.Speed) * 4:0} km/h";
        Hud.Text(speed, ScreenWidth - Hud.Measure(speed, 4) - 24, ScreenHeight - 56, Color.White, 4);
        Hud.Text(Input.HasGamePad
            ? "Right trigger: accelerate   Left trigger: brake   Left stick: steer   Back: quit"
            : "Up: accelerate   Down: brake   Left, right: steer   Esc: quit", 20, ScreenHeight - 28, Color.White);
        DrawMap();

        if (_race.IsFinished)
        {
            Hud.Banner($"Position {_race.PlayerRank}", $"Best lap {FormatTime(player.BestLap ?? 0)}. Press {StartName} to race again", Color.Gold);
        }
        else if (_race.Countdown > 0)
        {
            Hud.CenteredText($"{MathF.Ceiling(_race.Countdown):0}", ScreenWidth / 2f, 180, Color.Orange, 14);
        }
        else if (_race.Time < 1)
        {
            Hud.CenteredText("Go!", ScreenWidth / 2f, 180, Color.LimeGreen, 14);
        }
    }

    private static Vector3 ToWorld(Vector2 position, float height = 0)
    {
        return new Vector3(position.X, height, position.Y);
    }

    private static string FormatTime(float seconds)
    {
        return $"{(int)seconds / 60}:{seconds % 60:00.00}";
    }

    private Vector3 GetCameraTarget()
    {
        var car = _race.Player.Car;
        return ToWorld(car.Position - (car.Forward * 11), 5);
    }

    /// <summary>
    /// Fills the land with square pieces of scenery, except where they would touch the road.
    /// </summary>
    private void PlaceScenery()
    {
        const float size = 10 * SceneryScale;
        const float clearance = Track.HalfWidth + (size * 0.75f);
        for (var x = -17; x <= 16; x++)
        {
            for (var z = -15; z <= 15; z++)
            {
                var position = new Vector2(x, z) * size;
                if (_race.Track.GetDistance(position) < clearance)
                {
                    continue;
                }

                var isNear = _race.Track.GetDistance(position) < clearance + size;
                var roll = Random.Next(10);
                var model = isNear && roll < 2 ? "decoration-tents" : roll < 7 ? "decoration-forest" : "decoration-empty";
                var turn = Matrix.CreateRotationY(Random.Next(4) * MathHelper.PiOver2);
                _scenery.Add((model, Matrix.CreateScale(SceneryScale) * turn * Matrix.CreateTranslation(ToWorld(position, -0.28f))));
            }
        }
    }

    /// <summary>
    /// Turns the wheels, moves the smoke, and leaves new smoke and marks behind the cars that slide.
    /// </summary>
    private void UpdateEffects(float elapsed)
    {
        for (var i = _smoke.Count - 1; i >= 0; i--)
        {
            var smoke = _smoke[i];
            _smoke[i] = smoke with { Position = smoke.Position + (Vector3.Up * elapsed), Life = smoke.Life - (elapsed * 1.6f) };
            if (_smoke[i].Life <= 0)
            {
                _smoke.RemoveAt(i);
            }
        }

        foreach (var car in _race.Racers.Select(racer => racer.Car))
        {
            _wheelTurns[car] = _wheelTurns.GetValueOrDefault(car) + (car.Speed * elapsed / WheelRadius);
        }

        _trailTime += elapsed;
        // accepts a step that is short by a rounding error
        if (_trailTime > TrailInterval * 0.99f)
        {
            LeaveTrails(_trailTime);
            _trailTime = 0;
        }
    }

    private void LeaveTrails(float elapsed)
    {
        foreach (var car in _race.Racers.Select(racer => racer.Car))
        {
            var isOnRoad = _race.Track.GetDistance(car.Position) < Track.HalfWidth;
            if (car.Slide < 5 && (isOnRoad || car.Velocity.Length() < 6))
            {
                continue;
            }

            foreach (var side in (float[])[-1, 1])
            {
                var wheel = car.Position - (car.Forward * 1.1f) + (car.Right * side * 0.85f);
                if (Random.Next(3) == 0)
                {
                    _smoke.Add(new Smoke(ToWorld(wheel, 0.4f), 1, isOnRoad ? Color.White : new Color(150, 120, 80)));
                }

                if (isOnRoad)
                {
                    var before = wheel - (car.Velocity * elapsed);
                    var half = car.Right * 0.16f;
                    _marks.Enqueue((ToWorld(before - half, 0.03f), ToWorld(before + half, 0.03f), ToWorld(wheel + half, 0.03f), ToWorld(wheel - half, 0.03f)));
                }
            }
        }

        while (_marks.Count > MaxMarks)
        {
            _marks.Dequeue();
        }
    }

    private void DrawGround()
    {
        // uses small squares, because the fog is computed at each corner and a large square would be all fog
        const int size = 25;
        for (var x = -500; x < 500; x += size)
        {
            for (var z = -500; z < 500; z += size)
            {
                var color = (x + z) / size % 2 == 0 ? new Color(55, 142, 105) : new Color(53, 138, 102);
                Shapes.Quad(new Vector3(x, -0.3f, z), new Vector3(x + size, -0.3f, z), new Vector3(x + size, -0.3f, z + size),
                    new Vector3(x, -0.3f, z + size), color);
            }
        }
    }

    private void DrawRoad()
    {
        var track = _race.Track;
        for (var i = 0; i < track.Count; i++)
        {
            var isEven = i / 2 % 2 == 0;
            DrawStrip(i, -Track.HalfWidth, Track.HalfWidth, 0, isEven ? new Color(72, 72, 78) : new Color(68, 68, 74));
            var curb = isEven ? Color.White : Color.Firebrick;
            DrawStrip(i, -Track.HalfWidth - 0.8f, -Track.HalfWidth, 0.05f, curb);
            DrawStrip(i, Track.HalfWidth, Track.HalfWidth + 0.8f, 0.05f, curb);
            if (i % 4 == 0)
            {
                DrawStrip(i, -0.15f, 0.15f, 0.06f, Color.White);
            }
        }

        DrawFinishLine();
    }

    private void DrawStrip(int index, float left, float right, float height, Color color)
    {
        var track = _race.Track;
        var (from, to) = (track[index], track[index + 1]);
        var (fromRight, toRight) = (track.GetRight(index), track.GetRight(index + 1));
        Shapes.Quad(
            ToWorld(from + (fromRight * left), height), ToWorld(from + (fromRight * right), height),
            ToWorld(to + (toRight * right), height), ToWorld(to + (toRight * left), height), color);
    }

    private void DrawFinishLine()
    {
        var track = _race.Track;
        var yaw = Car.GetHeading(track.GetDirection(0));
        var right = track.GetRight(0);
        for (var i = 0; i < 14; i++)
        {
            var position = track[0] + (right * (i - 6.5f));
            var color = i % 2 == 0 ? Color.White : Color.Black;
            Shapes.Box(ToWorld(position, 0.04f), new Vector3(1, 0.08f, 1.4f), color, yaw);
            Shapes.Box(ToWorld(position, 7), new Vector3(1, 1, 0.3f), color, yaw);
        }

        foreach (var side in (float[])[-1, 1])
        {
            Shapes.Box(ToWorld(track[0] + (right * side * (Track.HalfWidth + 0.5f)), 3.75f), new Vector3(0.4f, 7.5f, 0.4f), Color.Gray, yaw);
        }
    }

    private void DrawCar(Racer racer)
    {
        var car = racer.Car;
        var color = racer == _race.Player ? "red" : racer.Name.ToLowerInvariant();
        var model = _models[$"vehicle-truck-{color}"];
        var nodes = (Matrix[])model.RestMatrices.Clone();
        for (var i = 0; i < nodes.Length; i++)
        {
            var name = model.Nodes[i].Name;
            if (name.StartsWith("wheel", StringComparison.Ordinal))
            {
                var steering = name.Contains("front") ? -car.Steering * 0.45f : 0;
                nodes[i] = Matrix.CreateRotationX(_wheelTurns.GetValueOrDefault(car)) * Matrix.CreateRotationY(steering) * nodes[i];
            }
            else if (name == "body")
            {
                // leans in the corners, which shows the speed
                nodes[i] = Matrix.CreateRotationZ(-car.Steering * car.Speed * 0.003f) * nodes[i];
            }
        }

        // turns the model around, because it looks at +Z and a car at -Z
        var world = Matrix.CreateScale(CarScale) * Matrix.CreateRotationY(car.Heading + MathHelper.Pi)
            * Matrix.CreateTranslation(ToWorld(car.Position));
        _renderer.Draw(model, nodes, world);
    }

    private void DrawMap()
    {
        var origin = new Vector2(ScreenWidth - 130, 120);
        for (var i = 0; i < _race.Track.Count; i++)
        {
            var point = origin + (_race.Track[i] * 0.95f);
            Hud.Rectangle(point.X - 2, point.Y - 2, 5, 5, Color.Black * 0.6f);
        }

        foreach (var racer in _race.Racers.Reverse())
        {
            var point = origin + (racer.Car.Position * 0.95f);
            Hud.Rectangle(point.X - 4, point.Y - 4, 9, 9, racer.Car.Color);
        }
    }

    private readonly record struct Smoke(Vector3 Position, float Life, Color Color);
}
