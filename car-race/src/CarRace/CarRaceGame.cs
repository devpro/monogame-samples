using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace CarRace;

public sealed class CarRaceGame : SampleGame
{
    private readonly List<(Vector3 Position, float Size)> _trees = [];
    private Race _race;
    private Vector3 _camera;

    public CarRaceGame(SampleOptions options)
        : base("Car race", options)
    {
        Background = new Color(150, 200, 235);
        _race = new Race(Random);
        PlantTrees();
        _camera = GetCameraTarget();
    }

    protected override void Step(float elapsed)
    {
        if (_race.IsFinished && Input.IsPressed(Keys.Enter))
        {
            _race = new Race(Random);
            _camera = GetCameraTarget();
        }

        var throttle = (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0) - (Input.IsDown(Keys.Down, Keys.S, Keys.Space) ? 1 : 0);
        var steering = (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0);
        _race.Update(new Controls(throttle, steering), elapsed);
        _camera = Vector3.Lerp(_camera, GetCameraTarget(), 1 - MathF.Exp(-9 * elapsed));
    }

    protected override void DrawWorld()
    {
        var car = _race.Player.Car;
        var view = Matrix.CreateLookAt(_camera, ToWorld(car.Position + (car.Forward * 6), 1.5f), Vector3.Up);
        Shapes.Begin(view, CreateProjection(65, 0.5f, 500), Background, 120, 420);
        DrawGround();
        DrawRoad();
        foreach (var (position, size) in _trees)
        {
            Shapes.Box(position + new Vector3(0, size * 0.2f, 0), new Vector3(0.6f, size * 0.6f, 0.6f), Color.SaddleBrown);
            Shapes.Pyramid(position + new Vector3(0, size * 0.4f, 0), new Vector3(size * 0.7f, size, size * 0.7f), Color.ForestGreen);
        }

        foreach (var racer in _race.Racers)
        {
            DrawCar(racer.Car);
        }

        Shapes.End();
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
        Hud.Text("Up: accelerate   Down: brake   Left, right: steer   Esc: quit", 20, ScreenHeight - 28, Color.White);
        DrawMap();

        if (_race.IsFinished)
        {
            Hud.Banner($"Position {_race.PlayerRank}", $"Best lap {FormatTime(player.BestLap ?? 0)}. Press Enter to race again", Color.Gold);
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

    private void PlantTrees()
    {
        while (_trees.Count < 220)
        {
            var position = new Vector2((Random.NextSingle() * 340) - 180, (Random.NextSingle() * 300) - 150);
            if (_race.Track.GetDistance(position) > Track.HalfWidth + 6)
            {
                _trees.Add((ToWorld(position), 5 + (Random.NextSingle() * 6)));
            }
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
                var color = (x + z) / size % 2 == 0 ? new Color(86, 150, 70) : new Color(82, 144, 67);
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

    private void DrawCar(Car car)
    {
        // leans in the corners, which shows the speed
        var world = Matrix.CreateRotationZ(car.Steering * car.Speed * 0.0025f)
            * Matrix.CreateRotationY(car.Heading) * Matrix.CreateTranslation(ToWorld(car.Position));
        DrawPart(world, new Vector3(0, 0.65f, 0), new Vector3(1.8f, 0.5f, 3.8f), car.Color);
        DrawPart(world, new Vector3(0, 1.1f, 0.3f), new Vector3(1.4f, 0.5f, 1.7f), new Color(40, 50, 65));
        DrawPart(world, new Vector3(0, 1.4f, 0.3f), new Vector3(1.4f, 0.1f, 1.6f), car.Color);
        DrawPart(world, new Vector3(0, 1.15f, 1.75f), new Vector3(1.8f, 0.08f, 0.4f), car.Color);
        foreach (var side in (float[])[-1, 1])
        {
            DrawPart(world, new Vector3(side * 0.6f, 0.7f, 1.92f), new Vector3(0.4f, 0.18f, 0.05f), Color.Red);
            DrawPart(world, new Vector3(side * 0.6f, 0.7f, -1.92f), new Vector3(0.4f, 0.18f, 0.05f), Color.LightYellow);
            DrawPart(world, new Vector3(side * 0.9f, 0.38f, 1.2f), new Vector3(0.35f, 0.76f, 0.76f), new Color(25, 25, 25));
            var wheel = Matrix.CreateRotationY(-car.Steering * 0.4f) * Matrix.CreateTranslation(side * 0.9f, 0.38f, -1.2f) * world;
            Shapes.Box(wheel, new Vector3(0.35f, 0.76f, 0.76f), new Color(25, 25, 25));
        }
    }

    private void DrawPart(Matrix world, Vector3 offset, Vector3 size, Color color)
    {
        Shapes.Box(Matrix.CreateTranslation(offset) * world, size, color);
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
}
