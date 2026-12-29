using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace LanternSky;

/// <summary>
/// What stands on the ground of a region: trees, towers, houses and boats.
/// </summary>
public sealed partial class Landscape
{
    private const float GroupSize = 420;

    private static readonly Color s_window = new(255, 206, 128);

    // hold what gives light by itself, and the windows, which wait for the lantern of their village
    private readonly List<(VertexBuffer Buffer, BoundingBox Box)> _glows = [];
    private readonly List<VertexBuffer?> _windows = [];

    private void AddThings(Voyage voyage)
    {
        var groups = new Dictionary<(int, int), MeshBuilder>();
        var lights = new Dictionary<(int, int), MeshBuilder>();
        var kind = voyage.Region.Kind;
        // gives each region its own trees, which are the same in each game
        var random = new Random(71 + (int)kind);
        var count = kind switch { RegionKind.Rain => 38000, RegionKind.Blossom => 52000, RegionKind.Night => 24000, RegionKind.Ember => 15000, _ => 26000 };
        for (var i = 0; i < count; i++)
        {
            var flat = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 5200;
            var (size, chance) = (random.NextSingle(), random.NextSingle());
            if (!voyage.Lanterns.Any(lantern => Vector2.Distance(lantern.Plan.Place, flat) < 60))
            {
                AddPlant(GetGroup(groups, flat), GetGroup(lights, flat), flat, size, chance);
            }
        }

        foreach (var lantern in voyage.Lanterns)
        {
            AddTower(GetGroup(groups, lantern.Plan.Place), lantern.Foot);
            var windows = new MeshBuilder();
            AddVillage(GetGroup(groups, lantern.Plan.Place), windows, lantern, random);
            _windows.Add(CreateGlow(windows.ToArray()));
        }

        if (kind is RegionKind.Sea or RegionKind.Rain or RegionKind.Blossom)
        {
            AddBoats(groups, random);
        }

        foreach (var vertices in groups.Values.Select(builder => builder.ToArray()).Where(vertices => vertices.Length > 0))
        {
            _things.Add((CreateBuffer(vertices), BoundingBox.CreateFromPoints(vertices.Select(vertex => vertex.Position))));
        }

        foreach (var vertices in lights.Values.Select(builder => builder.ToArray()).Where(vertices => vertices.Length > 0))
        {
            _glows.Add((CreateGlow(vertices)!, BoundingBox.CreateFromPoints(vertices.Select(vertex => vertex.Position))));
        }
    }

    private static MeshBuilder GetGroup(Dictionary<(int, int), MeshBuilder> groups, Vector2 place)
    {
        var key = ((int)MathF.Floor(place.X / GroupSize), (int)MathF.Floor(place.Y / GroupSize));
        return groups.TryGetValue(key, out var group) ? group : groups[key] = new MeshBuilder();
    }

    private VertexBuffer? CreateGlow(GroundVertex[] vertices)
    {
        if (vertices.Length == 0)
        {
            return null;
        }

        var buffer = new VertexBuffer(_device, VertexPositionColor.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
        buffer.SetData(vertices.Select(vertex => new VertexPositionColor(vertex.Position, vertex.Color)).ToArray());
        return buffer;
    }

    private (float Height, float Slope) Feel(Vector2 flat)
    {
        var (column, row) = ((int)((flat.X + Half) / Cell), (int)((flat.Y + Half) / Cell));
        var slope = MathF.Max(MathF.Abs(GetHeight(column + 1, row) - GetHeight(column - 1, row)), MathF.Abs(GetHeight(column, row + 1) - GetHeight(column, row - 1))) / (2 * Cell);
        return (GetHeight(column, row), slope);
    }

    private void AddPlant(MeshBuilder mesh, MeshBuilder lights, Vector2 flat, float size, float chance)
    {
        var (height, steep) = Feel(flat);
        var kind = _land.Region.Kind;
        if (steep > (kind == RegionKind.Rain ? 1.5f : 0.75f))
        {
            return;
        }

        // stands on the lower side of a slope, so that no foot hangs in the air
        var foot = new Vector3(flat.X, height - 1 - (steep * 3), flat.Y);
        var wood = Noise.Sum(flat / 210, 3);
        var light = GetSunShare(foot + new Vector3(0, 9, 0));
        var angle = chance * 6;
        switch (kind)
        {
            case RegionKind.Sea when height is > 9 and < 190 && wood > 0.46f:
                AddPine(mesh, foot, 9 + (size * 12), new Color(Color.Lerp(new Color(38, 74, 46), new Color(92, 112, 50), chance), light), angle);
                break;
            case RegionKind.Snow when height < 330 && wood > 0.4f:
                AddPine(mesh, foot, 9 + (size * 12), new Color(Color.Lerp(new Color(40, 62, 66), new Color(128, 144, 158), chance * 0.7f), light), angle);
                break;
            case RegionKind.Rain when height > 60 || (height > 5 && wood > 0.5f):
                {
                    var tone = new Color(Color.Lerp(new Color(34, 78, 46), new Color(104, 132, 58), chance), light);
                    if (chance > 0.6f)
                    {
                        AddPine(mesh, foot, 8 + (size * 9), tone, angle);
                    }
                    else
                    {
                        AddRound(mesh, foot, 5 + (size * 7), tone, angle);
                    }

                    break;
                }

            case RegionKind.Blossom when height > 4 && (wood > 0.47f || chance < 0.05f):
                {
                    var tone = chance > 0.8f ? new Color(142, 158, 84) : Color.Lerp(new Color(222, 134, 164), new Color(250, 214, 224), chance * 1.2f);
                    AddBlossom(mesh, foot, 10 + (size * 10), new Color(tone, light), angle);
                    break;
                }

            case RegionKind.Night when height > 1.5f && (wood > 0.52f || chance > 0.9f):
                AddMushroom(mesh, lights, foot, (chance > 0.93f ? 34 + (size * 38) : 3 + (size * size * 13)) * (height > 60 ? 0.6f : 1), chance, light);
                break;
            case RegionKind.Ember when height > 9 && chance > 0.62f:
                AddBurnt(mesh, foot, 7 + (size * 12), new Color(new Color(48, 40, 44), light), angle);
                break;
            case RegionKind.Ember when height is > 5 and < 60 && chance < 0.1f:
                AddShard(lights, foot, 2 + (size * 5), Color.Lerp(new Color(255, 120, 40), new Color(255, 180, 84), size), angle * 20);
                break;
            case RegionKind.Canyon when wood > 0.42f && chance > 0.45f:
            case RegionKind.Clouds when height > 12 && chance > 0.3f:
            case RegionKind.Sea when height is > 9 and < 120 && chance > 0.93f:
                {
                    var tone = Color.Lerp(new Color(94, 112, 52), new Color(168, 130, 60), (chance - 0.45f) * 1.8f);
                    AddRound(mesh, foot, 4 + (size * (height < 40 || kind == RegionKind.Clouds ? 7 : 3)), new Color(tone, light), angle);
                    break;
                }

            default:
                if (chance > 0.95f && height > 2)
                {
                    var stone = Look.GetGround(kind, foot, Vector3.Right, size);
                    AddRound(mesh, foot - new Vector3(0, 2, 0), 2 + (size * 5), new Color(stone, light), chance * 40);
                }

                break;
        }
    }

    private static Color Darken(Color color, float share)
    {
        return new Color((int)(color.R * share), (int)(color.G * share), (int)(color.B * share * 1.03f), (int)color.A);
    }

    private static void AddPine(MeshBuilder mesh, Vector3 foot, float height, Color color, float angle)
    {
        var dark = Darken(color, 0.72f);
        var width = height * 0.27f;
        mesh.Turn(foot,
        [
            (height * 0.12f, width * 0.3f, dark), (height * 0.14f, width, dark), (height * 0.48f, width * 0.42f, color),
            (height * 0.44f, width * 0.74f, dark), (height * 0.76f, width * 0.24f, color), (height * 0.72f, width * 0.46f, dark), (height, 0, color)
        ], 7, angle);
    }

    private static void AddRound(MeshBuilder mesh, Vector3 foot, float size, Color color, float angle)
    {
        var dark = Darken(color, 0.7f);
        mesh.Turn(foot, [(0, size * 0.36f, dark), (size * 0.34f, size * 0.62f, dark), (size * 0.8f, size * 0.5f, color), (size * 1.08f, size * 0.2f, color), (size * 1.12f, 0, color)], 6, angle);
    }

    /// <summary>
    /// Adds a tree in flower: a dark trunk under three soft clouds.
    /// </summary>
    private static void AddBlossom(MeshBuilder mesh, Vector3 foot, float size, Color color, float angle)
    {
        var bark = new Color(92, 66, 62, (int)color.A);
        mesh.Turn(foot, [(0, size * 0.09f, bark), (size * 0.55f, size * 0.05f, bark)], 5, angle);
        foreach (var (turn, away, height, width) in ((float, float, float, float)[])[(0, 0.05f, 0.42f, 0.5f), (2.2f, 0.3f, 0.34f, 0.36f), (4.4f, 0.32f, 0.4f, 0.33f)])
        {
            var (sin, cos) = MathF.SinCos(angle + turn);
            var middle = foot + (new Vector3(cos * away, height, sin * away) * size);
            var ball = size * width;
            mesh.Turn(middle, [(0, ball * 0.5f, Darken(color, 0.74f)), (ball * 0.35f, ball, Darken(color, 0.84f)), (ball * 0.85f, ball * 0.84f, color), (ball * 1.25f, ball * 0.42f, color), (ball * 1.36f, 0, color)], 7, angle + turn);
        }
    }

    /// <summary>
    /// Adds a mushroom with a cap that shines from below.
    /// </summary>
    private static void AddMushroom(MeshBuilder mesh, MeshBuilder lights, Vector3 foot, float size, float chance, float light)
    {
        var glow = ((chance * 37) % 1) switch { < 0.45f => new Color(56, 214, 214), < 0.75f => new Color(150, 110, 236), _ => new Color(92, 226, 148) };
        var cap = new Color(Color.Lerp(new Color(84, 104, 168), new Color(142, 108, 186), (chance * 11) % 1), light);
        var stem = new Color(new Color(150, 156, 176), light);
        var (sides, width) = (size > 20 ? 18 : 8, size * 0.42f);
        mesh.Turn(foot, [(0, size * 0.07f, stem), (size * 0.4f, size * 0.045f, stem), (size * 0.84f, size * 0.06f, stem)], sides / 2, chance * 9, true);
        mesh.Turn(foot, [(size * 0.76f, width, cap), (size * 0.86f, width * 0.93f, cap), (size * 0.97f, width * 0.6f, cap), (size * 1.03f, width * 0.2f, cap), (size * 1.04f, 0, cap)], sides, chance * 9, true);
        // shines strongly at the stem and weakly at the border, as the gills of a lamp mushroom do
        lights.Turn(foot, [(size * 0.80f, size * 0.06f, glow), (size * 0.775f, width * 0.55f, glow), (size * 0.762f, width * 0.97f, Darken(glow, 0.55f))], sides, chance * 9);
        if (size > 20)
        {
            for (var i = 0; i < 9; i++)
            {
                // lays round spots on the cap
                var (sin, cos) = MathF.SinCos((i * 2.4f) + chance);
                var away = width * (0.3f + (0.055f * i));
                var height = size * (1.03f - (0.19f * MathF.Pow(away / width, 2.6f)));
                var spot = size * (0.022f + (0.007f * (i % 3)));
                lights.Turn(foot + new Vector3(cos * away, height - (spot * 0.6f), sin * away),
                    [(0, spot, Darken(glow, 0.6f)), (spot * 0.6f, spot * 0.8f, Darken(glow, 0.7f)), (spot, spot * 0.4f, Darken(glow, 0.8f)), (spot * 1.1f, 0, Darken(glow, 0.8f))], 12);
            }
        }
    }

    private static void AddBurnt(MeshBuilder mesh, Vector3 foot, float height, Color color, float angle)
    {
        mesh.Turn(foot, [(0, height * 0.07f, color), (height * 0.5f, height * 0.045f, color), (height, 0, color)], 5, angle);
        for (var i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos(angle + (i * 1.9f));
            var from = foot + new Vector3(0, height * (0.4f + (i * 0.12f)), 0);
            var to = from + (new Vector3(cos * 0.3f, 0.2f, sin * 0.3f) * height * (1 - (i * 0.17f)));
            var side = new Vector3(0, height * 0.025f, 0);
            mesh.Triangle(from - side, from + side, to, color, new Vector3(-sin, 0, cos));
            mesh.Triangle(from - side, from + side, to, color, new Vector3(sin, 0, -cos));
        }
    }

    private static void AddShard(MeshBuilder lights, Vector3 foot, float size, Color color, float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        lights.Turn(foot, [(0, size * 0.22f, Darken(color, 0.5f)), (size * 0.6f, size * 0.17f, Darken(color, 0.75f)), (size, 0, color)], 4, angle);
        lights.Turn(foot + (new Vector3(cos, 0, sin) * size * 0.3f), [(0, size * 0.14f, Darken(color, 0.5f)), (size * 0.55f, 0, color)], 4, angle + 1);
    }

    /// <summary>
    /// Builds a lantern tower with the house of its keeper.
    /// </summary>
    private void AddTower(MeshBuilder mesh, Vector3 foot)
    {
        var (stone, pale, band) = (new Color(178, 166, 154), new Color(206, 194, 178), _look.Roof);
        var (metal, roof) = (new Color(66, 62, 74), Color.Lerp(_look.Roof, new Color(74, 94, 106), 0.5f));
        mesh.Turn(foot,
        [
            (-9, 15, stone), (3, 14, stone), (3.2f, 10.5f, stone), (20, 8.8f, pale), (20, 9.1f, band), (27, 8.4f, band), (27, 8.1f, pale), (44, 6.9f, pale), (44, 7.2f, band),
            (51, 6.7f, band), (51, 6.4f, pale), (60, 6, pale), (62.5f, 9.6f, stone), (64.5f, 9.6f, stone), (64.6f, 0, stone)
        ], 24, 0, true);
        // stands around the light, which stays free to all sides
        for (var i = 0; i < 8; i++)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.TwoPi * i / 8);
            mesh.Box(foot + new Vector3(cos * 5.6f, 64.5f, sin * 5.6f), new Vector3(0.6f, 17, 0.6f), 0, metal);
            mesh.Box(foot + new Vector3(cos * 9, 64.5f, sin * 9), new Vector3(0.35f, 2.6f, 0.35f), 0, metal);
        }

        mesh.Turn(foot, [(66.8f, 9.2f, metal), (67.2f, 9.2f, metal)], 24);
        mesh.Turn(foot, [(81, 5, metal), (81, 7.6f, metal), (82, 7.6f, metal), (85, 5, roof), (90, 1.6f, roof), (91, 0.5f, metal), (98, 0, metal)], 24, 0, true);
        for (var i = 0; i < 20; i++)
        {
            // leaves a door in the low wall around the yard
            var angle = 0.5f + (i * 0.28f);
            var (sin, cos) = MathF.SinCos(angle);
            mesh.Box(foot + new Vector3(cos * 43, -5, sin * 43), new Vector3(2.4f, 8.5f + (i % 3), 11.2f), -angle, stone);
        }
    }

    /// <summary>
    /// Builds the house of the keeper and those of a village, where the ground is flat enough.
    /// </summary>
    private void AddVillage(MeshBuilder mesh, MeshBuilder windows, Lantern lantern, Random random)
    {
        AddHouse(mesh, windows, lantern.Foot + new Vector3(27, 0, 12), 0.4f, 1, new Color(206, 194, 178));
        var houses = new List<Vector2>();
        for (var i = 0; i < 160 && houses.Count < 11; i++)
        {
            var (sin, cos) = MathF.SinCos(random.NextSingle() * MathHelper.TwoPi);
            var flat = lantern.Plan.Place + (new Vector2(cos, sin) * (64 + (random.NextSingle() * 120)));
            var (height, slope) = Feel(flat);
            var (yaw, size, tone) = (random.NextSingle() * 3, 0.75f + (random.NextSingle() * 0.45f), random.NextSingle());
            if (slope > 0.4f || height < 4 || houses.Exists(other => Vector2.Distance(other, flat) < 30))
            {
                continue;
            }

            houses.Add(flat);
            AddHouse(mesh, windows, new Vector3(flat.X, height, flat.Y), yaw, size, Color.Lerp(new Color(186, 170, 152), new Color(222, 212, 196), tone));
        }
    }

    private void AddHouse(MeshBuilder mesh, MeshBuilder windows, Vector3 foot, float yaw, float size, Color wall)
    {
        var (width, depth) = (15 * size, 21 * size);
        var turn = Matrix.CreateRotationY(yaw);
        // goes deep into the ground, which is never quite flat under a house
        mesh.Box(foot - new Vector3(0, 9, 0), new Vector3(width, 9 + (10 * size), depth), yaw, wall);
        mesh.Roof(foot + new Vector3(0, 10 * size, 0), new Vector3(width * 1.25f, 8 * size, depth * 1.15f), yaw, _look.Roof);
        mesh.Box(foot + (turn.Right * width * 0.22f) + (turn.Backward * depth * -0.25f) + new Vector3(0, 11 * size, 0), new Vector3(2.4f, 8, 2.4f) * size, yaw, new Color(150, 140, 132));
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            for (var i = -1; i <= 1; i++)
            {
                var middle = foot + (turn.Right * side * ((width / 2) + 0.15f)) + (turn.Backward * i * depth * 0.29f) + new Vector3(0, 5.4f * size, 0);
                var (across, up) = (turn.Backward * 1.5f * size, new Vector3(0, 2 * size, 0));
                windows.Quad(middle - across - up, middle + across - up, middle + across + up, middle - across + up, s_window, turn.Right * side);
            }
        }
    }

    private void AddBoats(Dictionary<(int, int), MeshBuilder> groups, Random random)
    {
        for (var i = 0; i < 260; i++)
        {
            var flat = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 4200;
            var yaw = random.NextSingle() * 6;
            var (height, _) = Feel(flat);
            if (height is > -4 or < -34)
            {
                continue;
            }

            var mesh = GetGroup(groups, flat);
            var turn = Matrix.CreateRotationY(yaw);
            var middle = new Vector3(flat.X, 0, flat.Y);
            var wood = new Color(118, 78, 58);
            var (side, front) = (turn.Right * 2.1f, turn.Forward * 7);
            var up = new Vector3(0, 1.9f, 0);
            foreach (var way in (Vector3[])[side, -side])
            {
                mesh.Quad(middle + (way * 0.6f) - (front * 0.8f), middle + (way * 0.6f) + (front * 0.4f), middle + way + (front * 0.4f) + up, middle + way - (front * 0.8f) + up, wood, way);
                mesh.Triangle(middle + (way * 0.6f) + (front * 0.4f), middle + front + up, middle + way + (front * 0.4f) + up, wood, way);
            }

            mesh.Quad(middle - side - (front * 0.8f) + up, middle + side - (front * 0.8f) + up, middle + side + (front * 0.4f) + up, middle - side + (front * 0.4f) + up, Darken(wood, 0.7f), Vector3.Up);
            mesh.Box(middle + up, new Vector3(0.35f, 12, 0.35f), yaw, wood);
            var sail = Color.Lerp(new Color(226, 214, 190), new Color(196, 110, 84), i % 3 / 2f);
            foreach (var way in (Vector3[])[side, -side])
            {
                mesh.Triangle(middle + new Vector3(0, 13, 0), middle + new Vector3(0, 3.6f, 0), middle - (front * 0.85f) + new Vector3(0, 4.2f, 0) + (side * 0.8f), sail, way);
            }
        }
    }
}
