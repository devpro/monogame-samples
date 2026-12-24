using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace NightShift;

/// <summary>
/// Draws the speed and the map.
/// </summary>
public sealed class NightHud(GraphicsDevice device, Hud hud) : IDisposable
{
    public const int MapSize = 190;

    private const float WorldSize = 960;

    private static readonly Color s_back = new(22, 26, 42);
    private static readonly Color s_road = new(128, 136, 160);
    private static readonly Color s_way = new(236, 150, 90);

    private readonly Dictionary<Route, Texture2D> _routes = new(ReferenceEqualityComparer.Instance);
    private Texture2D? _city;

    public void DrawSpeed(Car car, float x, float y)
    {
        hud.Rectangle(x, y, 186, 106, s_back * 0.8f);
        var speed = $"{MathF.Abs(car.Speed) * 3.6f:0}";
        hud.Text(speed, x + 126 - Hud.Measure(speed, 6), y + 14, Color.White, 6);
        hud.Text("km/h", x + 130, y + 46, new Color(158, 166, 188), 1);
        hud.Text(car.Speed < -0.5f ? "R" : $"{car.Gear + 1}", x + 140, y + 14, new Color(236, 200, 120), 4);
        var turns = car.EngineSpeed / car.Setup.Spec.Redline;
        hud.Rectangle(x + 14, y + 74, 158, 10, new Color(44, 52, 76));
        hud.Rectangle(x + 14, y + 74, 158 * MathHelper.Clamp(turns, 0, 1), 10, Color.Lerp(new Color(86, 158, 214), s_way, MathHelper.Clamp((turns - 0.8f) * 6, 0, 1)));
        // shows how much of the grip is used, which the picture alone does not tell
        hud.Rectangle(x + 14, y + 90, 158, 5, new Color(44, 52, 76));
        hud.Rectangle(x + 14, y + 90, 158 * MathHelper.Clamp(car.Slip / 1.5f, 0, 1), 5, new Color(214, 206, 196));
    }

    public void DrawMap(Car player, Session? session, Job? job, Profile profile, float x, float y)
    {
        hud.Rectangle(x, y, MapSize, MapSize, s_back * 0.8f);
        _city ??= Paint(MapSize, Streets.All.SelectMany(road => road.Points), s_road, 1);
        hud.Picture(_city, x, y, 1);
        if (session is not null)
        {
            hud.Picture(GetRoute(session.Challenge.Route, MapSize), x, y, 1);
            foreach (var racer in session.Racers.Where(racer => racer != session.Player))
            {
                Dot(racer.Car.Position, racer.Paint, 6);
            }
        }
        else if (job is not null)
        {
            Dot(job.Next?.Position ?? player.Position, NightShiftGame.GetColor(job.Kind), 10);
        }
        else
        {
            foreach (var (kind, position) in Gate.Stands)
            {
                Dot(position, NightShiftGame.GetColor(kind), 6);
            }

            Dot(Gate.Garage, new Color(110, 200, 150), 8);
            foreach (var gate in Gate.All)
            {
                var isNext = profile.Next is { } next && gate.Challenges.Contains(next);
                Dot(gate.Position, gate.Challenges[0].Kind == ChallengeKind.Race ? s_way : new Color(120, 170, 232), isNext ? 10 : 6);
            }
        }

        Dot(player.Position, Color.White, 7);
        Dot(player.Position + (player.Forward * 32), Color.White, 3);

        void Dot(Vector2 position, Color color, int size)
        {
            var place = ((position / WorldSize) + new Vector2(0.5f)) * MapSize;
            hud.Rectangle(x + MathF.Round(place.X) - (size / 2) - 1, y + MathF.Round(place.Y) - (size / 2) - 1, size + 2, size + 2, s_back);
            hud.Rectangle(x + MathF.Round(place.X) - (size / 2), y + MathF.Round(place.Y) - (size / 2), size, size, color);
        }
    }

    /// <summary>
    /// Shows the way of an event on a large map.
    /// </summary>
    public void DrawRoute(Route route, float x, float y, int size)
    {
        hud.Rectangle(x, y, size, size, s_back * 0.94f);
        _city ??= Paint(MapSize, Streets.All.SelectMany(road => road.Points), s_road, 1);
        var scale = size / (float)MapSize;
        hud.Picture(_city, x, y, scale);
        hud.Picture(GetRoute(route, MapSize), x, y, scale);
        var start = ((route.GetCenter(0) / WorldSize) + new Vector2(0.5f)) * size;
        hud.Rectangle(x + start.X - 6, y + start.Y - 6, 12, 12, Color.White);
    }

    public void Dispose()
    {
        _city?.Dispose();
        foreach (var texture in _routes.Values)
        {
            texture.Dispose();
        }
    }

    private Texture2D GetRoute(Route route, int size)
    {
        if (!_routes.TryGetValue(route, out var texture))
        {
            _routes[route] = texture = Paint(size, Enumerable.Range(0, route.Count).Select(route.GetCenter), s_way, 2);
        }

        return texture;
    }

    private Texture2D Paint(int size, IEnumerable<Vector2> points, Color color, int width)
    {
        var pixels = new Color[size * size];
        foreach (var point in points)
        {
            var place = ((point / WorldSize) + new Vector2(0.5f)) * size;
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < width; y++)
                {
                    var (column, row) = ((int)place.X + x, (int)place.Y + y);
                    if (column >= 0 && row >= 0 && column < size && row < size)
                    {
                        pixels[(row * size) + column] = color;
                    }
                }
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(pixels);
        return texture;
    }
}
