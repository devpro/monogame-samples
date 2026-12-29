using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CometKarts;

/// <summary>
/// Builds the land, the road and the scenery of a world once, then draws them.
/// </summary>
public sealed class Landscape : IDisposable
{
    public const float RoadEdge = Track.HalfWidth + 0.8f;
    public const float FogStart = 90;
    public const float FogEnd = 330;

    private const float Cell = 3;
    private const float LandMargin = 150;
    private const float SkyRadius = 600;

    private readonly Track _track;
    private readonly WorldColors _colors;
    private readonly Random _random;
    private readonly ColorMesh _land;
    private readonly ColorMesh _sky;

    public Landscape(GraphicsDevice device, Track track, IEnumerable<(Vector2 Position, float Heading)> pads)
    {
        _track = track;
        _colors = track.World.Colors;
        // keeps the same scenery for each race of a world
        _random = new Random(track.Count);
        _land = new ColorMesh(device) { Grain = 0.24f };
        _land.SetFog(_colors.SkyLow, FogStart, FogEnd);
        AddLand();
        AddRoad();
        AddStart();
        foreach (var (position, heading) in pads)
        {
            AddPad(position, heading);
        }

        AddBorder();
        AddScenery();
        _land.Close();
        _sky = new ColorMesh(device) { IsSky = true };
        AddSky();
        _sky.Close();
    }

    public void Draw(Matrix view, Matrix projection, Vector3 camera)
    {
        // moves with the camera, because the sky and the mountains are too far to come closer
        _sky.Draw(Matrix.CreateTranslation(camera), view, projection, DepthStencilState.None);
        _land.Draw(Matrix.Identity, view, projection, DepthStencilState.Default);
    }

    public void Dispose()
    {
        _land.Dispose();
        _sky.Dispose();
    }

    private static float GetNoise(Vector2 position)
    {
        return ((MathF.Sin(position.X * 0.031f) * MathF.Cos(position.Y * 0.037f)) + (MathF.Sin((position.X * 0.083f) + (position.Y * 0.071f)) * 0.4f)) / 1.4f;
    }

    private Vector3 GetLand(Vector2 position)
    {
        var distance = _track.GetDistance(position);
        // digs under the road, where the coarse land would come through
        var height = distance < RoadEdge + 0.5f ? _track.GetHeight(position) - 1.1f : _track.GetGround(position);
        var rise = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((distance - 24) / 90, 0, 1));
        return new Vector3(position.X, height + (rise * (12 + (14 * GetNoise(position)))), position.Y);
    }

    private void AddLand()
    {
        var points = Enumerable.Range(0, _track.Count).Select(i => _track[i]).ToList();
        var origin = new Vector2(points.Min(point => point.X), points.Min(point => point.Y)) - new Vector2(LandMargin);
        var end = new Vector2(points.Max(point => point.X), points.Max(point => point.Y)) + new Vector2(LandMargin);
        var (columns, rows) = ((int)((end.X - origin.X) / Cell), (int)((end.Y - origin.Y) / Cell));
        var land = new Vector3[columns + 1, rows + 1];
        // uses every core, because each point looks at the whole road
        Parallel.For(0, columns + 1, x =>
        {
            for (var z = 0; z <= rows; z++)
            {
                land[x, z] = GetLand(origin + (new Vector2(x, z) * Cell));
            }
        });
        for (var x = 0; x < columns; x++)
        {
            for (var z = 0; z < rows; z++)
            {
                var (a, b, c, d) = (land[x, z], land[x + 1, z], land[x + 1, z + 1], land[x, z + 1]);
                _land.Add(a, GetColor(x, z), b, GetColor(x + 1, z), c, GetColor(x + 1, z + 1));
                _land.Add(a, GetColor(x, z), c, GetColor(x + 1, z + 1), d, GetColor(x, z + 1));
            }
        }

        Color GetColor(int x, int z)
        {
            var (left, right) = (land[Math.Max(0, x - 1), z], land[Math.Min(columns, x + 1), z]);
            var (back, front) = (land[x, Math.Max(0, z - 1)], land[x, Math.Min(rows, z + 1)]);
            var normal = Vector3.Normalize(Vector3.Cross(front - back, right - left));
            var here = new Vector2(land[x, z].X, land[x, z].Z);
            return Solids.Shade(new Color(_colors.Ground.ToVector3() * (1 + (0.09f * GetNoise(here * 2.3f)))), normal);
        }
    }

    private Vector3 GetRoadPoint(int index, float side, float height)
    {
        var position = _track[index] + (_track.GetRight(index) * side);
        return new Vector3(position.X, _track.GetHeight(position) + height, position.Y);
    }

    private void AddStrip(int index, float left, float right, float height, Color color)
    {
        AddQuad(GetRoadPoint(index, left, height), GetRoadPoint(index, right, height), GetRoadPoint(index + 1, right, height),
            GetRoadPoint(index + 1, left, height), color);
    }

    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _land.Add(a, b, c, color);
        _land.Add(a, c, d, color);
    }

    private void AddRoad()
    {
        const int lanes = 4;
        for (var i = 0; i < _track.Count; i++)
        {
            var isEven = i / 3 % 2 == 0;
            for (var lane = 0; lane < lanes; lane++)
            {
                var left = Track.HalfWidth * ((lane * 2f / lanes) - 1);
                AddStrip(i, left, left + (Track.HalfWidth * 2 / lanes), 0, _colors.Road);
            }

            var curb = isEven ? _colors.CurbDark : _colors.CurbLight;
            foreach (var side in (float[])[-1, 1])
            {
                AddStrip(i, side * Track.HalfWidth, side * RoadEdge, 0.05f, curb);
                // closes the side of the road, which stands above the land
                AddQuad(GetRoadPoint(i, side * RoadEdge, 0.05f), GetRoadPoint(i + 1, side * RoadEdge, 0.05f),
                    GetRoadPoint(i + 1, side * RoadEdge, -1.2f), GetRoadPoint(i, side * RoadEdge, -1.2f), Color.Lerp(curb, Color.Black, 0.3f));
            }

            if (i % 6 < 3)
            {
                AddStrip(i, -0.12f, 0.12f, 0.04f, Color.Lerp(_colors.Road, _colors.CurbLight, 0.45f));
            }
        }
    }

    private void AddStart()
    {
        const int squares = 16;
        const float size = Track.HalfWidth * 2 / squares;
        var (forward, right) = (_track.GetDirection(0), _track.GetRight(0));
        var (light, dark) = (new Color(196, 192, 186), new Color(44, 42, 50));
        var turn = Matrix.CreateRotationY(Kart.GetHeading(forward));
        var height = _track.GetHeight(_track[0]);
        for (var i = 0; i < squares; i++)
        {
            for (var row = 0; row < 2; row++)
            {
                var color = (i + row) % 2 == 0 ? light : dark;
                var corner = _track[0] + (right * ((i * size) - Track.HalfWidth)) + (forward * row * size);
                AddQuad(OnRoad(corner), OnRoad(corner + (right * size)), OnRoad(corner + (right * size) + (forward * size)), OnRoad(corner + (forward * size)), color);
                var center = _track[0] + (right * (((i + 0.5f) * size) - Track.HalfWidth));
                AddBox(turn * Matrix.CreateTranslation(center.X, height + 7.5f + (row * size), center.Y), new Vector3(size, size, 0.4f), color);
            }
        }

        foreach (var side in (float[])[-1, 1])
        {
            var post = _track[0] + (right * side * (RoadEdge + 0.4f));
            Solids.Column(_land.Add, Matrix.CreateTranslation(post.X, height - 1, post.Y), 0.4f, 0.3f, 10.2f, 8, _colors.CurbDark);
        }

        Vector3 OnRoad(Vector2 position)
        {
            return new Vector3(position.X, _track.GetHeight(position) + 0.06f, position.Y);
        }
    }

    /// <summary>
    /// Adds three arrows that point where the pad pushes.
    /// </summary>
    private void AddPad(Vector2 position, float heading)
    {
        var forward = new Vector2(-MathF.Sin(heading), -MathF.Cos(heading));
        var right = new Vector2(-forward.Y, forward.X);
        AddQuad(At(-2, -2.4f, 0.05f), At(2, -2.4f, 0.05f), At(2, 2.4f, 0.05f), At(-2, 2.4f, 0.05f), new Color(44, 62, 92));
        for (var i = 0; i < 3; i++)
        {
            var start = (i * 1.5f) - 2.1f;
            var color = Color.Lerp(new Color(72, 128, 164), new Color(120, 184, 196), i / 2f);
            foreach (var side in (float[])[-1, 1])
            {
                AddQuad(At(0, start + 0.8f, 0.08f), At(side * 1.6f, start, 0.08f), At(side * 1.6f, start + 0.6f, 0.08f), At(0, start + 1.4f, 0.08f), color);
            }
        }

        Vector3 At(float x, float z, float height)
        {
            var point = position + (right * x) + (forward * z);
            return new Vector3(point.X, _track.GetHeight(point) + height, point.Y);
        }
    }

    private void AddBox(Matrix world, Vector3 size, Color color)
    {
        // turns a column of four sides by an eighth, which makes a box
        var half = MathF.Sqrt(0.5f);
        Solids.Column(_land.Add, Matrix.CreateRotationY(MathHelper.PiOver4) * Matrix.CreateTranslation(0, -0.5f, 0) * Matrix.CreateScale(size) * world,
            half, half, 1, 4, color);
    }

    /// <summary>
    /// Shows with small things where the karts can no longer go.
    /// </summary>
    private void AddBorder()
    {
        const float distance = KartRace.Border + 1.6f;
        for (var i = 0; i < _track.Count; i += 2)
        {
            foreach (var side in (float[])[-1, 1])
            {
                var position = _track[i] + (_track.GetRight(i) * side * (distance + _random.NextSingle()));
                if (_track.GetDistance(position) < distance - 0.2f)
                {
                    continue;
                }

                var size = 0.7f + (_random.NextSingle() * 0.7f);
                var color = _track.World.Scenery switch
                {
                    Scenery.Forest => new Color(58, 96, 68),
                    Scenery.Canyon => new Color(140, 84, 62),
                    _ => new Color(150, 160, 180)
                };
                AddRock(position, size, Vary(color));
            }
        }
    }

    private void AddScenery()
    {
        var points = Enumerable.Range(0, _track.Count).Select(i => _track[i]).ToList();
        var center = new Vector2((points.Min(point => point.X) + points.Max(point => point.X)) / 2, (points.Min(point => point.Y) + points.Max(point => point.Y)) / 2);
        var placed = new List<(Vector2 Position, float Radius)>();
        for (var i = 0; i < 4000 && placed.Count < 420; i++)
        {
            var position = center + new Vector2((_random.NextSingle() - 0.5f) * 440, (_random.NextSingle() - 0.5f) * 420);
            var distance = _track.GetDistance(position);
            // keeps the tall things a little farther, so that they never hide the next corner
            var isLarge = distance > 42 && _random.Next(3) == 0;
            var radius = isLarge ? 9 : 2.4f;
            if (distance < KartRace.Border + 2 + radius || placed.Exists(other => Vector2.Distance(other.Position, position) < other.Radius + radius))
            {
                continue;
            }

            placed.Add((position, radius));
            AddThing(position, isLarge);
        }
    }

    private void AddThing(Vector2 position, bool isLarge)
    {
        switch (_track.World.Scenery)
        {
            case Scenery.Canyon when isLarge:
                AddMesa(position);
                break;
            case Scenery.Canyon:
                if (_random.Next(3) == 0)
                {
                    AddCactus(position);
                }
                else
                {
                    AddRock(position, 1 + (_random.NextSingle() * 1.6f), Vary(new Color(142, 82, 60)));
                }

                break;
            case Scenery.Snow when _random.Next(5) == 0:
                AddCrystals(position);
                break;
            default:
                AddPine(position, isLarge ? 1.7f : 0.9f + (_random.NextSingle() * 0.5f));
                break;
        }
    }

    private Color Vary(Color color)
    {
        return new Color(color.ToVector3() * (0.88f + (_random.NextSingle() * 0.24f)));
    }

    private Matrix Place(Vector2 position, float depth = 0.3f)
    {
        var land = GetLand(position);
        return Matrix.CreateRotationY(_random.NextSingle() * MathHelper.TwoPi) * Matrix.CreateTranslation(land.X, land.Y - depth, land.Z);
    }

    private void AddRock(Vector2 position, float size, Color color)
    {
        Solids.Ball(_land.Add, Matrix.CreateScale(size, size * 0.75f, size * 0.9f) * Place(position, size * 0.1f), color, 6);
    }

    private void AddPine(Vector2 position, float size)
    {
        var place = Matrix.CreateScale(size) * Place(position);
        var isSnow = _track.World.Scenery == Scenery.Snow;
        Solids.Column(_land.Add, place, 0.35f, 0.28f, 1.8f, 5, new Color(92, 68, 58), false);
        var needles = Vary(isSnow ? new Color(62, 92, 100) : new Color(48, 98, 74));
        for (var i = 0; i < 3; i++)
        {
            var layer = Matrix.CreateTranslation(0, 1.3f + (i * 1.5f), 0) * place;
            Solids.Column(_land.Add, layer, 2.1f - (i * 0.5f), 0, 2.6f, 7, needles);
            if (isSnow)
            {
                // covers the tip of each layer, a little wider than the needles
                var cone = 2.1f - (i * 0.5f);
                Solids.Column(_land.Add, Matrix.CreateTranslation(0, 1.2f, 0) * layer, (cone * 1.4f / 2.6f) + 0.08f, 0, 1.5f, 7, new Color(168, 176, 192));
            }
        }
    }

    private void AddCrystals(Vector2 position)
    {
        var place = Place(position);
        for (var i = 0; i < 4; i++)
        {
            var lean = Matrix.CreateRotationZ((i - 1.5f) * 0.32f) * Matrix.CreateRotationY(i * 1.1f);
            var size = 1.6f + (_random.NextSingle() * 2);
            Solids.Column(_land.Add, lean * place, 0.5f, 0.42f, size, 6, new Color(112, 148, 180));
            Solids.Column(_land.Add, Matrix.CreateTranslation(0, size, 0) * lean * place, 0.42f, 0, 0.8f, 6, new Color(136, 170, 196));
        }
    }

    private void AddMesa(Vector2 position)
    {
        var place = Place(position, 2);
        var (height, radius) = (0f, 7 + (_random.NextSingle() * 2));
        var layers = 3 + _random.Next(3);
        for (var i = 0; i < layers; i++)
        {
            var step = 2.5f + (_random.NextSingle() * 2.5f);
            var color = Vary(i % 2 == 0 ? new Color(148, 80, 58) : new Color(170, 104, 72));
            Solids.Column(_land.Add, Matrix.CreateTranslation(0, height, 0) * place, radius, radius * 0.92f, step, 9, color);
            (height, radius) = (height + step, radius * 0.88f);
        }
    }

    private void AddCactus(Vector2 position)
    {
        var place = Place(position);
        var color = Vary(new Color(84, 112, 74));
        Solids.Column(_land.Add, place, 0.42f, 0.36f, 3.6f, 7, color);
        foreach (var side in (float[])[-1, 1])
        {
            var height = side < 0 ? 1.5f : 2.1f;
            Solids.Column(_land.Add, Matrix.CreateRotationZ(-side * MathHelper.PiOver2) * Matrix.CreateTranslation(0, height, 0) * place, 0.24f, 0.24f, 1.1f, 6, color);
            Solids.Column(_land.Add, Matrix.CreateTranslation(side * 1.1f, height - 0.2f, 0) * place, 0.26f, 0.22f, 1.4f, 6, color);
        }
    }

    private void AddSky()
    {
        const int sides = 24;
        // starts under the horizon, and gives more bands to the low sky where the colors change
        float[] heights = [-0.6f, 0, 0.06f, 0.14f, 0.26f, 0.45f, 0.8f];
        for (var i = 0; i < sides; i++)
        {
            for (var band = 0; band < heights.Length; band++)
            {
                var (low, high) = (heights[band], band + 1 < heights.Length ? heights[band + 1] : 2.5f);
                var (lowColor, highColor) = (GetSky(low), GetSky(high));
                var narrow = band + 1 < heights.Length ? 1 : 0;
                var (a, b, c, d) = (At(i, low, 1), At(i + 1, low, 1), At(i + 1, high, narrow), At(i, high, narrow));
                _sky.Add(a, lowColor, b, lowColor, c, highColor);
                _sky.Add(a, lowColor, c, highColor, d, highColor);
            }
        }

        for (var i = 0; i < 40; i++)
        {
            // draws the mountains one behind the other, the farthest first
            var isFar = i < 20;
            var height = (isFar ? 0.16f : 0.1f) + (_random.NextSingle() * 0.08f);
            var side = ((i % 20) + (isFar ? 0.5f : 0) + (_random.NextSingle() * 0.5f)) * sides / 20;
            var color = Color.Lerp(_colors.SkyLow, _colors.Mountains, isFar ? 0.4f : 0.7f);
            var foot = Color.Lerp(_colors.SkyLow, color, 0.25f);
            _sky.Add(At(side - 1.6f, -0.05f, 1), foot, At(side, height, 1), color, At(side + 0.3f, -0.05f, 1), foot);
            var shade = Color.Lerp(color, _colors.SkyTop, 0.25f);
            _sky.Add(At(side, height, 1), shade, At(side + 0.3f, -0.05f, 1), foot, At(side + 1.7f, -0.05f, 1), foot);
        }

        Color GetSky(float height)
        {
            return Color.Lerp(_colors.SkyLow, _colors.SkyTop, MathF.Sqrt(MathHelper.Clamp(height / 0.8f, 0, 1)));
        }

        static Vector3 At(float side, float height, float radius)
        {
            var angle = side * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Cos(angle) * radius, height, MathF.Sin(angle) * radius) * SkyRadius;
        }
    }
}
