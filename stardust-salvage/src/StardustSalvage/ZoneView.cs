using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Draws the world. What never moves is colored once, with its light and its shadows, and kept on the video card.
/// </summary>
public sealed class ZoneView : IDisposable
{
    private const float Cell = 1.2f;

    private readonly Zone _zone;
    private readonly ColorMesh _ground;
    private readonly ColorMesh _sky;
    private readonly GroundMesh _soil;
    private readonly GroundMesh _plates;
    private readonly Vector3 _toSun;
    private readonly Vector3 _ambient;

    public ZoneView(GraphicsDevice device, Zone zone, string folder)
    {
        _zone = zone;
        _toSun = -Vector3.Normalize(zone.Look.SunWay);
        // stands in for the light that the sky and the ground send back
        _ambient = zone.Look.Ambient * 0.92f;
        _ground = new ColorMesh(device);
        _sky = new ColorMesh(device) { IsSky = true };
        _soil = new GroundMesh(device, zone.Weather == Weather.Snow ? Floor.Snow : IsSandy(zone) ? Floor.Sand : Floor.Earth);
        _plates = new GroundMesh(device, Floor.Plates);
        BuildSky();
        BuildGround();
        foreach (var block in zone.Blocks.Where(block => IsFixed(block) && block.Stuff != Stuff.Hidden))
        {
            BuildBlock(block);
        }

        foreach (var (foot, size, color) in zone.Roofs)
        {
            AddCone(foot, new Vector3(size.X * 0.72f, size.Y, size.Z * 0.72f), color.ToVector3(), color.ToVector3() * 1.15f, 4, MathHelper.PiOver4);
        }

        foreach (var (place, size, kind) in zone.Trees)
        {
            BuildTree(place, size, kind);
        }

        foreach (var (place, size, kind) in zone.Sights)
        {
            BuildTower(place, size, kind);
        }

        foreach (var rail in zone.Rails)
        {
            BuildRail(rail);
        }

        BuildPlants();
        BuildLitter();
        BuildProps(folder);
        foreach (var (place, size) in zone.Islands)
        {
            BuildIsland(place, size);
        }

        _ground.Close();
        _soil.Close(zone.Look);
        _plates.Close(zone.Look);
        _sky.Close();
        _ground.SetFog(zone.Look.Horizon, zone.Look.FogStart, zone.Look.FogEnd);
    }

    public void DrawSky(Matrix view, Matrix projection, Vector3 camera)
    {
        _sky.Draw(Matrix.CreateTranslation(camera), view, projection, DepthStencilState.None);
    }

    public void DrawGround(Matrix view, Matrix projection)
    {
        _soil.Draw(view, projection);
        _plates.Draw(view, projection);
        _ground.Draw(Matrix.Identity, view, projection, DepthStencilState.Default);
    }

    /// <summary>
    /// Draws the platforms that move and the pillars of a fight.
    /// </summary>
    public void DrawMovers(Shapes shapes, float time, Boss? boss, Vector3 camera)
    {
        foreach (var mover in _zone.Movers)
        {
            var box = mover.GetBox(time);
            var center = (box.Min + box.Max) / 2;
            var size = box.Max - box.Min;
            shapes.Box(center, size, new Color(110, 112, 136));
            shapes.Box(center + new Vector3(0, size.Y / 2, 0), new Vector3(size.X * 0.86f, 0.06f, size.Z * 0.86f), new Color(136, 136, 156));
            foreach (var side in new[] { -1, 1 })
            {
                shapes.Box(center + new Vector3(side * size.X / 2, 0.1f, 0), new Vector3(0.12f, 0.3f, size.Z), _zone.Look.Accent);
                shapes.Box(center + new Vector3(0, 0.1f, side * size.Z / 2), new Vector3(size.X, 0.3f, 0.12f), _zone.Look.Accent);
            }

            if (mover.IsWheel)
            {
                DrawCabin(shapes, mover, mover.GetPlace(time), camera);
                continue;
            }

            shapes.Pyramid(Matrix.CreateScale(1, -1, 1) * Matrix.CreateTranslation(center - new Vector3(0, size.Y / 2, 0)), new Vector3(size.X * 0.7f, 1.3f, size.Z * 0.7f), new Color(74, 74, 98));
        }

        if (boss is CircusElephant elephant)
        {
            foreach (var podium in elephant.Podiums)
            {
                const float half = CircusElephant.PodiumHalf;
                shapes.Box(podium + new Vector3(0, 0.3f, 0), new Vector3(half * 2, 0.7f, half * 2), new Color(168, 82, 84));
                shapes.Box(podium + new Vector3(0, 0.62f, 0), new Vector3((half * 2) + 0.05f, 0.14f, (half * 2) + 0.05f), new Color(214, 192, 160));
                shapes.Box(podium + new Vector3(0, 0.9f, 0), new Vector3((half * 2) - 0.3f, 0.4f, (half * 2) - 0.3f), new Color(204, 158, 90));
            }
        }

        if (boss is SandShark shark)
        {
            foreach (var pillar in shark.Pillars.Where(pillar => pillar.IsUp))
            {
                var place = pillar.Place;
                shapes.Box(place + new Vector3(0, 1.9f, 0), new Vector3(2.7f, 4.4f, 2.7f), new Color(158, 116, 94));
                shapes.Box(place + new Vector3(0, 4.2f, 0), new Vector3(3.2f, 0.6f, 3.2f), new Color(178, 136, 108));
                shapes.Box(place + new Vector3(0, 0.3f, 0), new Vector3(3.3f, 0.8f, 3.3f), new Color(140, 100, 84));
                shapes.Box(place + new Vector3(0, 2.6f, 0), new Vector3(2.8f, 0.25f, 2.8f), _zone.Look.Accent);
            }
        }

        if (boss is StormDragon dragon)
        {
            foreach (var rod in dragon.Rods)
            {
                shapes.Box(rod + new Vector3(0, 0.3f, 0), new Vector3(2.2f, 0.6f, 2.2f), new Color(82, 86, 108));
                shapes.Box(rod + new Vector3(0, 1.9f, 0), new Vector3(0.7f, 3.8f, 0.7f), new Color(120, 124, 148));
                foreach (var height in new[] { 1.4f, 2.4f, 3.4f })
                {
                    shapes.Box(rod + new Vector3(0, height, 0), new Vector3(1.5f, 0.22f, 1.5f), _zone.Look.Accent, 0.6f);
                }
            }
        }
    }

    /// <summary>
    /// Draws the roof of a cabin, and the part of the wheel that holds it.
    /// </summary>
    private void DrawCabin(Shapes shapes, Mover mover, Vector3 place, Vector3 camera)
    {
        var (paint, iron) = (new Color(206, 184, 154), new Color(126, 104, 118));
        var half = mover.Size / 2;
        // leaves out the roof beside the eye, because a cabin that passes would hide the hero
        var hasRoof = Vector3.Distance(camera, place + new Vector3(0, 2.5f, 0)) > 7.5f;
        foreach (var (x, z) in hasRoof ? new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) } : [])
        {
            shapes.Box(place + new Vector3(x * (half.X - 0.15f), 1.6f, z * (half.Y - 0.15f)), new Vector3(0.12f, 3.2f, 0.12f), paint);
        }

        var index = (int)MathF.Round(mover.Phase * 2);
        if (hasRoof)
        {
            var paper = (index % 3) switch { 0 => new Color(176, 84, 84), 1 => new Color(88, 132, 152), _ => new Color(204, 152, 82) };
            shapes.Pyramid(place + new Vector3(0, 3.7f, 0), new Vector3(mover.Size.X + 0.5f, 1.1f, mover.Size.Y + 0.5f), paper);
        }

        var way = place - mover.Hub;
        var radius = way.Length();
        var next = Vector3.Transform(way, Matrix.CreateRotationZ(MathHelper.TwoPi / _zone.Movers.Count(other => other.Hub == mover.Hub)));
        foreach (var side in new[] { -1, 1 })
        {
            var middle = mover.Hub + new Vector3(0, 0, side * (half.Y + 0.35f));
            AddBeam(middle, middle + way, 0.2f, iron);
            AddBeam(middle + (way * 0.96f), middle + (next * 0.96f), 0.16f, _zone.Look.Accent);
            AddBeam(middle + (way * 0.5f), middle + (next * 0.5f), 0.12f, iron);
            // stands on two legs, which are the same for all the cabins
            AddBeam(middle, middle + new Vector3(radius * 0.55f, -radius - 1.2f, side * 0.2f), 0.34f, iron);
            AddBeam(middle, middle + new Vector3(-radius * 0.55f, -radius - 1.2f, side * 0.2f), 0.34f, iron);
        }

        void AddBeam(Vector3 from, Vector3 to, float thick, Color color)
        {
            var line = to - from;
            shapes.Box(Matrix.CreateRotationZ(MathF.Atan2(line.Y, line.X)) * Matrix.CreateTranslation((from + to) / 2),
                new Vector3(new Vector2(line.X, line.Y).Length(), thick, thick), color);
        }
    }

    /// <summary>
    /// Draws the gates that are closed, as a calm curtain of light.
    /// </summary>
    public void DrawGates(Shapes shapes, float time)
    {
        foreach (var block in _zone.Blocks.Where(block => block.Gate is not null && !_zone.OpenGates.Contains(block.Gate)))
        {
            var (min, max) = (block.Box.Min, block.Box.Max);
            var z = (min.Z + max.Z) / 2;
            const int lines = 9;
            for (var i = 0; i < lines; i++)
            {
                var low = MathHelper.Lerp(min.Y, max.Y, i / (float)lines);
                var high = MathHelper.Lerp(min.Y, max.Y, (i + 1) / (float)lines);
                var strength = 0.3f + (0.08f * MathF.Sin((time * 0.9f) + (i * 0.8f)));
                var color = block.Color * (strength * (1 - (i / (float)lines * 0.75f)));
                shapes.Quad(new Vector3(min.X, low, z), new Vector3(max.X, low, z), new Vector3(max.X, high, z), new Vector3(min.X, high, z), color);
            }
        }

        foreach (var block in _zone.Blocks.Where(block => block.Needs is not null && _zone.IsThere(block)))
        {
            DrawBridge(shapes, block, time);
        }
    }

    private static void DrawBridge(Shapes shapes, Block block, float time)
    {
        var (min, max) = (block.Box.Min, block.Box.Max);
        var isLong = max.Z - min.Z > max.X - min.X;
        var length = isLong ? max.Z - min.Z : max.X - min.X;
        var count = (int)(length / 1.5f);
        for (var i = 0; i < count; i++)
        {
            var (from, to) = ((i + 0.04f) / count, (i + 0.96f) / count);
            var strength = 0.62f + (0.07f * MathF.Sin((time * 1.2f) + (i * 0.7f)));
            var (a, b, c, d) = isLong
                ? (Get(0, from), Get(1, from), Get(1, to), Get(0, to))
                : (Get(from, 0), Get(from, 1), Get(to, 1), Get(to, 0));
            shapes.Quad(a, b, c, d, block.Color * strength);
        }

        Vector3 Get(float x, float z)
        {
            return new Vector3(MathHelper.Lerp(min.X, max.X, x), max.Y, MathHelper.Lerp(min.Z, max.Z, z));
        }
    }

    /// <summary>
    /// Draws the sea of clouds under the worlds in the air.
    /// </summary>
    public void DrawClouds(Shapes shapes, Vector3 camera, float time)
    {
        if (!_zone.Look.HasClouds)
        {
            return;
        }

        const float cell = 34;
        var color = Color.Lerp(_zone.Look.Horizon, _zone.Look.Zenith, 0.15f);
        var first = new Point((int)MathF.Floor(camera.X / cell), (int)MathF.Floor(camera.Z / cell));
        for (var x = first.X - 6; x <= first.X + 6; x++)
        {
            for (var z = first.Y - 6; z <= first.Y + 6; z++)
            {
                var noise = MathF.Sin((x * 12.9f) + (z * 78.2f)) * 43758.5f;
                noise -= MathF.Floor(noise);
                var place = new Vector3((x + noise) * cell, camera.Y - 40 - (noise * 9), ((z + (noise * 0.7f)) * cell) + (MathF.Sin((time * 0.05f) + (noise * 9)) * 5));
                var away = 1 - MathHelper.Clamp(new Vector2(place.X - camera.X, place.Z - camera.Z).Length() / (cell * 6), 0, 1);
                shapes.Disc(place, 27 + (noise * 16), color * (0.42f * away), Color.Transparent);
            }
        }
    }

    public void Dispose()
    {
        _ground.Dispose();
        _soil.Dispose();
        _plates.Dispose();
        _sky.Dispose();
    }

    private static bool IsSandy(Zone zone)
    {
        // counts the dunes, which are the only large world with a clear sky
        return zone.Weather == Weather.Sun || (zone.Weather == Weather.Clear && zone.Extent.Min.Y < -100);
    }

    private static Vector2 GetGrain(Vector3 place)
    {
        // adds the height, so that the picture is not pulled long on a cliff
        const float size = 3.4f;
        return new Vector2(place.X + (place.Y * 0.7f), place.Z + (place.Y * 0.7f)) / size;
    }

    private static float Noise(float x, float z)
    {
        return (MathF.Sin((x * 1.7f) + (z * 0.9f)) + MathF.Sin((x * 0.43f) - (z * 1.31f)) + MathF.Sin((x * 0.13f) + (z * 0.17f))) / 3;
    }

    private void BuildSky()
    {
        const int sides = 40;
        const int rings = 12;
        var look = _zone.Look;
        for (var ring = -3; ring < rings; ring++)
        {
            for (var side = 0; side < sides; side++)
            {
                var (a, b, c, d) = (GetPoint(side, ring), GetPoint(side + 1, ring), GetPoint(side + 1, ring + 1), GetPoint(side, ring + 1));
                _sky.Add(a, GetColor(ring), b, GetColor(ring), c, GetColor(ring + 1));
                _sky.Add(a, GetColor(ring), c, GetColor(ring + 1), d, GetColor(ring + 1));
            }
        }

        var random = new Random(4);
        if (look.HasStars)
        {
            for (var i = 0; i < 420; i++)
            {
                var height = 0.12f + (0.88f * random.NextSingle());
                var angle = random.NextSingle() * MathHelper.TwoPi;
                var flat = MathF.Sqrt(1 - (height * height));
                AddDisc(new Vector3(MathF.Cos(angle) * flat, height, MathF.Sin(angle) * flat), 0.0016f + (0.0022f * random.NextSingle()), Color.Lerp(GetColor((int)(height * rings)), new Color(226, 222, 236), 0.25f + (0.55f * random.NextSingle())), null, 4);
            }
        }

        // shows the sun, a large planet and its moon
        AddDisc(_toSun, 0.14f, Color.Lerp(look.Horizon, new Color(244, 214, 172), 0.45f), look.Horizon, 32);
        AddDisc(_toSun, 0.05f, new Color(244, 222, 188), null, 32);
        var planet = Vector3.Normalize(new Vector3(-0.62f, 0.4f, -0.9f));
        AddPlanet(planet, 0.2f, Color.Lerp(look.Accent, look.Zenith, 0.45f), true);
        AddPlanet(Vector3.Normalize(new Vector3(0.75f, 0.5f, -0.65f)), 0.055f, Color.Lerp(look.Horizon, look.Zenith, 0.35f), false);

        Vector3 GetPoint(int side, int ring)
        {
            var angle = side * MathHelper.TwoPi / sides;
            var height = ring * MathHelper.PiOver2 / rings;
            return new Vector3(MathF.Cos(angle) * MathF.Cos(height), MathF.Sin(height), MathF.Sin(angle) * MathF.Cos(height)) * 10;
        }

        Color GetColor(int ring)
        {
            return Color.Lerp(look.Horizon, look.Zenith, MathF.Pow(MathHelper.Clamp(ring / (float)rings, 0, 1), 0.6f));
        }
    }

    private void AddDisc(Vector3 way, float size, Color color, Color? border, int sides)
    {
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
        var up = Vector3.Cross(right, way);
        for (var i = 0; i < sides; i++)
        {
            _sky.Add(way * 10, color, GetPoint(i), border ?? color, GetPoint(i + 1), border ?? color);
        }

        Vector3 GetPoint(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return (way + (((right * MathF.Cos(angle)) + (up * MathF.Sin(angle))) * size)) * 10;
        }
    }

    private void AddPlanet(Vector3 way, float size, Color color, bool hasRing)
    {
        var right = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
        var up = Vector3.Cross(right, way);
        var light = new Vector2(Vector3.Dot(_toSun, right), Vector3.Dot(_toSun, up));
        light = light == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(light);
        const int count = 26;
        for (var y = -count; y < count; y++)
        {
            for (var x = -count; x < count; x++)
            {
                var (a, b, c, d) = (new Vector2(x, y) / count, new Vector2(x + 1, y) / count, new Vector2(x + 1, y + 1) / count, new Vector2(x, y + 1) / count);
                if (((a + c) / 2).Length() < 0.985f)
                {
                    _sky.Add(Place(a), GetColor(a), Place(b), GetColor(b), Place(c), GetColor(c));
                    _sky.Add(Place(a), GetColor(a), Place(c), GetColor(c), Place(d), GetColor(d));
                }
            }
        }

        if (!hasRing)
        {
            return;
        }

        var ring = Color.Lerp(color, _zone.Look.Horizon, 0.5f);
        for (var i = 0; i < 72; i++)
        {
            // leaves out the part of the ring that is behind the planet
            var (from, to) = (GetRing(i, 1.35f), GetRing(i + 1, 1.35f));
            var (farFrom, farTo) = (GetRing(i, 1.85f), GetRing(i + 1, 1.85f));
            if (i is > 36 and < 72 && (from.Length() < 1 || to.Length() < 1))
            {
                continue;
            }

            _sky.Add(Place(from), ring, Place(to), ring, Place(farTo), color);
            _sky.Add(Place(from), ring, Place(farTo), color, Place(farFrom), color);
        }

        static Vector2 GetRing(int index, float length)
        {
            var angle = -index * MathHelper.TwoPi / 72;
            var point = new Vector2(MathF.Cos(angle) * length, MathF.Sin(angle) * length * 0.26f);
            return Vector2.Transform(point, Matrix.CreateRotationZ(0.35f));
        }

        Vector3 Place(Vector2 point)
        {
            // rounds the edge of the squares
            var length = point.Length();
            point = length is > 0.94f and < 1.1f ? point / length : point;
            return (way + (((right * point.X) + (up * point.Y)) * size)) * 10;
        }

        Color GetColor(Vector2 point)
        {
            var height = MathF.Sqrt(MathF.Max(0, 1 - point.LengthSquared()));
            var shade = MathHelper.Clamp((Vector2.Dot(point, light) * 0.75f) + (height * 0.5f) + 0.15f, 0.06f, 1);
            var bands = 1 + (0.1f * MathF.Sin((point.Y * 15) + (1.4f * MathF.Sin(point.X * 3))));
            return Color.Lerp(_zone.Look.Zenith, new Color(color.ToVector3() * bands), shade);
        }
    }

    private void BuildGround()
    {
        if (_zone.Ground is null)
        {
            return;
        }

        var (min, max) = _zone.Extent;
        var (width, depth) = ((int)((max.X - min.X) / Cell), (int)((max.Y - min.Y) / Cell));
        var points = new Vector3[width + 1, depth + 1];
        var colors = new Color[width + 1, depth + 1];
        Parallel.For(0, width + 1, x =>
        {
            for (var z = 0; z <= depth; z++)
            {
                var place = new Vector2(min.X + (x * Cell), min.Y + (z * Cell));
                points[x, z] = new Vector3(place.X, _zone.GetGround(place.X, place.Y), place.Y);
                if (!float.IsInfinity(points[x, z].Y))
                {
                    colors[x, z] = GetGroundColor(points[x, z]);
                }
            }
        });
        for (var x = 0; x < width; x++)
        {
            for (var z = 0; z < depth; z++)
            {
                Vector3[] corners = [points[x, z], points[x + 1, z], points[x + 1, z + 1], points[x, z + 1]];
                Color[] tints = [colors[x, z], colors[x + 1, z], colors[x + 1, z + 1], colors[x, z + 1]];
                var there = corners.Count(corner => !float.IsInfinity(corner.Y));
                if (there == 4)
                {
                    AddSoil(corners[0], tints[0], corners[1], tints[1], corners[2], tints[2]);
                    AddSoil(corners[0], tints[0], corners[2], tints[2], corners[3], tints[3]);
                }
                else if (there > 0)
                {
                    BuildEdge(corners, tints);
                }
            }
        }
    }

    private void AddSoil(Vector3 a, Color first, Vector3 b, Color second, Vector3 c, Color third)
    {
        _soil.Add(a, first, GetGrain(a), b, second, GetGrain(b), c, third, GetGrain(c));
    }

    /// <summary>
    /// Lets the border of an island go down to a point under it.
    /// </summary>
    private void BuildEdge(Vector3[] corners, Color[] tints)
    {
        var solid = corners.Where(corner => !float.IsInfinity(corner.Y)).Aggregate(Vector3.Zero, (sum, corner) => sum + corner) / corners.Count(corner => !float.IsInfinity(corner.Y));
        var middle = new Vector3((corners[0].X + corners[2].X) / 2, solid.Y, (corners[0].Z + corners[2].Z) / 2);
        // points away from the land, so that the rocks under the border follow any shape
        var away = (middle - solid) with { Y = 0 };
        away = away.LengthSquared() < 0.0001f ? Vector3.Right : Vector3.Normalize(away);
        for (var i = 0; i < 4; i++)
        {
            if (float.IsInfinity(corners[i].Y))
            {
                corners[i] = new Vector3(MathHelper.Lerp(corners[i].X, solid.X, 0.5f), solid.Y - 1.6f + Noise(corners[i].X, corners[i].Z), MathHelper.Lerp(corners[i].Z, solid.Z, 0.5f));
                tints[i] = new Color(_zone.Look.Slope.ToVector3() * 0.6f);
            }
        }

        AddSoil(corners[0], tints[0], corners[1], tints[1], corners[2], tints[2]);
        AddSoil(corners[0], tints[0], corners[2], tints[2], corners[3], tints[3]);
        // hangs the rocks of the underside from the border
        var flat = middle - (away * 0.8f);
        var side = new Vector3(-away.Z, 0, away.X) * 2.4f;
        var tip = flat - (away * 13) + new Vector3(0, -17 - (5 * Noise(middle.X * 2, middle.Z)), 0);
        var (top, dark) = (new Color(_zone.Look.Slope.ToVector3() * (0.5f + (0.1f * Noise(middle.Z, middle.X)))), new Color(_zone.Look.Slope.ToVector3() * 0.22f));
        _ground.Add(flat + side + new Vector3(0, -0.8f, 0), top, flat - side + new Vector3(0, -0.8f, 0), top, tip, dark);
    }

    private Color GetGroundColor(Vector3 point)
    {
        const float step = 0.6f;
        var x = Get(point.X + step, point.Z) - Get(point.X - step, point.Z);
        var z = Get(point.X, point.Z + step) - Get(point.X, point.Z - step);
        var normal = Vector3.Normalize(new Vector3(-x, 2 * step, -z));
        var look = _zone.Look;
        var steep = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((0.86f - normal.Y) / 0.3f, 0, 1));
        var color = Vector3.Lerp(look.Ground.ToVector3(), look.Slope.ToVector3(), steep);
        if (_zone.Ice?.Invoke(point.X, point.Z) == true)
        {
            // shows the ice with a cold color and long soft lines
            color = new Vector3(0.5f, 0.66f, 0.78f) * (1 + (0.07f * MathF.Sin((point.X * 0.7f) + (point.Z * 0.45f))));
        }

        else
        {
            // changes the color of the flat ground in large soft spots, and shows the way as worn earth
            var spot = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((Noise((point.X * 0.21f) + 3, point.Z * 0.24f) * 1.6f) + 0.3f, 0, 1));
            color = Vector3.Lerp(color, Vector3.Lerp(look.Ground.ToVector3() * 0.8f, look.Accent.ToVector3(), 0.12f), spot * (1 - steep) * 0.55f);
            var edge = 1.7f + (0.8f * Noise(point.X * 0.9f, point.Z * 0.9f));
            var worn = MathHelper.SmoothStep(1, 0, MathHelper.Clamp((Scenery.GetWayDistance(_zone, point) - edge) / 1.5f, 0, 1));
            color = Vector3.Lerp(color, Vector3.Lerp(look.Ground.ToVector3() * 1.14f, look.Slope.ToVector3() * 1.2f, 0.55f), worn * (1 - steep) * 0.75f);
        }

        // draws the layers of the rock on a cliff, and spots on the flat ground
        color *= 1 + (steep * 0.13f * MathF.Sin(point.Y * 2.1f)) + ((1 - steep) * 0.09f * Noise(point.X * 0.5f, point.Z * 0.5f));
        return Light(color, point, normal);

        float Get(float px, float pz)
        {
            var height = _zone.GetGround(px, pz);
            return float.IsInfinity(height) ? point.Y : height;
        }
    }

    private Color Light(Vector3 color, Vector3 point, Vector3 normal)
    {
        var sun = MathF.Max(0, Vector3.Dot(normal, _toSun));
        if (sun > 0 && _zone.GetFreeWay(point + (normal * 0.12f), _toSun, 34) < 33.9f)
        {
            sun *= 0.12f;
        }

        // darkens the ground near the foot of a block, where less light arrives
        var near = 1f;
        foreach (var block in _zone.Blocks)
        {
            if (!IsFixed(block) || point.Y >= block.Box.Max.Y - 0.1f || point.Y < block.Box.Min.Y - 1)
            {
                continue;
            }

            var closest = Vector3.Clamp(point, block.Box.Min, block.Box.Max);
            near = MathF.Min(near, 0.62f + (0.38f * MathF.Min(1, Vector3.Distance(closest, point) / 1.8f)));
        }

        var light = (_ambient * near * (0.8f + (0.2f * normal.Y))) + (_zone.Look.Sun * (sun * 1.25f));
        foreach (var (place, tint, reach) in _zone.Lights)
        {
            var distance = Vector3.Distance(place, point);
            if (distance < reach)
            {
                light += tint.ToVector3() * (0.9f * MathF.Pow(1 - (distance / reach), 2));
            }
        }

        return new Color(Vector3.Clamp(color * light * 1.12f, Vector3.Zero, Vector3.One));
    }

    /// <summary>
    /// Tells if a block never goes away and never appears.
    /// </summary>
    private static bool IsFixed(Block block)
    {
        return block.Gate is null && block.Needs is null;
    }

    private void BuildTree(Vector3 foot, float size, TreeKind kind)
    {
        var random = new Random((int)(foot.X * 90) + (int)(foot.Z * 7));
        var turn = random.NextSingle() * MathHelper.TwoPi;
        switch (kind)
        {
            case TreeKind.Palm:
                var bark = new Vector3(0.56f, 0.43f, 0.32f);
                var lean = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * (size * 0.12f);
                var top = foot + new Vector3(0, size * 0.92f, 0) + lean;
                AddTrunk(foot, foot + new Vector3(0, size * 0.5f, 0) + (lean * 0.3f), 0.3f, 0.23f, bark);
                AddTrunk(foot + new Vector3(0, size * 0.5f, 0) + (lean * 0.3f), top, 0.23f, 0.17f, bark);
                for (var i = 0; i < 8; i++)
                {
                    AddLeaf(top, turn + (i * MathHelper.TwoPi / 8), size * 0.52f, new Vector3(0.36f, 0.56f, 0.3f) * (0.9f + (0.2f * random.NextSingle())));
                }

                break;
            case TreeKind.Willow:
                AddTrunk(foot, foot + new Vector3(0, size * 0.6f, 0), 0.34f, 0.24f, new Vector3(0.38f, 0.32f, 0.29f));
                AddBlob(foot + new Vector3(0, size * 0.78f, 0), new Vector3(size * 0.34f, size * 0.26f, size * 0.34f), new Vector3(0.34f, 0.48f, 0.34f), 0);
                AddBlob(foot + new Vector3(MathF.Cos(turn) * size * 0.2f, size * 0.62f, MathF.Sin(turn) * size * 0.2f), new Vector3(size * 0.24f, size * 0.2f, size * 0.24f), new Vector3(0.3f, 0.43f, 0.31f), 0);
                break;
            case TreeKind.Pine:
                AddTrunk(foot, foot + new Vector3(0, size * 0.3f, 0), 0.26f, 0.22f, new Vector3(0.4f, 0.32f, 0.28f));
                for (var i = 0; i < 3; i++)
                {
                    var wide = size * (0.27f - (0.065f * i));
                    var place = foot + new Vector3(0, size * (0.2f + (0.24f * i)), 0);
                    AddCone(place, new Vector3(wide, size * 0.36f, wide), new Vector3(0.24f, 0.4f, 0.36f), new Vector3(0.7f, 0.75f, 0.8f), 8, turn + i);
                }

                break;
            default:
                AddTrunk(foot, foot + new Vector3(0, size * 0.7f, 0), 0.3f, 0.16f, new Vector3(0.36f, 0.33f, 0.46f));
                var glow = random.Next(3) switch { 0 => new Vector3(0.36f, 0.62f, 0.66f), 1 => new Vector3(0.5f, 0.46f, 0.72f), _ => new Vector3(0.3f, 0.6f, 0.52f) };
                AddBlob(foot + new Vector3(0, size * 0.78f, 0), new Vector3(size * 0.3f, size * 0.17f, size * 0.3f), glow, 0.75f);
                AddBlob(foot + new Vector3(MathF.Cos(turn) * size * 0.17f, size * 0.55f, MathF.Sin(turn) * size * 0.17f), new Vector3(size * 0.15f, size * 0.09f, size * 0.15f), glow, 0.75f);
                break;
        }
    }

    private void AddTrunk(Vector3 from, Vector3 to, float wide, float thin, Vector3 color)
    {
        const int sides = 6;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (GetWay(i), GetWay(i + 1));
            var (dark, light) = (Shade(color, a), Shade(color, b));
            _ground.Add(from + (a * wide), dark, from + (b * wide), light, to + (b * thin), light);
            _ground.Add(from + (a * wide), dark, to + (b * thin), light, to + (a * thin), dark);
        }

        static Vector3 GetWay(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        }
    }

    /// <summary>
    /// Adds a leaf of a palm, which goes up a little and then hangs down.
    /// </summary>
    private void AddLeaf(Vector3 foot, float angle, float length, Vector3 color)
    {
        var way = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        var side = new Vector3(-way.Z, 0, way.X) * (length * 0.15f);
        var (middle, tip) = (foot + (way * length * 0.55f) + new Vector3(0, length * 0.16f, 0), foot + (way * length) - new Vector3(0, length * 0.32f, 0));
        var (bright, dark) = (Shade(color, Vector3.Up), Shade(color * 0.72f, Vector3.Up));
        foreach (var half in new[] { side, -side })
        {
            var edge = middle + half - new Vector3(0, length * 0.05f, 0);
            _ground.Add(foot, dark, middle, bright, edge, dark);
            _ground.Add(middle, bright, tip, dark, edge, dark);
        }
    }

    /// <summary>
    /// Adds a round body. A glow of 1 makes it shine by itself.
    /// </summary>
    private void AddBlob(Vector3 center, Vector3 size, Vector3 color, float glow)
    {
        const int sides = 9;
        const int rows = 5;
        for (var row = 0; row < rows; row++)
        {
            for (var side = 0; side < sides; side++)
            {
                var (a, b, c, d) = (GetWay(side, row), GetWay(side + 1, row), GetWay(side + 1, row + 1), GetWay(side, row + 1));
                _ground.Add(center + (a * size), GetColor(a), center + (b * size), GetColor(b), center + (c * size), GetColor(c));
                _ground.Add(center + (a * size), GetColor(a), center + (c * size), GetColor(c), center + (d * size), GetColor(d));
            }
        }

        Vector3 GetWay(int side, int row)
        {
            var (angle, height) = (side * MathHelper.TwoPi / sides, (row / (float)rows * MathHelper.Pi) - MathHelper.PiOver2);
            return new Vector3(MathF.Cos(angle) * MathF.Cos(height), MathF.Sin(height), MathF.Sin(angle) * MathF.Cos(height));
        }

        Color GetColor(Vector3 way)
        {
            return Color.Lerp(Shade(color, way), new Color(color * (0.85f + (0.25f * way.Y))), glow);
        }
    }

    private void AddCone(Vector3 foot, Vector3 size, Vector3 color, Vector3 topColor, int sides, float turn)
    {
        var top = foot + new Vector3(0, size.Y, 0);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (GetWay(i), GetWay(i + 1));
            var normal = Vector3.Normalize(((a + b) / 2) + new Vector3(0, 0.5f, 0));
            var (low, high) = (Shade(color, normal), Shade(topColor, normal));
            _ground.Add(foot + (a * size), low, foot + (b * size), low, top, high);
            _ground.Add(foot + (a * size), new Color(color * _ambient * 0.5f), foot + (b * size), new Color(color * _ambient * 0.5f), foot, new Color(color * _ambient * 0.4f));
        }

        Vector3 GetWay(int index)
        {
            var angle = turn + (index * MathHelper.TwoPi / sides);
            return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        }
    }

    private Color Shade(Vector3 color, Vector3 normal)
    {
        return new Color(Vector3.Clamp(color * ((_ambient * (0.8f + (0.2f * normal.Y))) + (_zone.Look.Sun * MathF.Max(0, Vector3.Dot(normal, _toSun)))) * 1.12f, Vector3.Zero, Vector3.One));
    }

    private void BuildBlock(Block block)
    {
        var (min, max) = (block.Box.Min, block.Box.Max);
        var size = max - min;
        var color = block.Color.ToVector3();
        var isRock = block.Stuff == Stuff.Rock;
        var count = new Point(Math.Max(1, (int)(size.X / 1.6f)), Math.Max(1, (int)(size.Z / 1.6f)));
        for (var x = 0; x < count.X; x++)
        {
            for (var z = 0; z < count.Y; z++)
            {
                // sets large plates apart by their shade
                var plate = isRock ? 1 + (0.08f * Noise(min.X + x, min.Z + z)) : 1 + ((((x / 2) + (z / 2)) % 2 == 0 ? 0.035f : -0.035f) + (0.02f * Noise(x * 3, z * 5)));
                var tint = color * 1.12f * plate;
                if (block.Stuff == Stuff.Deck && size.X > 11 && size.Z > 11)
                {
                    tint = GetPlateColor(tint, x, z, count);
                }

                // lays one plate of the picture on each plate of the deck, so that their seams meet
                AddFace(GetTop(x, z), GetTop(x + 1, z), GetTop(x + 1, z + 1), GetTop(x, z + 1), Vector3.Up, tint, tint, isRock, new(x, z));
            }
        }

        // makes the foot of a rock wider than its top, but keeps the top where the hero walks
        var wide = isRock ? 0.16f : 0;
        foreach (var normal in new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward })
        {
            var side = new Vector3(-normal.Z, 0, normal.X);
            var width = MathF.Abs(Vector3.Dot(size, side));
            var center = new Vector3((min.X + max.X) / 2, 0, (min.Z + max.Z) / 2) + (normal * MathF.Abs(Vector3.Dot(size, normal)) / 2);
            var columns = Math.Max(1, (int)(width / 2.2f));
            var rows = Math.Max(1, (int)MathF.Ceiling(size.Y / 1.5f));
            for (var column = 0; column < columns; column++)
            {
                for (var row = 0; row < rows; row++)
                {
                    var band = isRock ? 1 + (0.12f * MathF.Sin((max.Y - (row * 1.5f)) * 1.9f)) : 0.9f - (0.05f * ((column + row) % 2));
                    var (dark, darker) = (1 - (0.35f * row / rows), 1 - (0.35f * (row + 1) / rows));
                    AddFace(GetSide(column, row), GetSide(column + 1, row), GetSide(column + 1, row + 1), GetSide(column, row + 1), normal, color * band * dark, color * band
                        * darker, isRock, new(column, row));
                }
            }

            Vector3 GetSide(int column, int row)
            {
                var down = row / (float)rows;
                var spread = isRock && row > 0 ? wide * size.Y * 0.35f * down * (1 + (0.7f * Noise((column * 2) + min.X, row + min.Z))) : 0;
                var along = ((column / (float)columns) - 0.5f) * (width + (2 * spread));
                return center + (side * along) + (normal * spread) + new Vector3(0, max.Y - (down * size.Y), 0);
            }

            if (!isRock)
            {
                // runs a colored strip along the edge, so that the end of a deck is easy to see
                var strip = block.Stuff == Stuff.Deck ? _zone.Look.Accent.ToVector3() * 0.85f : color * 1.25f;
                var (low, high) = (new Vector3(0, max.Y - 0.32f, 0) + (normal * 0.07f), new Vector3(0, max.Y - 0.06f, 0) + (normal * 0.07f));
                AddFace(center + (side * width / 2) + high, center - (side * width / 2) + high, center - (side * width / 2) + low, center + (side * width / 2) + low, normal,
                    strip, strip * 0.8f, false, null);
            }
        }

        if (block.Stuff == Stuff.Wall && size.Y > 2.4f && MathF.Min(size.X, size.Z) > 3)
        {
            BuildFront(min, max, color);
        }

        if (_zone.Ground is null && block.Stuff == Stuff.Deck)
        {
            BuildHull(min, max, color * 0.55f);
        }

        Vector3 GetTop(int x, int z)
        {
            return new Vector3(MathHelper.Lerp(min.X, max.X, x / (float)count.X), max.Y, MathHelper.Lerp(min.Z, max.Z, z / (float)count.Y));
        }
    }

    /// <summary>
    /// Paints a large deck: a lane through its middle, a colored line on both sides of it, and dark grids beside.
    /// Colors the plates themselves, because a picture laid over them would flicker from far away.
    /// </summary>
    private Vector3 GetPlateColor(Vector3 color, int x, int z, Point count)
    {
        var fromLane = MathF.Abs(x + 0.5f - (count.X / 2f));
        if (fromLane < 2)
        {
            return color * (z % 6 == 0 ? 1.16f : 1.07f);
        }

        if (fromLane < 3)
        {
            return Vector3.Lerp(color, _zone.Look.Accent.ToVector3(), 0.2f);
        }

        if (x == 0 || z == 0 || x == count.X - 1 || z == count.Y - 1)
        {
            return color * 0.74f;
        }

        // groups the grids by two, so that they look like covers and not like stains
        var random = MathF.Abs(MathF.Sin((x / 2 * 12.9f) + (z / 2 * 78.2f) + count.X)) * 43758.5f % 1;
        return random < 0.13f ? color * 0.76f : random > 0.88f ? color * 0.9f : color;
    }

    /// <summary>
    /// Gives a house a door, windows with a warm light, and beams at its corners.
    /// </summary>
    private void BuildFront(Vector3 min, Vector3 max, Vector3 color)
    {
        var center = (min + max) / 2;
        // counts from the ground, because the walls go into it
        var foot = MathF.Max(min.Y, _zone.Ground is null ? min.Y : _zone.GetGround(center.X, center.Z));
        var height = max.Y - foot;
        var (dark, light) = (color * 0.55f, new Vector3(0.93f, 0.74f, 0.45f));
        foreach (var x in new[] { min.X, max.X })
        {
            foreach (var z in new[] { min.Z, max.Z })
            {
                AddBox(new(x, foot - 0.5f, z), new(0.42f, height + 0.5f, 0.42f), dark, dark);
            }
        }

        foreach (var normal in new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward })
        {
            var side = new Vector3(-normal.Z, 0, normal.X);
            var width = MathF.Abs(Vector3.Dot(max - min, side));
            var wall = new Vector3(center.X, foot, center.Z) + (normal * MathF.Abs(Vector3.Dot(max - min, normal)) / 2);
            var spots = Math.Max(1, (int)(width / 2.3f));
            for (var i = 0; i < spots; i++)
            {
                var place = wall + (side * (((i + 0.5f) / spots) - 0.5f) * width);
                if (i == spots / 2 && normal.Z != 0 && height > 2.2f)
                {
                    AddPanel(place, normal, 1.35f, MathF.Min(2.3f, height * 0.75f), 0, dark, 0.12f);
                    AddPanel(place, normal, 1.05f, MathF.Min(2.1f, height * 0.68f), 0, color * 0.8f, 0.18f);
                    AddPanel(place + (side * 0.32f), normal, 0.12f, 0.12f, 1, light, 0.24f);
                    continue;
                }

                AddPanel(place, normal, 1.2f, 1, height * 0.42f, dark, 0.12f);
                AddPanel(place, normal, 0.96f, 0.76f, (height * 0.42f) + 0.12f, light, 0.18f, true);
                AddPanel(place, normal, 0.08f, 0.76f, (height * 0.42f) + 0.12f, dark, 0.22f);
            }
        }

        void AddPanel(Vector3 place, Vector3 normal, float width, float tall, float up, Vector3 tint, float thick, bool isLit = false)
        {
            var size = new Vector3(normal.X != 0 ? thick : width, tall, normal.Z != 0 ? thick : width);
            if (!isLit)
            {
                AddBox(place + new Vector3(0, up, 0), size, tint * 0.9f, tint);
                return;
            }

            var side = new Vector3(-normal.Z, 0, normal.X) * (width / 2);
            var (low, high) = (place + (normal * thick / 2) + new Vector3(0, up, 0), place + (normal * thick / 2) + new Vector3(0, up + tall, 0));
            var (dim, glow) = (new Color(tint * 0.72f), new Color(tint * 0.95f));
            _ground.Add(low - side, dim, low + side, dim, high + side, glow);
            _ground.Add(low - side, dim, high + side, glow, high - side, glow);
        }
    }

    /// <summary>
    /// Draws the body under a deck that floats.
    /// </summary>
    private void BuildHull(Vector3 min, Vector3 max, Vector3 color)
    {
        var center = (min + max) / 2;
        var depth = MathF.Min(max.X - min.X, max.Z - min.Z) * 0.32f;
        Vector3[] top = [min, new(max.X, min.Y, min.Z), new(max.X, min.Y, max.Z), new(min.X, min.Y, max.Z)];
        Vector3[] low = [.. top.Select(corner => new Vector3(MathHelper.Lerp(center.X, corner.X, 0.5f), min.Y - depth, MathHelper.Lerp(center.Z, corner.Z, 0.5f)))];
        var tip = new Vector3(center.X, min.Y - (depth * 1.9f), center.Z);
        for (var i = 0; i < 4; i++)
        {
            var next = (i + 1) % 4;
            var normal = Vector3.Normalize(((top[i] + top[next]) / 2) - center - new Vector3(0, 1, 0));
            var (light, dark) = (new Color(color * _ambient), new Color(color * _ambient * 0.5f));
            _ground.Add(top[i], light, top[next], light, low[next], dark);
            _ground.Add(top[i], light, low[next], dark, low[i], dark);
            _ground.Add(low[i], dark, low[next], dark, tip, new Color(_zone.Look.Accent.ToVector3() * (0.5f + (0.1f * normal.X))));
        }
    }

    private void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector3 high, Vector3 low, bool isRock, Point? plate)
    {
        var (first, second, third, fourth) = (Light(high, a, normal), Light(high, b, normal), Light(low, c, normal), Light(low, d, normal));
        if (isRock)
        {
            AddSoil(a, first, b, second, c, third);
            AddSoil(a, first, c, third, d, fourth);
        }
        else if (plate is { } cell)
        {
            // has two plates in each direction of the picture
            var (left, top) = (cell.X / 2f, cell.Y / 2f);
            var (nearLeft, nearRight, farRight, farLeft) = (new Vector2(left, top), new Vector2(left + 0.5f, top), new Vector2(left + 0.5f, top + 0.5f),
                new Vector2(left, top + 0.5f));
            _plates.Add(a, first, nearLeft, b, second, nearRight, c, third, farRight);
            _plates.Add(a, first, nearLeft, c, third, farRight, d, fourth, farLeft);
        }
        else
        {
            _ground.Add(a, first, b, second, c, third);
            _ground.Add(a, first, c, third, d, fourth);
        }
    }

    private void AddBox(Vector3 foot, Vector3 size, Vector3 color, Vector3 topColor)
    {
        var (min, max) = (foot - new Vector3(size.X / 2, 0, size.Z / 2), foot + new Vector3(size.X / 2, size.Y, size.Z / 2));
        Vector3[] corners = [new(min.X, 0, min.Z), new(max.X, 0, min.Z), new(max.X, 0, max.Z), new(min.X, 0, max.Z)];
        Vector3[] normals = [Vector3.Forward, Vector3.Right, Vector3.Backward, Vector3.Left];
        var (low, high) = (new Vector3(0, min.Y, 0), new Vector3(0, max.Y, 0));
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % 4]);
            var light = _ambient + (_zone.Look.Sun * MathF.Max(0, Vector3.Dot(normals[i], _toSun)));
            var (bright, dark) = (new Color(topColor * light), new Color(color * light));
            _ground.Add(a + high, bright, b + high, bright, b + low, dark);
            _ground.Add(a + high, bright, b + low, dark, a + low, dark);
        }

        var top = new Color(topColor * (_ambient + (_zone.Look.Sun * MathF.Max(0, _toSun.Y))));
        _ground.Add(corners[0] + high, corners[1] + high, corners[2] + high, top);
        _ground.Add(corners[0] + high, corners[2] + high, corners[3] + high, top);
    }

    /// <summary>
    /// Builds a tower of the city, or a chimney of the factory, far from the way.
    /// </summary>
    private void BuildTower(Vector3 place, float size, int kind)
    {
        var random = new Random((int)(place.X * 100) + (int)place.Z);
        var wide = 9 + (random.NextSingle() * 9);
        var look = _zone.Look;
        var wall = Vector3.Lerp(look.Zenith.ToVector3(), new Vector3(0.62f, 0.58f, 0.7f), kind == 2 ? 0.6f : 0.25f);
        var foot = place;
        var parts = 3 + random.Next(2);
        for (var i = 0; i < parts; i++)
        {
            var height = size / parts;
            AddBox(foot, new Vector3(wide, height, wide), wall * (0.55f + (0.2f * i / parts)), wall);
            // lights a few rows of windows
            for (var row = 1; row < height / 3.2f; row++)
            {
                if (random.NextSingle() < 0.45f)
                {
                    var toWay = place.X > 0 ? -1 : 1;
                    var x = foot.X + (toWay * ((wide / 2) + 0.1f));
                    var (from, to) = (foot.Z - (wide * 0.38f), foot.Z - (wide * 0.38f) + (wide * 0.76f * (0.3f + (0.7f * random.NextSingle()))));
                    var y = foot.Y + (row * 3.2f);
                    var glow = new Color(Vector3.Lerp(look.Accent.ToVector3(), look.Horizon.ToVector3(), 0.3f) * 0.85f);
                    _ground.Add(new(x, y, from), new(x, y, to), new(x, y + 0.9f, to), glow);
                    _ground.Add(new(x, y, from), new(x, y + 0.9f, to), new(x, y + 0.9f, from), glow);
                }
            }

            foot.Y += height;
            wide *= 0.68f;
        }
    }

    private void BuildRail(Rail rail)
    {
        var color = _zone.Look.Accent.ToVector3();
        for (var i = 0; i + 2 < rail.Points.Count; i += 2)
        {
            var (from, to) = (rail.Points[i], rail.Points[i + 2]);
            var side = Vector3.Normalize(Vector3.Cross(to - from, Vector3.Up)) * 0.13f;
            var down = new Vector3(0, -0.26f, 0);
            var (top, wall) = (new Color(color * 0.95f), new Color(color * 0.55f));
            AddQuad(from - side, from + side, to + side, to - side, top);
            AddQuad(from + side, from + side + down, to + side + down, to + side, wall);
            AddQuad(from - side, from - side + down, to - side + down, to - side, wall);
            if (i % 16 == 0)
            {
                // holds the rail with a small motor
                AddBox(from + new Vector3(0, -1.1f, 0), new Vector3(0.8f, 0.8f, 0.8f), new Vector3(0.24f, 0.24f, 0.34f), new Vector3(0.38f, 0.38f, 0.48f));
            }
        }

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            _ground.Add(a, b, c, tint);
            _ground.Add(a, c, d, tint);
        }
    }

    /// <summary>
    /// Adds the models that dress the world to its mesh, with the light of the world.
    /// </summary>
    private void BuildProps(string folder)
    {
        var models = _zone.Props.Select(prop => prop.Model).Distinct().AsParallel().ToDictionary(name => name, name => PropModel.Load(folder, name));
        foreach (var prop in _zone.Props)
        {
            var matrix = Matrix.CreateScale(prop.Size) * Matrix.CreateRotationY(prop.Turn) * Matrix.CreateTranslation(prop.Place);
            var glow = Vector3.Zero;
            foreach (var (place, tint, reach) in _zone.Lights)
            {
                glow += tint.ToVector3() * (0.9f * MathF.Pow(1 - MathF.Min(1, Vector3.Distance(place, prop.Place) / reach), 2));
            }

            foreach (var face in models[prop.Model].Faces)
            {
                var (a, b, c) = (Vector3.Transform(face.A, matrix), Vector3.Transform(face.B, matrix), Vector3.Transform(face.C, matrix));
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.LengthSquared() < 0.0000001f)
                {
                    continue;
                }

                normal.Normalize();
                // brings the strong colors of the packs near to the ones of the world
                var gray = Vector3.Dot(face.Color, new Vector3(0.3f, 0.59f, 0.11f));
                var color = Vector3.Lerp(Vector3.Lerp(face.Color, new Vector3(gray), 0.22f), _zone.Look.Ground == Color.White ? _zone.Look.Horizon.ToVector3() : _zone.Look.Ground.ToVector3(), 0.14f);
                if (_zone.Weather == Weather.Snow)
                {
                    color = Vector3.Lerp(color, new Vector3(0.76f, 0.8f, 0.87f), MathHelper.SmoothStep(0, 0.92f, MathHelper.Clamp((normal.Y - 0.2f) / 0.35f, 0, 1)));
                }

                _ground.Add(a, GetColor(a, normal, color), b, GetColor(b, normal, color), c, GetColor(c, normal, color));
            }

            Color GetColor(Vector3 point, Vector3 normal, Vector3 color)
            {
                // is darker at the foot, which sets the thing on the ground
                var low = 0.68f + (0.32f * MathHelper.Clamp((point.Y - prop.Place.Y) / 1.1f, 0, 1));
                return new Color((Shade(color, normal).ToVector3() + (color * glow)) * low);
            }
        }
    }

    /// <summary>
    /// Builds a platform that floats far from the way.
    /// </summary>
    private void BuildIsland(Vector3 place, float size)
    {
        var half = new Vector3(size, 0, size);
        AddBox(place - new Vector3(0, 1.4f, 0), new Vector3(size * 2, 1.4f, size * 2), new Vector3(0.36f, 0.35f, 0.44f), new Vector3(0.5f, 0.49f, 0.58f));
        AddBox(place - new Vector3(0, 0.5f, 0), new Vector3((size * 2) + 0.3f, 0.3f, (size * 2) + 0.3f), _zone.Look.Accent.ToVector3() * 0.8f, _zone.Look.Accent.ToVector3() * 0.8f);
        BuildHull(place - half - new Vector3(0, 1.4f, 0), place + half, new Vector3(0.4f, 0.38f, 0.48f));
    }

    private void BuildPlants()
    {
        if (_zone.Ground is null)
        {
            return;
        }

        var random = new Random(9);
        var (min, max) = _zone.Extent;
        // follows the size of the world, so that the grass is as thick in a large one
        var count = (int)((max.X - min.X) * (max.Y - min.Y) * (_zone.Weather switch
        {
            Weather.Snow => 0.04f,
            Weather.Clear when min.Y < -100 => 0.09f,
            Weather.Sun => 0.16f,
            Weather.Embers => 0.05f,
            _ => 0.42f
        }));
        for (var i = 0; i < count; i++)
        {
            var place = _zone.Drop(MathHelper.Lerp(min.X, max.X, random.NextSingle()), MathHelper.Lerp(min.Y, max.Y, random.NextSingle()));
            var isFree = !float.IsInfinity(place.Y) && place.Y < _zone.Arena.Y + 8 && _zone.Ice?.Invoke(place.X, place.Z) != true && !_zone.IsTooSteep(place, Vector3.Right, 0.7f) && !_zone.IsTooSteep(place, Vector3.Forward, 0.7f)
                && !_zone.Blocks.Exists(block => Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < 0.6f);
            if (!isFree || place.Y < (_zone.Water is { Gate: null } water ? water.Level + 0.4f : -99) || Scenery.GetWayDistance(_zone, place) < 1.4f)
            {
                continue;
            }

            // grows less grass far from the way, where nobody looks at it from near
            if (Scenery.GetWayDistance(_zone, place) > 22 && i % 4 != 0)
            {
                continue;
            }

            var size = 0.5f + random.NextSingle();
            if (i % 41 == 0 && Vector3.Distance(place, _zone.Arena) > _zone.ArenaRadius)
            {
                // grows a few crystals, which have the color of the world
                AddSpike(place, new Vector3(0.28f, 1.3f * size, 0.28f), _zone.Look.Accent.ToVector3() * 0.75f, (random.NextSingle() - 0.5f) * 0.6f);
                AddSpike(place + new Vector3(0.3f, 0, 0.1f), new Vector3(0.2f, 0.8f * size, 0.2f), _zone.Look.Accent.ToVector3() * 0.6f, 0.4f);
                continue;
            }

            for (var blade = 0; blade < 6; blade++)
            {
                var angle = random.NextSingle() * MathHelper.TwoPi;
                var spread = 0.1f + (0.5f * random.NextSingle());
                var foot = place + new Vector3(MathF.Cos(angle) * spread, -0.05f, MathF.Sin(angle) * spread);
                AddBlade(foot, new Vector3(0.09f, 0.42f * size, 0.09f), _zone.Look.Ground.ToVector3() * (0.85f + (0.4f * random.NextSingle())), (random.NextSingle() - 0.5f) * 0.9f, angle);
            }
        }
    }

    /// <summary>
    /// Lays small stones, tufts and flowers along the way, where the hero sees the ground from near.
    /// </summary>
    private void BuildLitter()
    {
        if (_zone.Ground is null || _zone.Way.Count < 2)
        {
            return;
        }

        var random = new Random(21);
        var (look, isSnow) = (_zone.Look, _zone.Weather == Weather.Snow);
        var length = 0f;
        for (var i = 0; i + 1 < _zone.Way.Count; i++)
        {
            length += Vector2.Distance(_zone.Way[i], _zone.Way[i + 1]);
        }

        var count = Math.Min(9000, (int)(length * 16));
        for (var i = 0; i < count; i++)
        {
            var index = random.Next(_zone.Way.Count - 1);
            var point = Vector2.Lerp(_zone.Way[index], _zone.Way[index + 1], random.NextSingle());
            var (angle, distance) = (random.NextSingle() * MathHelper.TwoPi, 11 * MathF.Sqrt(random.NextSingle()));
            var place = _zone.Drop(point.X + (MathF.Cos(angle) * distance), point.Y + (MathF.Sin(angle) * distance));
            if (float.IsInfinity(place.Y) || place.Y < (_zone.Water?.LowLevel ?? -99) + 0.1f || _zone.Ice?.Invoke(place.X, place.Z) == true
                || _zone.IsTooSteep(place, Vector3.Right, 0.8f) || _zone.IsTooSteep(place, Vector3.Forward, 0.8f)
                || _zone.Blocks.Exists(block => block.Stuff != Stuff.Hidden && Vector3.Distance(Vector3.Clamp(place, block.Box.Min, block.Box.Max), place) < 0.2f))
            {
                continue;
            }

            var kind = random.NextSingle();
            var isOnWay = Scenery.GetWayDistance(_zone, place) < 1.6f;
            if (kind < 0.62f || isOnWay)
            {
                var size = 0.035f + (0.17f * MathF.Pow(random.NextSingle(), 4));
                AddStone(place, isOnWay ? MathF.Min(size, 0.09f) : size, Vector3.Lerp(look.Slope.ToVector3(), new Vector3(0.62f, 0.6f, 0.62f), 0.2f
                    + (0.4f * random.NextSingle())), random);
            }
            else if (kind < 0.93f || isSnow)
            {
                for (var blade = 0; blade < 5; blade++)
                {
                    var spread = new Vector3(random.NextSingle() - 0.5f, 0, random.NextSingle() - 0.5f) * 0.3f;
                    AddBlade(place + spread, new Vector3(0.035f, 0.14f + (0.16f * random.NextSingle()), 0.035f), look.Ground.ToVector3()
                        * (isSnow ? 0.62f : 0.9f + (0.35f * random.NextSingle())), (random.NextSingle() - 0.5f) * 1.2f, random.NextSingle() * MathHelper.Pi);
                }
            }
            else
            {
                AddFlower(place, 0.07f + (0.05f * random.NextSingle()), Vector3.Lerp(look.Accent.ToVector3(), new Vector3(0.9f, 0.86f, 0.8f), random.NextSingle() * 0.7f));
            }
        }
    }

    private void AddStone(Vector3 place, float size, Vector3 color, Random random)
    {
        const int sides = 6;
        var turn = random.NextSingle() * MathHelper.TwoPi;
        var (wide, deep) = (size * (1 + (0.5f * random.NextSingle())), size * (1 + (0.8f * random.NextSingle())));
        var top = place + new Vector3(0, size * 0.75f, 0);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (GetCorner(i), GetCorner(i + 1));
            var (highA, highB) = (Vector3.Lerp(a, top, 0.38f) + new Vector3(0, size * 0.34f, 0), Vector3.Lerp(b, top, 0.38f) + new Vector3(0, size * 0.34f, 0));
            var side = Vector3.Normalize((((a + b) / 2) - place) with { Y = size * 0.5f });
            var (low, high, roof) = (new Color(Shade(color, side).ToVector3() * 0.72f), Shade(color, side), Shade(color * 1.06f, Vector3.Normalize(side + (Vector3.Up * 2))));
            _ground.Add(a, low, b, low, highB, high);
            _ground.Add(a, low, highB, high, highA, high);
            _ground.Add(highA, roof, highB, roof, top, roof);
        }

        Vector3 GetCorner(int index)
        {
            var angle = turn + (index * MathHelper.TwoPi / sides);
            return place + new Vector3(MathF.Cos(angle) * wide, -0.02f, MathF.Sin(angle) * deep);
        }
    }

    private void AddFlower(Vector3 place, float size, Vector3 color)
    {
        var head = place + new Vector3(0, size * 2.2f, 0);
        AddBlade(place, new Vector3(0.016f, size * 2.2f, 0.016f), new Vector3(0.36f, 0.5f, 0.34f), 0, 0);
        for (var i = 0; i < 5; i++)
        {
            var (angle, wide) = (i * MathHelper.TwoPi / 5, 0.5f);
            var (left, right) = (GetWay(angle - wide), GetWay(angle + wide));
            _ground.Add(head, new Color(color * 0.6f), head + (left * size), Shade(color, Vector3.Up), head + (right * size), Shade(color, Vector3.Up));
        }

        static Vector3 GetWay(float angle)
        {
            return new Vector3(MathF.Cos(angle), 0.35f, MathF.Sin(angle));
        }
    }

    /// <summary>
    /// Adds a blade of grass, which is only two triangles because a world has very many.
    /// </summary>
    private void AddBlade(Vector3 foot, Vector3 size, Vector3 color, float lean, float angle)
    {
        var top = foot + new Vector3(lean * size.Y, size.Y, lean * size.Y * 0.6f);
        var side = new Vector3(MathF.Cos(angle) * size.X, 0, MathF.Sin(angle) * size.Z);
        var across = new Vector3(-side.Z, 0, side.X);
        var (low, high) = (new Color(color * _ambient * 0.85f), new Color(color * 1.1f));
        _ground.Add(foot - side, low, foot + side, low, top, high);
        _ground.Add(foot - across, low, foot + across, low, top, high);
    }

    private void AddSpike(Vector3 foot, Vector3 size, Vector3 color, float lean)
    {
        var top = foot + new Vector3(lean * size.Y, size.Y, lean * size.Y * 0.6f);
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (GetCorner(i), GetCorner(i + 1));
            var shade = 0.7f + (0.3f * MathF.Cos(i * MathHelper.PiOver2));
            _ground.Add(a, new Color(color * _ambient * shade), b, new Color(color * _ambient * shade), top, new Color(color * 1.1f));
        }

        Vector3 GetCorner(int index)
        {
            var angle = index * MathHelper.PiOver2;
            return foot + new Vector3(MathF.Cos(angle) * size.X, 0, MathF.Sin(angle) * size.Z);
        }
    }
}
