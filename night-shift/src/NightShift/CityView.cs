using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;
using SampleKit.Models;

namespace NightShift;

/// <summary>
/// Draws the city in the evening. Every light is still, because a lamp that blinks or a shadow that jumps tires the eyes.
/// </summary>
public sealed class CityView : IDisposable
{
    public static readonly Color Haze = new(122, 112, 140);

    private const float LampReach = 24;
    private const float LampCell = 24;

    private static readonly Color s_asphalt = new(74, 77, 90);
    private static readonly Color s_pavement = new(122, 120, 128);
    private static readonly Color s_kerb = new(158, 156, 160);
    private static readonly Color s_mark = new(196, 196, 196);
    private static readonly Color s_grass = new(66, 88, 76);
    private static readonly Color s_lot = new(88, 90, 98);
    private static readonly Color s_sea = new(58, 82, 120);
    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(-0.85f, 0.35f, 0.3f));

    // hangs higher than the camera, which would go through it
    private const float SignalHeight = 6.6f;

    private static readonly IReadOnlyList<(Crossing Crossing, Road Road, Vector2 Place, Vector2 Forward)> s_signals = [.. FindSignals()];

    private static readonly List<Vector2> s_noLamps = [];

    private readonly Dictionary<Point, List<Vector2>> _lamps = [];
    private readonly ColorMesh _sky;
    private readonly ColorMesh _ground;
    private readonly ColorMesh _things;
    private readonly CityMesh _city;
    private readonly Texture2D _texture;

    public CityView(GraphicsDevice device, ModelRenderer models, Func<string, GltfModel> load, Scenery scenery)
    {
        foreach (var lamp in scenery.Lamps)
        {
            var cell = GetCell(lamp.Position);
            if (!_lamps.TryGetValue(cell, out var lamps))
            {
                _lamps[cell] = lamps = [];
            }

            lamps.Add(lamp.Position);
        }

        _sky = new ColorMesh(device) { IsSky = true };
        AddSky();
        _sky.Close();
        _ground = new ColorMesh(device) { Grain = 0.2f };
        AddGround();
        _ground.SetFog(Haze, 160, 900);
        _ground.Close();
        _things = new ColorMesh(device);
        AddTrees(scenery);
        AddQuay();
        AddLampHeads(scenery);
        AddSignalPosts();
        _things.SetFog(Haze, 160, 900);
        _things.Close();
        _city = new CityMesh(device, GetLight);
        var random = new Random(5);
        foreach (var house in scenery.Houses)
        {
            // sinks the thick base of the models, so that the doors open on the pavement
            _city.Add(load(house.Model), house, random, -0.9f);
        }

        foreach (var prop in scenery.Small.Concat(scenery.Lamps))
        {
            _city.Add(load(prop.Model), prop, null);
        }

        _city.SetFog(Haze, 160, 900);
        _city.Close();
        _texture = models.GetTexture(load("building_A").Parts[0].Image);
    }

    public void Draw(Matrix view, Matrix projection, Vector3 eye)
    {
        _sky.Draw(Matrix.CreateTranslation(eye), view, projection, DepthStencilState.None);
        // needs no depth: everything stands on the ground, and flat layers so close to each other would flicker
        _ground.Draw(Matrix.Identity, view, projection, DepthStencilState.None);
        _city.Draw(view, projection, _texture);
        _things.Draw(Matrix.Identity, view, projection, DepthStencilState.Default);
    }

    /// <summary>
    /// Shows the lights that are on, near the eye.
    /// </summary>
    public static void DrawSignals(Shapes shapes, Vector2 eye, Func<Crossing, Road, Signal> getSignal)
    {
        foreach (var (crossing, road, place, forward) in s_signals)
        {
            // leaves out the ones that are seen from the back
            if (Vector2.Dot(place - eye, forward) < 0)
            {
                continue;
            }

            if (Vector2.DistanceSquared(place, eye) > 300 * 300)
            {
                continue;
            }

            var signal = getSignal(crossing, road);
            var (row, color) = signal switch
            {
                Signal.Go => (0, new Color(96, 206, 138)),
                Signal.Slow => (1, new Color(236, 184, 92)),
                _ => (2, new Color(224, 84, 74))
            };
            var right = new Vector3(-forward.Y, 0, forward.X) * 0.2f;
            var up = Vector3.Up * 0.2f;
            var center = At(place - (forward * 0.27f)) + (Vector3.Up * (SignalHeight - 0.55f + (row * 0.55f)));
            shapes.Quad(center - right - up, center + right - up, center + right + up, center - right + up, color);
        }
    }

    public void Dispose()
    {
        _sky.Dispose();
        _ground.Dispose();
        _things.Dispose();
        _city.Dispose();
    }

    /// <summary>
    /// Finds the place of each light: above the right lane, where the cars stop.
    /// </summary>
    private static IEnumerable<(Crossing Crossing, Road Road, Vector2 Place, Vector2 Forward)> FindSignals()
    {
        foreach (var crossing in Crossing.All.Where(crossing => crossing.HasLights))
        {
            foreach (var arm in new[] { crossing.First, crossing.Second })
            {
                foreach (var direction in new[] { 1, -1 })
                {
                    if (arm.CanLeave(-direction))
                    {
                        var index = (arm.Index - (3 * direction) + arm.Road.Points.Count) % arm.Road.Points.Count;
                        var place = arm.Road.Points[index] + (arm.Road.GetRight(index) * direction * arm.Road.HalfWidth * 0.5f);
                        yield return (crossing, arm.Road, place, arm.Road.GetForward(index) * direction);
                    }
                }
            }
        }
    }

    private static Point GetCell(Vector2 position)
    {
        return new Point((int)MathF.Floor(position.X / LampCell), (int)MathF.Floor(position.Y / LampCell));
    }

    private float GetLampLight(Vector2 position)
    {
        var (cell, light) = (GetCell(position), 0f);
        for (var x = cell.X - 1; x <= cell.X + 1; x++)
        {
            for (var y = cell.Y - 1; y <= cell.Y + 1; y++)
            {
                foreach (var lamp in _lamps.GetValueOrDefault(new Point(x, y), s_noLamps))
                {
                    var near = MathF.Max(0, 1 - (Vector2.Distance(lamp, position) / LampReach));
                    light += near * near;
                }
            }
        }

        return MathF.Min(1, light);
    }

    private Color GetLight(Vector3 position, Vector3 normal)
    {
        var sky = new Vector3(0.52f, 0.55f, 0.75f) * (0.72f + (0.28f * normal.Y));
        var sun = new Vector3(0.50f, 0.32f, 0.22f) * MathF.Max(0, Vector3.Dot(normal, s_sun));
        var height = MathHelper.Clamp(1 - (position.Y / 11), 0, 1);
        var lamp = new Vector3(0.74f, 0.54f, 0.30f) * (height > 0 ? GetLampLight(new Vector2(position.X, position.Z)) * height : 0);
        return new Color(sky + sun + lamp);
    }

    private Color Light(Color color, Vector2 position)
    {
        return new Color(color.ToVector3() * (new Vector3(0.70f, 0.73f, 0.92f) + (new Vector3(1.05f, 0.74f, 0.36f) * GetLampLight(position))));
    }

    private void AddSky()
    {
        const int sides = 40;
        var bands = new (float Height, Color Color)[]
        {
            (-0.2f, Haze), (0.02f, new Color(150, 128, 142)), (0.12f, new Color(124, 116, 150)), (0.35f, new Color(72, 82, 128)), (1.2f, new Color(38, 48, 88))
        };
        for (var band = 0; band < bands.Length - 1; band++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (GetPoint(i, band), GetPoint(i + 1, band));
                var (c, d) = (GetPoint(i + 1, band + 1), GetPoint(i, band + 1));
                _sky.Add(a.Place, a.Color, b.Place, b.Color, c.Place, c.Color);
                _sky.Add(a.Place, a.Color, c.Place, c.Color, d.Place, d.Color);
            }
        }

        (Vector3 Place, Color Color) GetPoint(int side, int band)
        {
            var angle = side * MathHelper.TwoPi / sides;
            var direction = new Vector3(MathF.Cos(angle), bands[band].Height, MathF.Sin(angle));
            // keeps the last warm light in the west, where the sun went down
            var warmth = band is 1 or 2 ? MathF.Pow(MathF.Max(0, -MathF.Cos(angle)), 2) * (band == 1 ? 0.75f : 0.35f) : 0;
            return (direction * 400, Color.Lerp(bands[band].Color, new Color(238, 164, 118), warmth));
        }
    }

    private void AddGround()
    {
        Square(-1400, -1400, 1400, 1400, s_grass);
        Square(-440, Streets.ParkLine, 440, 330, s_lot);
        AddSea();
        // covers the lots that the ring leaves outside of the town
        foreach (var road in Streets.All)
        {
            AddStrip(road, -road.HalfWidth - Streets.Pavement, road.HalfWidth + Streets.Pavement, s_pavement, 6);
        }

        foreach (var road in Streets.All)
        {
            AddStrip(road, -road.HalfWidth - 0.35f, road.HalfWidth + 0.35f, s_kerb, 4);
        }

        foreach (var road in Streets.All)
        {
            AddStrip(road, -road.HalfWidth, road.HalfWidth, s_asphalt, 6);
        }

        foreach (var road in Streets.All)
        {
            AddMarks(road);
        }

        void Square(float left, float top, float right, float bottom, Color color)
        {
            var (a, b, c, d) = (new Vector3(left, 0, top), new Vector3(right, 0, top), new Vector3(right, 0, bottom), new Vector3(left, 0, bottom));
            _ground.Add(a, b, c, color);
            _ground.Add(a, c, d, color);
        }
    }

    private void AddSea()
    {
        var road = Streets.Ring;
        for (var i = 0; i < road.Points.Count; i++)
        {
            var next = (i + 1) % road.Points.Count;
            if (!Scenery.IsCoast(road, road.Points[i], 1) && !Scenery.IsCoast(road, road.Points[next], 1))
            {
                continue;
            }

            var edge = road.HalfWidth + Streets.Pavement;
            var (a, b) = (At(road.Points[i] + (road.GetRight(i) * edge)), At(road.Points[next] + (road.GetRight(next) * edge)));
            var (c, d) = (At(road.Points[next] + (road.GetRight(next) * 1100)), At(road.Points[i] + (road.GetRight(i) * 1100)));
            _ground.Add(a, s_sea, b, s_sea, c, s_sea);
            _ground.Add(a, s_sea, c, s_sea, d, s_sea);
        }
    }

    /// <summary>
    /// Lays a band on a road, in small pieces that can each have their own light.
    /// </summary>
    private void AddStrip(Road road, float left, float right, Color color, int parts)
    {
        var count = road.IsClosed ? road.Points.Count : road.Points.Count - 1;
        for (var i = 0; i < count; i++)
        {
            var next = (i + 1) % road.Points.Count;
            for (var part = 0; part < parts; part++)
            {
                var (from, to) = (MathHelper.Lerp(left, right, part / (float)parts), MathHelper.Lerp(left, right, (part + 1f) / parts));
                AddPiece(
                    road.Points[i] + (road.GetRight(i) * from), road.Points[next] + (road.GetRight(next) * from),
                    road.Points[next] + (road.GetRight(next) * to), road.Points[i] + (road.GetRight(i) * to), color);
            }
        }
    }

    private void AddPiece(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        var (lightA, lightB, lightC, lightD) = (Light(color, a), Light(color, b), Light(color, c), Light(color, d));
        _ground.Add(At(a), lightA, At(b), lightB, At(c), lightC);
        _ground.Add(At(a), lightA, At(c), lightC, At(d), lightD);
    }

    private void AddMarks(Road road)
    {
        for (var i = 0; i < road.Points.Count - 1; i++)
        {
            var (from, to) = (road.Points[i], road.Points[i + 1]);
            var others = Streets.FindAround(from).Where(place => place.Road != road).ToList();
            if (others.Any(place => place.Distance < place.Road.HalfWidth + 6))
            {
                AddCrossing(road, i, others);
                continue;
            }

            if (i % 3 == 0)
            {
                Line(0, 0.16f);
            }

            Line(road.HalfWidth - 0.5f, 0.1f);
            Line(-road.HalfWidth + 0.5f, 0.1f);

            void Line(float side, float half)
            {
                var (right, next) = (road.GetRight(i), road.GetRight(i + 1));
                AddPiece(from + (right * (side - half)), to + (next * (side - half)), to + (next * (side + half)), from + (right * (side + half)), s_mark);
            }
        }
    }

    /// <summary>
    /// Paints the white bars for the people on foot, just before a crossing.
    /// </summary>
    private void AddCrossing(Road road, int index, List<RoadPlace> others)
    {
        var distance = others.Min(place => place.Distance - place.Road.HalfWidth);
        if (distance is < 1.5f or >= 5.5f || road.IsClosed)
        {
            return;
        }

        var (forward, right) = (road.GetForward(index), road.GetRight(index));
        for (var side = -road.HalfWidth + 1.2f; side < road.HalfWidth - 1; side += 1.6f)
        {
            var center = road.Points[index] + (right * (side + 0.3f));
            AddPiece(
                center - (right * 0.4f) - (forward * 1.3f), center - (right * 0.4f) + (forward * 1.3f), center + (right * 0.4f) + (forward * 1.3f),
                center + (right * 0.4f) - (forward * 1.3f), s_mark);
        }
    }

    private void AddTrees(Scenery scenery)
    {
        foreach (var (position, size) in scenery.Trees)
        {
            var shade = (position.X + position.Y) % 3 > 0 ? new Color(74, 112, 88) : new Color(92, 118, 82);
            var world = Matrix.CreateScale(size) * Matrix.CreateTranslation(At(position));
            Solids.Column(_things.Add, world, 0.3f, 0.2f, 2.6f, 5, Light(new Color(96, 78, 74), position), false);
            var leaves = Light(shade, position);
            Solids.Ball(_things.Add, Matrix.CreateScale(2.3f, 2.1f, 2.3f) * Matrix.CreateTranslation(0, 4, 0) * world, leaves, 7);
            Solids.Ball(_things.Add, Matrix.CreateScale(1.5f, 1.5f, 1.5f) * Matrix.CreateTranslation(0.7f, 5.7f, 0.3f) * world, leaves, 6);
        }
    }

    /// <summary>
    /// Builds a low wall along the water.
    /// </summary>
    private void AddQuay()
    {
        var road = Streets.Ring;
        for (var i = 0; i < road.Points.Count; i++)
        {
            var next = (i + 1) % road.Points.Count;
            if (!Scenery.IsCoast(road, road.Points[i], 1))
            {
                continue;
            }

            var edge = road.HalfWidth + Streets.Pavement;
            var (from, to) = (road.Points[i] + (road.GetRight(i) * edge), road.Points[next] + (road.GetRight(next) * edge));
            var outside = road.GetRight(i) * 0.5f;
            var up = Vector3.Up * 0.8f;
            var (side, top) = (Light(new Color(120, 116, 124), from), Light(new Color(156, 152, 156), from));
            _things.Add(At(from), At(to), At(to) + up, side);
            _things.Add(At(from), At(to) + up, At(from) + up, side);
            _things.Add(At(from) + up, At(to) + up, At(to + outside) + up, top);
            _things.Add(At(from) + up, At(to + outside) + up, At(from + outside) + up, top);
        }
    }

    private void AddLampHeads(Scenery scenery)
    {
        foreach (var lamp in scenery.Lamps)
        {
            // hangs a warm bulb under the end of the arm
            var arm = Vector3.TransformNormal(Vector3.Left, Matrix.CreateRotationY(lamp.Yaw));
            var center = At(lamp.Position) + (arm * 1.15f) + (Vector3.Up * 6.55f);
            var (x, z) = (Vector3.Right * 0.42f, Vector3.Backward * 0.42f);
            _things.Add(center - x - z, center + x - z, center + x + z, new Color(255, 226, 170));
            _things.Add(center - x - z, center + x + z, center - x + z, new Color(255, 226, 170));
            // shows the bulb from the side too, as from a car far away
            foreach (var side in new[] { x, z })
            {
                var up = Vector3.Up * 0.24f;
                _things.Add(center - side, center + side, center + side + up, new Color(255, 226, 170));
                _things.Add(center - side, center + side + up, center - side + up, new Color(255, 226, 170));
            }
        }
    }

    private void AddSignalPosts()
    {
        var metal = new Color(74, 80, 96);
        foreach (var (_, road, place, forward) in s_signals)
        {
            var right = new Vector2(-forward.Y, forward.X);
            var foot = place + (right * ((road.HalfWidth * 0.5f) + Streets.Pavement + 0.3f));
            Box(foot, SignalHeight / 2, new Vector3(0.22f, SignalHeight, 0.22f));
            Box((foot + place) / 2, SignalHeight + 0.6f, new Vector3(Vector2.Distance(foot, place), 0.16f, 0.16f));
            Box(place, SignalHeight, new Vector3(0.7f, 1.9f, 0.45f));

            void Box(Vector2 center, float height, Vector3 size)
            {
                var world = Matrix.CreateScale(size) * Matrix.CreateRotationY(Car.GetHeading(forward)) * Matrix.CreateTranslation(center.X, height, center.Y);
                Solids.Box(_things.Add, world, Light(metal, center));
            }
        }
    }

    private static Vector3 At(Vector2 position)
    {
        return new Vector3(position.X, 0, position.Y);
    }
}
