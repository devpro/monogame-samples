using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace WindyCity;

/// <summary>
/// Shows the large map, and leads the car to the target that the player sets on it.
/// </summary>
public sealed partial class WindyCityGame
{
    private const int MapTop = 58;
    private const int MapFoot = 44;

    // is how near the cross must be to a sight or a start to take it, in units of the screen
    private const float SnapReach = 13;

    // are the widths of a pixel of the large maps, in meters
    private static readonly float[] s_mapScales = [5, 2.5f, 1.25f];

    private static readonly Color s_way = new(104, 214, 178);

    private readonly MapCursor _cursor = new(CityBuilder.Border.Low, CityBuilder.Border.High);
    private MapPicture[] _maps = [];
    private Guide _guide = null!;
    private Point _lastMouse;
    private float _arrival;
    private bool _isMapOpen;

    private Vector2 MapSize => new(ScreenWidth, ScreenHeight - MapTop - MapFoot);

    private void PaintMaps()
    {
        var (low, high) = CityBuilder.Border;
        var painted = s_mapScales.AsParallel().AsOrdered().Select(scale =>
        {
            var (width, height) = ((int)((high.X - low.X) / scale), (int)((high.Y - low.Y) / scale));
            return (Pixels: MapPainter.Paint(_map, low, scale, width, height), Width: width, Height: height, Scale: scale);
        }).ToArray();
        _maps = [.. painted.Select(map =>
        {
            var image = new Texture2D(GraphicsDevice, map.Width, map.Height);
            image.SetData(map.Pixels);
            return new MapPicture(image, low, map.Scale);
        })];
    }

    private void OpenMap()
    {
        (_isMapOpen, _lastMouse, IsMouseVisible) = (true, Input.MousePosition, true);
        _cursor.Open(_guide.Target ?? _car.Position, MapSize);
    }

    private void CloseMap()
    {
        (_isMapOpen, IsMouseVisible) = (false, false);
    }

    private void StepMap(float elapsed)
    {
        if (Input.IsPressed(Keys.M, Keys.Escape, Keys.Back))
        {
            CloseMap();
            return;
        }

        if (Input.IsPressed(Keys.C))
        {
            _cursor.Zoom(1, MapSize);
        }

        if (Input.WheelMove != 0)
        {
            _cursor.Turn(MathF.Sign(Input.WheelMove), MapSize);
        }

        var way = new Vector2(
            (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0), (Input.IsDown(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0));
        // bends the stick, so that small moves are precise
        way += Input.Stick * new Vector2(1, -1) * Input.Stick.Length();
        if (way != Vector2.Zero)
        {
            _cursor.Move(way.LengthSquared() > 1 ? Vector2.Normalize(way) : way, MapSize, elapsed);
        }

        if (Input.MousePosition != _lastMouse)
        {
            _lastMouse = Input.MousePosition;
            _cursor.Point((_lastMouse.ToVector2() / Hud.Scale) - new Vector2(0, MapTop), MapSize);
        }

        if (_mode != Mode.Free)
        {
            return;
        }

        if (Input.IsPressed(Keys.L) || Input.IsRightClicked)
        {
            _guide.Clear();
        }
        else if (Input.IsPressed(Keys.Enter, Keys.Space) || Input.IsClicked)
        {
            var (place, name) = FindMark();
            _guide.Set(place, name, _car.Position, _car.Heading);
        }
    }

    /// <summary>
    /// Finds the sight or the start of a race under the cross, or the street there.
    /// </summary>
    private (Vector2 Place, string? Name) FindMark()
    {
        var marks = _tour.Sights.Select(sight => (sight.Place, (string?)sight.Name)).Concat(Track.All.Select(track => (track.Start, (string?)$"Start of {track.Name}")));
        var near = marks.MinBy(mark => Vector2.DistanceSquared(mark.Item1, _cursor.Place));
        return Vector2.Distance(near.Item1, _cursor.Place) < SnapReach * _cursor.Scale ? near : (_cursor.Place, _streets.FindName(_guide.FindRoad(_cursor.Place)));
    }

    private void StepGuide(float elapsed)
    {
        _arrival -= elapsed;
        if (_guide.Update(_car.Position, _car.Heading, elapsed))
        {
            _arrival = 4;
        }
    }

    /// <summary>
    /// Shows the way as arrows on the road, as far as a driver looks.
    /// </summary>
    private void DrawWay()
    {
        const int count = 20;
        const float step = 7;
        if (_guide.Route is not { } route)
        {
            return;
        }

        // fixes the arrows on the road, or they would run along with the car
        var first = MathF.Ceiling((_guide.Along + 8) / step);
        for (var i = 0; i < count; i++)
        {
            var along = (first + i) * step;
            if (along > route.Length - 2)
            {
                return;
            }

            var place = route.GetPlace(along);
            var way = route.GetPlace(along + 2) - route.GetPlace(along - 2);
            if (way.LengthSquared() < 0.01f)
            {
                continue;
            }

            var forward = Vector2.Normalize(way);
            var side = new Vector2(-forward.Y, forward.X) * 1.1f;
            var color = s_way * (0.8f * MathF.Min(1, (count - i) / 7f) * (_weather.IsNight ? 0.6f : 1));
            foreach (var half in new[] { side, -side })
            {
                Shapes.Quad(
                    MeshBuilder.At(place + (forward * 2.4f), 0.05f), MeshBuilder.At(place + half, 0.05f), MeshBuilder.At(place + half - (forward * 1.7f), 0.05f), MeshBuilder.At(place + (forward * 0.7f), 0.05f), color);
            }
        }
    }

    /// <summary>
    /// Says how far the target is, and where the next corner goes.
    /// </summary>
    private void DrawGuide(int width)
    {
        if (_arrival > 0)
        {
            DrawNote(width / 2f, 120, "You are there", 3);
        }

        if (_guide.Route is not { } route)
        {
            return;
        }

        var turn = route.FindTurn(_guide.Along);
        Hud.Rectangle(24, 116, 330, turn?.Street is null ? 84 : 108, s_back * 0.8f);
        Hud.Text(Fit(_guide.Name ?? "Target", 302), 38, 128, s_way, 2);
        Hud.Text($"{GetDistance(_guide.Left)} to go", 38, 152, Color.White, 2);
        Hud.Text(
            turn is { } corner ? $"{GetDistance(corner.Distance)}: {(MathF.Abs(corner.Turn) > 2.5f ? "turn around" : corner.Turn > 0 ? "right" : "left")}" : "Straight on", 38, 176, Color.White, 2);
        if (turn?.Street is { } street)
        {
            Hud.Text(Fit(street, 302), 38, 200, Color.White, 2);
        }

        static string GetDistance(float meters)
        {
            return meters >= 1000 ? $"{meters / 1000:0.0} km" : $"{MathF.Round(meters / 10) * 10:0} m";
        }

        static string Fit(string text, float room)
        {
            // cuts a long name, which would leave the panel
            while (Hud.Measure(text, 2) > room)
            {
                text = text[..^1];
            }

            return text;
        }
    }

    private void DrawLargeMap(int width, int height)
    {
        var size = MapSize;
        Hud.Rectangle(0, 0, width, height, new Color(22, 26, 34));
        // takes the picture whose pixels are nearest to those of the screen
        var pixel = _cursor.Scale / Hud.Scale;
        var picture = _maps.MinBy(map => MathF.Abs(MathF.Log2(map.Scale / pixel)))!;
        var (low, high) = (picture.GetPlace(_cursor.GetPlace(Vector2.Zero, size)), picture.GetPlace(_cursor.GetPlace(size, size)));
        var (from, to) = (Vector2.Clamp(low, Vector2.Zero, new(picture.Image.Width, picture.Image.Height)).ToPoint(), Vector2.Clamp(high, Vector2.Zero, new(picture.Image.Width, picture.Image.Height)).ToPoint());
        var corner = GetSpot(picture.Low + (from.ToVector2() * picture.Scale));
        var units = picture.Scale / _cursor.Scale;
        Hud.Picture(picture.Image, new Rectangle(from, to - from), corner.X, corner.Y, units);

        if (_mode == Mode.Free)
        {
            DrawRoute(4);
        }
        else
        {
            for (var i = 0; i < _circuit.Count; i++)
            {
                Dot(_circuit.GetCenter(i), 3, new Color(236, 200, 120));
            }
        }

        foreach (var track in _mode == Mode.Free ? Track.All : [Track.All[_built]])
        {
            var spot = GetSpot(track.Start);
            if (IsSeen(spot))
            {
                DrawFlag(spot);
            }
        }

        if (_mode == Mode.Free)
        {
            var next = _tour.FindNext(_car.Position);
            foreach (var sight in _tour.Sights)
            {
                Mark(sight.Place, sight == next ? 9 : 7, _tour.IsFound(sight) ? new Color(112, 122, 140) : new Color(120, 196, 226));
            }

            if (_guide.Target is { } target)
            {
                Mark(target, 11, s_way);
            }
        }

        foreach (var rival in _race?.Racers.Skip(1) ?? [])
        {
            Mark(rival.Car.Position, 7, new Color(120, 196, 226));
        }

        DrawCar();
        DrawCross();
        var isPad = Input.Device == InputDevice.GamePad;
        Hud.Rectangle(0, 0, width, MapTop, new Color(22, 26, 34));
        Hud.Text("Map", 24, 16, Color.White, 4);
        var (_, name) = FindMark();
        Hud.CenteredText(name ?? "", width / 2f, 22, new Color(236, 200, 120), 2);
        if (_guide.Route is { } route)
        {
            var text = $"Target: {_guide.Left / 1000:0.0} km";
            Hud.Text(text, width - 24 - Hud.Measure(text, 2), 22, s_way, 2);
        }

        Hud.Rectangle(0, height - MapFoot, width, MapFoot, new Color(22, 26, 34));
        var help = _mode == Mode.Free ? isPad ? "A: set the target   X: remove it   " : "Enter or click: set the target   L: remove it   " : "";
        Hud.CenteredText(
            isPad ? $"Stick: move   {help}RB: zoom   Back: close" : $"Arrows or mouse: move   {help}C or wheel: zoom   M: close", width / 2f, height - 36, Color.White, 1);
        Hud.CenteredText(
            // tells again what is known about a place that was found
            _mode == Mode.Free && _tour.Sights.FirstOrDefault(sight => sight.Name == name && _tour.IsFound(sight)) is { } known ? known.Fact
            : _mode == Mode.Free ? "Blue: a sight   Checkered: start of a race   Green: the way to the target" : "The race waits. A target is for the free drive", width / 2f, height - 20, new Color(176, 206, 222), 1);

        Vector2 GetSpot(Vector2 place)
        {
            return _cursor.GetSpot(place, size) + new Vector2(0, MapTop);
        }

        bool IsSeen(Vector2 spot)
        {
            return spot.X > 4 && spot.X < width - 4 && spot.Y > MapTop + 4 && spot.Y < height - MapFoot - 4;
        }

        void Dot(Vector2 place, float dot, Color color)
        {
            var spot = GetSpot(place);
            if (IsSeen(spot))
            {
                Hud.Rectangle(spot.X - (dot / 2), spot.Y - (dot / 2), dot, dot, color);
            }
        }

        void Mark(Vector2 place, float dot, Color color)
        {
            Dot(place, dot + 2, s_back);
            Dot(place, dot, color);
        }

        void DrawRoute(float dot)
        {
            if (_guide.Route is not { } way)
            {
                return;
            }

            for (var along = _guide.Along; along < way.Length; along += MathF.Max(2, _cursor.Scale * 2))
            {
                Dot(way.GetPlace(along), dot, s_way);
            }
        }

        void DrawCar()
        {
            // shows the way of the car with a line of dots that gets thin
            for (var i = 0; i < 5; i++)
            {
                Dot(_car.Position + (_car.Forward * i * 3 * _cursor.Scale), 7 - i, new Color(236, 200, 120));
            }

            Mark(_car.Position, 9, new Color(236, 200, 120));
        }

        void DrawCross()
        {
            var spot = GetSpot(_cursor.Place);
            foreach (var (thick, color) in new[] { (4f, s_back), (2f, Color.White) })
            {
                foreach (var side in new[] { -1, 1 })
                {
                    Hud.Rectangle(spot.X + (side * 11) - 6, spot.Y - (thick / 2), 12, thick, color);
                    Hud.Rectangle(spot.X - (thick / 2), spot.Y + (side * 11) - 6, thick, 12, color);
                }
            }
        }
    }
}
