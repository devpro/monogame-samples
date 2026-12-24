using Microsoft.Xna.Framework;
using SampleKit;

namespace QuietVale;

/// <summary>
/// The snow that falls around the camera, and the footprints that it covers again.
/// </summary>
public sealed class Snow
{
    private const int Count = 1300;
    private const float StepLength = 0.8f;
    private const float PrintTime = 16;

    private static readonly Vector3 s_room = new(38, 18, 38);

    private readonly Vector4[] _flakes;
    private readonly List<Print> _prints = [];
    private readonly Dictionary<Fighter, (Vector2 Place, int Side)> _last = [];

    public Snow()
    {
        var random = new Random(4);
        _flakes = [.. Enumerable.Range(0, Count).Select(_ => new Vector4(
            random.NextSingle() * s_room.X, random.NextSingle() * s_room.Y, random.NextSingle() * s_room.Z, random.NextSingle()))];
    }

    public void Update(Land land, IEnumerable<Fighter> walkers, float elapsed)
    {
        foreach (var print in _prints)
        {
            print.Age += elapsed;
        }

        _prints.RemoveAll(print => print.Age > PrintTime);
        foreach (var walker in walkers)
        {
            var (place, side) = _last.GetValueOrDefault(walker, (walker.Position, 1));
            var way = walker.Position - place;
            if (way.Length() < StepLength)
            {
                _last[walker] = (place, side);
                continue;
            }

            _last[walker] = (walker.Position, -side);
            // leaves nothing on the ice, nor after a jump to another place
            if (way.Length() < 3 && !land.IsIce(walker.Position))
            {
                way.Normalize();
                var foot = walker.Position + (new Vector2(-way.Y, way.X) * (0.17f * side));
                _prints.Add(new Print(new Vector3(foot.X, land.GetHeight(foot) + 0.06f, foot.Y), new Vector3(way.X, 0, way.Y)));
            }
        }
    }

    public void DrawPrints(Shapes shapes)
    {
        foreach (var print in _prints)
        {
            var color = new Color(70, 82, 116) * (0.42f * MathF.Min(1, (PrintTime - print.Age) / 6));
            shapes.Disc(print.Place, print.Way * 0.24f, new Vector3(-print.Way.Z, 0, print.Way.X) * 0.13f, color, color * 0.3f);
        }
    }

    /// <summary>
    /// Draws the flakes in a room that follows the camera. A flake that leaves by one side comes back by the other one,
    /// and fades before the sides, so that nobody sees it.
    /// </summary>
    public void DrawFlakes(Shapes shapes, Vector3 camera, Matrix view, float time, float strength)
    {
        foreach (var flake in _flakes)
        {
            var speed = 0.9f + (0.7f * flake.W);
            var sway = MathF.Sin((time * 0.6f) + (flake.W * 40)) * 0.5f;
            var place = new Vector3(
                Wrap(flake.X + (time * 0.5f) + sway - camera.X, s_room.X), Wrap(flake.Y - (time * speed) - camera.Y, s_room.Y),
                Wrap(flake.Z + (time * 0.25f) - camera.Z, s_room.Z));
            var distance = place.Length();
            var fade = MathHelper.Clamp((distance - 3) / 4, 0, 1) * MathHelper.Clamp((18 - distance) / 6, 0, 1) * MathHelper.Clamp((8.8f - MathF.Abs(place.Y)) / 2, 0, 1);
            if (fade <= 0)
            {
                continue;
            }

            var size = 0.028f + (0.03f * flake.W);
            var (right, up) = (view.Right * size, view.Up * size);
            var center = camera + place;
            shapes.Quad(center - right, center + up, center + right, center - up, new Color(226, 232, 244) * (0.62f * fade * strength));
        }
    }

    /// <summary>
    /// Brings a place back into a room around zero.
    /// </summary>
    public static float Wrap(float value, float size)
    {
        return ((((value + (size / 2)) % size) + size) % size) - (size / 2);
    }

    private sealed class Print(Vector3 place, Vector3 way)
    {
        public Vector3 Place { get; } = place;

        public Vector3 Way { get; } = way;

        public float Age { get; set; }
    }
}
