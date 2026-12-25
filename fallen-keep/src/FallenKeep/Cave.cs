using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Hollows the cave under the western cliff, and lets plants glow and daylight fall into it.
/// </summary>
public static class Cave
{
    private const float Cell = 0.5f;
    private const float Left = Depths.Middle - 103;
    private const float Top = -9;
    private const float Bottom = 118;

    // marks where plants glow, which also shows the way
    private static readonly Vector2[] s_glades =
    [
        new(-52.5f, 69), new(-66.5f, 74.5f), new(-79, 66), new(-77.5f, 79), new(-84, 87.5f), new(-76.5f, 98), new(-95, 5.5f), new(-81.5f, 17.5f), new(-88, 20.5f),
        new(-75, 25.5f), new(-67.5f, 40), new(-58, 32), new(-46.5f, 44.5f), new(-31, 47.5f), new(-35.5f, 57.5f), new(-49.5f, 61), new(-41, 71.5f),
        new(-34, 79), new(-29.5f, 88.5f), new(-19, 95.5f), new(-25.5f, 107)
    ];

    public static void Build(Castle castle, string assets)
    {
        var random = new Random(9);
        foreach (var glade in s_glades)
        {
            Plant(castle, glade + new Vector2(Depths.Middle, 0), random);
        }

        // shows the two wide hollows from far
        Crypt.AddRay(castle, At(-88, 11), 2.6f, 9);
        Crypt.AddRay(castle, At(-43, 63.5f), 2.4f, 9);
        Crypt.AddRay(castle, At(-23, 92.5f), 1.3f, 7.5f);
        castle.AddShrine("The Weeping Hollow", Depths.Middle - 28.6f, 92);
        Crypt.AddRay(castle, At(-75, 71), 1.8f, 8);
        Crypt.AddCrate(castle, assets, 1);
        Crypt.AddCrate(castle, assets, 3);
        castle.AddSword(At(-43.6f, 63), 0.5f, 0.1f, 1.1f, new Color(0.55f, 0.5f, 0.45f, 0.1f));
        SpreadRocks(castle, assets, random);

        // ends the way with the day behind the last stones
        var day = castle.Shapes[Stone.Day];
        var exit = At(-24, 114.3f);
        day.Place = Matrix.CreateTranslation(exit);
        day.AddSide(new(3, -0.5f, 0), new(-3, -0.5f, 0), new(-3, 4.5f, 0), new(3, 4.5f, 0));
        castle.Lamps.Add(new Lamp(exit + new Vector3(0, 1.8f, -1), new Vector3(1.7f, 1.75f, 1.7f), 9));

        BuildMouth(castle, assets);
    }

    /// <summary>
    /// Makes the rock around the cave, with its light corners in the red of the color.
    /// </summary>
    public static IReadOnlyList<(List<StoneVertex> Vertices, List<int> Indices)> CreateShell()
    {
        var columns = (int)((Depths.CaveSide - Left) / Cell);
        var rows = (int)((Bottom - Top) / Cell);
        var depths = new float[columns + 1, rows + 1];
        for (var i = 0; i <= columns; i++)
        {
            for (var j = 0; j <= rows; j++)
            {
                depths[i, j] = Depths.GetCaveDistance(new Vector2(Left + (i * Cell), Top + (j * Cell)));
            }
        }

        var shell = (Vertices: new List<StoneVertex>(), Indices: new List<int>());
        var known = new Dictionary<(int, int, bool), int>();
        for (var i = 0; i < columns; i++)
        {
            for (var j = 0; j < rows; j++)
            {
                if (depths[i, j] >= 0 && depths[i + 1, j] >= 0 && depths[i, j + 1] >= 0 && depths[i + 1, j + 1] >= 0)
                {
                    continue;
                }

                foreach (var isTop in new[] { false, true })
                {
                    var (a, b, c, d) = (Corner(i, j, isTop), Corner(i + 1, j, isTop), Corner(i + 1, j + 1, isTop), Corner(i, j + 1, isTop));
                    shell.Indices.AddRange([a, b, c, a, c, d]);
                }
            }
        }

        var random = new Random(4);
        for (var i = 0; i < 620; i++)
        {
            var place = new Vector2(MathHelper.Lerp(Left, Depths.CaveSide - 2, random.NextSingle()), MathHelper.Lerp(Top, Bottom - 6, random.NextSingle()));
            var depth = -Depths.GetCaveDistance(place);
            var size = 0.25f + (random.NextSingle() * 0.75f);
            if (depth > 1)
            {
                AddSpike(shell, place, Depths.GetFloor(place.X, place.Y) + Depths.GetCaveHeight(place) + 0.25f, -size * 2.1f, size * 0.26f);
            }
            else if (depth is > -0.1f and < 0.45f)
            {
                // raises the ones of the ground at the walls only, where nobody walks
                AddSpike(shell, place, Depths.GetFloor(place.X, place.Y) - 0.15f, size * 1.7f, size * 0.36f);
            }
        }

        return [shell];

        int Corner(int i, int j, bool isTop)
        {
            if (known.TryGetValue((i, j, isTop), out var index))
            {
                return index;
            }

            var (x, z) = (Left + (i * Cell), Top + (j * Cell));
            const float step = 0.3f;
            var slope = new Vector3(GetHeight(x + step, z, isTop) - GetHeight(x - step, z, isTop), 0, GetHeight(x, z + step, isTop) - GetHeight(x, z - step, isTop)) / (2 * step);
            var normal = Vector3.Normalize(isTop ? new Vector3(slope.X, -1, slope.Z) : new Vector3(-slope.X, 1, -slope.Z));
            // darkens the corner between the ground and the wall
            var light = MathHelper.Clamp(0.45f + (0.35f * -depths[i, j]), 0.35f, 1);
            shell.Vertices.Add(new StoneVertex(new Vector3(x, GetHeight(x, z, isTop), z), normal, Vector2.Zero, new Color(light, 0f, 0f, 1f)));
            return known[(i, j, isTop)] = shell.Vertices.Count - 1;
        }
    }

    private static float GetHeight(float x, float z, bool isTop)
    {
        return Depths.GetFloor(x, z) + (isTop ? Depths.GetCaveHeight(new Vector2(x, z)) : 0);
    }

    /// <summary>
    /// Adds a cone of stone that hangs or stands, with a waist that water has worn.
    /// </summary>
    private static void AddSpike((List<StoneVertex> Vertices, List<int> Indices) shell, Vector2 place, float foot, float height, float radius)
    {
        const int sides = 9;
        const int rings = 5;
        var first = shell.Vertices.Count;
        for (var ring = 0; ring <= rings; ring++)
        {
            var share = ring / (float)rings;
            var width = radius * MathF.Pow(1 - share, 1.5f);
            for (var i = 0; i < sides; i++)
            {
                var angle = i * MathHelper.TwoPi / sides;
                var way = new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle));
                var rough = 0.85f + (0.3f * Noise.Get(place.X + (way.X * 2), place.Y + (way.Z * 2) + (share * 3)));
                shell.Vertices.Add(new StoneVertex(
                    new Vector3(place.X, foot + (height * share), place.Y) + (way * width * rough),
                    Vector3.Normalize(way + new Vector3(0, radius / height, 0)), Vector2.Zero, new Color(0.8f, 0f, 0f, 1f)));
            }
        }

        for (var ring = 0; ring < rings; ring++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (first + (ring * sides) + i, first + (ring * sides) + ((i + 1) % sides));
                shell.Indices.AddRange([a, b, b + sides, a, b + sides, a + sides]);
            }
        }
    }

    private static Vector3 At(float x, float z)
    {
        return new Vector3(Depths.Middle + x, Depths.GetFloor(Depths.Middle + x, z), z);
    }

    /// <summary>
    /// Grows a group of small mushrooms with a soft light of their own.
    /// </summary>
    private static void Plant(Castle castle, Vector2 middle, Random random)
    {
        var (stem, cap) = (castle.Shapes[Stone.Bark], castle.Shapes[Stone.Spore]);
        stem.Tint = new Color(0.75f, 0.78f, 0.72f, 0f);
        for (var i = 0; i < 26; i++)
        {
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var place = middle + (new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * random.NextSingle() * 1.7f);
            var size = 0.35f + (random.NextSingle() * 0.75f);
            if (Depths.GetCaveDistance(place) > 0.2f)
            {
                continue;
            }

            var foot = new Vector3(place.X, Depths.GetFloor(place.X, place.Y) - 0.02f, place.Y);
            stem.Place = cap.Place = Matrix.CreateScale(size) * Matrix.CreateRotationX((random.NextSingle() - 0.5f) * 0.5f)
                * Matrix.CreateRotationZ((random.NextSingle() - 0.5f) * 0.5f)
                * Matrix.CreateTranslation(foot);
            stem.AddTube(Vector3.Zero, 0.018f, 0.012f, 0.17f, 7);
            cap.AddTube(new Vector3(0, 0.145f, 0), 0.072f, 0.045f, 0.03f, 12);
            cap.AddTube(new Vector3(0, 0.175f, 0), 0.045f, 0.004f, 0.022f, 12);
        }

        castle.Lamps.Add(new Lamp(new Vector3(middle.X, Depths.GetFloor(middle.X, middle.Y) + 0.8f, middle.Y), new Vector3(0.42f, 1.15f, 1.0f), 7));
    }

    private static void SpreadRocks(Castle castle, string assets, Random random)
    {
        var set = GltfModel.Load(Path.Combine(assets, "Castle/rock_moss_set_01/rock_moss_set_01.gltf"));
        // closes the far end with a heap of boulders, which leaves a crack for the light behind it
        foreach (var (x, z, up, size) in new[]
        {
            (-1.9f, 0.2f, 0.5f, 1.7f), (1.8f, 0.1f, 0.4f, 1.8f), (0.1f, -0.6f, 0.9f, 1.6f), (-0.9f, -0.9f, 2.4f, 1.4f), (1, -0.8f, 2.6f, 1.3f)
        })
        {
            AddRock(castle, set, random, Depths.FarEnd + new Vector2(x, z), size, up);
        }

        castle.Lamps.Add(new Lamp(At(-92, -1.2f) + new Vector3(0, 2.6f, 0), new Vector3(0.75f, 0.8f, 0.82f), 7));
        foreach (var (x, z, size) in new[]
        {
            (-70, 65.8f, 1.1f), (-81, 73.5f, 0.9f), (-81.5f, 7, 1.1f), (-94.5f, 19, 1.2f), (-83, 19.5f, 0.8f), (-68.4f, 32.8f, 1), (-58.6f, 39.8f, 0.9f),
            (-48.6f, 57.8f, 1.1f), (-36, 68, 0.9f), (-44, 72.5f, 1.2f), (-51, 64.5f, 1),
            (-18.6f, 88.4f, 0.8f), (-29, 97, 0.9f), (-26.3f, 112.6f, 0.8f), (-21.6f, 112.9f, 0.9f)
        })
        {
            AddRock(castle, set, random, new Vector2(Depths.Middle + x, z), size);
        }
    }

    private static void AddRock(Castle castle, GltfModel set, Random random, Vector2 place, float size, float up = 0)
    {
        var part = set.Parts[random.Next(set.Parts.Count)];
        var home = set.RestMatrices[part.Node].Translation;
        castle.AddModel(set, Matrix.CreateTranslation(-home) * Matrix.CreateScale(size) * Matrix.CreateRotationY(random.NextSingle() * 6.28f)
            * Matrix.CreateTranslation(place.X, Land.GetFloor(place.X, place.Y) + (size * 0.15f) + up, place.Y), new Color(1f, 1f, 1f, 0.4f), other => other == part);
        castle.Obstacles.AddRound(place.X, place.Y, size * 0.9f);
    }

    /// <summary>
    /// Opens the cliff in the west, where the cave comes out.
    /// </summary>
    private static void BuildMouth(Castle castle, string assets)
    {
        var mouth = Ruins.CaveMouth;
        var y = Land.GetHeight(mouth.X, mouth.Y);
        var night = castle.Shapes[Stone.Night];
        night.Place = Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(mouth.X - 1.6f, y + 1.1f, mouth.Y);
        // is a disk with a rough edge, because a straight side would look like a door
        for (var i = 0; i < 12; i++)
        {
            var (from, to) = (GetEdge(i), GetEdge(i + 1));
            night.AddSide(Vector3.Zero, from, to, to);
        }

        var set = GltfModel.Load(Path.Combine(assets, "Castle/rock_moss_set_01/rock_moss_set_01.gltf"));
        castle.Obstacles.IsRuin = true;
        // piles boulders around the hole: the sides first, then two that lean on them, and the ones that join the cliff
        foreach (var (part, x, z, up, size, turn) in new[]
        {
            (0, -1.3f, 3.3f, 0.6f, 1.9f, 0.4f), (3, -1.4f, -3.2f, 0.7f, 2, 2.2f), (1, -1.6f, 2.5f, 2.6f, 1.5f, 1.1f), (4, -1.6f, -2.4f, 2.8f, 1.6f, 0.2f),
            (3, -1.9f, 0.2f, 4.1f, 1.9f, 1.4f),
            (0, -3.2f, 6.6f, 1, 2.9f, 2.6f), (5, -3.2f, -6.8f, 1, 3, 0.9f), (1, -4.4f, 4, 4, 3, 0.2f), (5, -4.6f, -4, 4.2f, 3.1f, 1.8f), (0, -5.4f, 0.4f, 6.2f, 3.3f, 1.2f),
            (2, 0.9f, 3.6f, 0.2f, 0.9f, 0.7f), (2, 0.7f, -3.5f, 0.2f, 0.8f, 2.1f)
        })
        {
            var rock = set.Parts[part];
            castle.AddModel(set, Matrix.CreateTranslation(-set.RestMatrices[rock.Node].Translation) * Matrix.CreateScale(size, size * 1.25f, size) * Matrix.CreateRotationY(turn)
                * Matrix.CreateTranslation(mouth.X + x, y + up, mouth.Y + z), new Color(0.75f, 0.79f, 0.84f, 0.6f), other => other == rock);
        }

        // uses round things only, because a wall would move the trees and the rocks that are drawn by lot
        for (var z = -10; z <= 10; z += 5)
        {
            castle.Obstacles.AddRound(mouth.X - 4.2f, mouth.Y + z, 3.2f);
        }

        castle.Obstacles.AddRound(mouth.X - 0.6f, mouth.Y + 4, 1.7f);
        castle.Obstacles.AddRound(mouth.X - 0.6f, mouth.Y - 4, 1.7f);
        castle.Obstacles.IsRuin = false;

        static Vector3 GetEdge(int i)
        {
            var angle = i * MathHelper.TwoPi / 12;
            var radius = 2.5f + (0.35f * MathF.Sin(i % 12 * 2.3f));
            return new Vector3(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, 0);
        }
    }
}
