using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Builds the statues, the signs and the works of art that make the famous places easy to know.
/// </summary>
public static class Landmarks
{
    private static readonly Color s_bronze = new(74, 104, 92);
    private static readonly Color s_stone = new(168, 162, 148);
    private static readonly Color s_steel = new(176, 180, 186);
    private static readonly Color s_iron = new(46, 48, 50);

    // holds seven rows for each letter, from the top, with one bit for each of the five columns
    private static readonly Dictionary<char, int[]> s_letters = new()
    {
        ['A'] = [14, 17, 17, 31, 17, 17, 17],
        ['B'] = [30, 17, 17, 30, 17, 17, 30],
        ['C'] = [14, 17, 16, 16, 16, 17, 14],
        ['E'] = [31, 16, 16, 30, 16, 16, 31],
        ['G'] = [14, 17, 16, 23, 17, 17, 14],
        ['H'] = [17, 17, 17, 31, 17, 17, 17],
        ['I'] = [14, 4, 4, 4, 4, 4, 14],
        ['N'] = [17, 25, 21, 19, 17, 17, 17],
        ['O'] = [14, 17, 17, 17, 17, 17, 14],
        ['R'] = [30, 17, 17, 30, 20, 18, 17],
        ['T'] = [31, 4, 4, 4, 4, 4, 4],
        ['U'] = [17, 17, 17, 17, 17, 17, 14],
        ['6'] = [14, 16, 16, 30, 17, 17, 14]
    };

    public static void Build(CityBuilder city)
    {
        var solids = city.Solids;
        foreach (var south in new[] { -80f, -44 })
        {
            AddLion(solids, new Vector2(238.5f, south));
            city.Obstacles.AddRing([new(236.2f, south - 1.4f), new(240.8f, south - 1.4f), new(240.8f, south + 1.4f), new(236.2f, south + 1.4f)]);
        }

        AddTheatreSign(solids);
        AddRouteSign(city, new Vector2(203, -36));
        AddFlamingo(city, new Vector2(-222, 8));
        AddPicasso(city, new Vector2(-265, -515));
        AddFountainFaces(solids);
        AddPavilion(city);
        AddCeres(solids, new Vector3(-436.5f, 184, 151.5f));
        AddOwls(solids);
        AddGoldenTop(solids, new Vector3(164.5f, 138.9f, -847));
        AddClock(solids, new Vector2(-58.5f, -482));
        AddClock(solids, new Vector2(-58.5f, -600));
    }

    /// <summary>
    /// Makes a lion of bronze that looks to the road in the west, on its base of stone.
    /// </summary>
    private static void AddLion(MeshBuilder solids, Vector2 place)
    {
        const float ground = 2.2f;
        var metal = Plain(0.5f, 0.45f);
        solids.Beam(new(place.X - 2.3f, ground, place.Y), new(place.X + 2.3f, ground, place.Y), 2.6f, ground, s_stone, Plain());
        solids.Beam(new(place.X - 2.45f, 0.5f, place.Y), new(place.X + 2.45f, 0.5f, place.Y), 2.9f, 0.5f, s_stone, Plain());
        // makes the round parts from several slices, because one box alone looks like a toy
        AddBody(solids, new(place.X + 0.15f, ground + 1.45f, place.Y), new(1.5f, 0.52f, 0.46f), s_bronze, metal);
        AddBody(solids, new(place.X - 0.9f, ground + 1.75f, place.Y), new(0.72f, 0.85f, 0.66f), new Color(62, 90, 80), metal);
        AddBody(solids, new(place.X - 1.35f, ground + 2.15f, place.Y), new(0.55f, 0.5f, 0.42f), s_bronze, metal);
        AddBody(solids, new(place.X - 1.8f, ground + 2.02f, place.Y), new(0.3f, 0.24f, 0.24f), s_bronze, metal);
        AddBody(solids, new(place.X + 1.3f, ground + 1.35f, place.Y), new(0.5f, 0.6f, 0.44f), s_bronze, metal);
        foreach (var side in new[] { -0.32f, 0.32f })
        {
            solids.Beam(new(place.X - 0.95f, ground, place.Y + side), new(place.X - 0.95f, ground + 1.4f, place.Y + side), 0.3f, 0.3f, s_bronze, metal);
            solids.Beam(new(place.X - 1.35f, ground + 0.2f, place.Y + side), new(place.X - 0.85f, ground + 0.2f, place.Y + side), 0.32f, 0.2f, s_bronze, metal);
            solids.Beam(new(place.X + 1.35f, ground, place.Y + side), new(place.X + 1.35f, ground + 1.2f, place.Y + side), 0.32f, 0.36f, s_bronze, metal);
            solids.Beam(new(place.X + 1, ground + 0.2f, place.Y + side), new(place.X + 1.5f, ground + 0.2f, place.Y + side), 0.32f, 0.2f, s_bronze, metal);
        }

        AddTube(solids, [new(place.X + 1.7f, ground + 1.6f, place.Y), new(place.X + 2.05f, ground + 1.1f, place.Y), new(place.X + 2.1f, ground + 0.5f, place.Y)], 0.13f, s_bronze, metal);
    }

    /// <summary>
    /// Hangs the tall red sign of the Chicago Theatre over State Street, with the roof over its door.
    /// </summary>
    private static void AddTheatreSign(MeshBuilder solids)
    {
        const float wall = -60;
        const float middle = -698;
        var red = new Color(158, 34, 32);
        var gold = new Color(206, 162, 80);
        // stands a little higher than the house, as the real one does
        solids.Beam(new(wall - 2.1f, 28, middle), new(wall - 2.1f, 9, middle), 3.4f, 0.8f, red, Plain(0.45f, 0, 0.35f));
        solids.Beam(new(wall - 2.1f, 29, middle), new(wall - 2.1f, 28, middle), 2.2f, 1, gold, Plain(0.4f, 0.3f, 0.3f));
        foreach (var (i, letter) in "CHICAGO".Index())
        {
            foreach (var side in new[] { -1, 1 })
            {
                var corner = new Vector3(wall - 2.1f - (side * 0.775f), 27.4f - (i * 2.62f), middle + (side * 0.46f));
                AddText(solids, $"{letter}", corner, new Vector3(side, 0, 0), 0.31f, new Color(226, 214, 186), 0.75f);
            }
        }

        foreach (var side in new[] { -1, 1 })
        {
            // draws a line of lamps along both edges
            foreach (var edge in new[] { -1.52f, 1.52f })
            {
                solids.Beam(new(wall - 2.1f + edge, 27.7f, middle + (side * 0.45f)), new(wall - 2.1f + edge, 9.3f, middle + (side * 0.45f)), 0.12f, 0.08f, gold, Plain(0.4f, 0, 0.6f));
            }
        }

        solids.Beam(new(wall - 2.6f, 6.6f, middle - 7), new(wall - 2.6f, 6.6f, middle + 7), 5.2f, 1.9f, red, Plain(0.5f, 0, 0.25f));
        solids.Beam(new(wall - 2.6f, 6.75f, middle - 7.1f), new(wall - 2.6f, 6.75f, middle + 7.1f), 5.4f, 0.16f, gold, Plain(0.4f, 0, 0.5f));
        solids.Beam(new(wall - 2.6f, 4.75f, middle - 7.1f), new(wall - 2.6f, 4.75f, middle + 7.1f), 5.4f, 0.16f, gold, Plain(0.4f, 0, 0.5f));
        AddText(solids, "CHICAGO", new(wall - 5.24f, 6.5f, middle - 4.7f), Vector3.UnitZ, 0.23f, new Color(230, 222, 200), 0.75f);
    }

    private static void AddRouteSign(CityBuilder city, Vector2 place)
    {
        var solids = city.Solids;
        solids.Beam(At(place), At(place, 2.42f), 0.1f, 0.1f, s_steel, Plain(0.4f, 0.4f));
        city.Obstacles.AddPost(place, 0.15f);
        // looks to the cars that come from the south, and to those from the north
        solids.Beam(new(place.X - 0.85f, 3.9f, place.Y), new(place.X + 0.85f, 3.9f, place.Y), 0.08f, 1.5f, new Color(94, 62, 40), Plain(0.6f));
        foreach (var side in new[] { -1, 1 })
        {
            var white = new Color(214, 210, 200);
            Vector3 Corner(float left, float height)
            {
                return new Vector3(place.X - (side * left), height, place.Y + (side * 0.07f));
            }

            AddText(solids, "ROUTE", Corner(0.58f, 3.78f), new Vector3(side, 0, 0), 0.04f, white, 0.1f);
            AddText(solids, "66", Corner(0.42f, 3.4f), new Vector3(side, 0, 0), 0.077f, white, 0.1f);
            AddText(solids, "BEGIN", Corner(0.46f, 2.76f), new Vector3(side, 0, 0), 0.032f, white, 0.1f);
        }
    }

    /// <summary>
    /// Bends the red steel of the Flamingo: one high arch, and legs that stand far from each other.
    /// </summary>
    private static void AddFlamingo(CityBuilder city, Vector2 place)
    {
        var red = new Color(196, 58, 38);
        Vector3[][] arcs =
        [
            [new(-6.5f, 0, 2), new(-5.2f, 6, 1.6f), new(-2.8f, 11.6f, 0.8f), new(0.6f, 15, 0), new(3.6f, 15.6f, -0.6f), new(6, 13.6f, -1.2f), new(7.4f, 10.4f, -1.6f), new(7.8f, 7.4f, -1.8f)],
            [new(0.6f, 15, 0), new(1.8f, 10.5f, -2.2f), new(2.2f, 5.6f, -4.2f), new(2, 0, -5.8f)],
            [new(0.6f, 15, 0), new(2.6f, 10, 2.4f), new(4.8f, 5, 4.4f), new(6.4f, 0, 5.6f)],
            [new(-5.2f, 6, 1.6f), new(-4, 7.4f, -1.4f), new(-4.4f, 5, -3.8f), new(-5.4f, 0, -5.2f)]
        ];
        foreach (var arc in arcs)
        {
            var points = Smooth(arc);
            for (var i = 0; i < points.Count - 1; i++)
            {
                AddPlate(GetEdges(i), GetEdges(i + 1));
            }

            foreach (var foot in new[] { arc[0], arc[^1] }.Where(foot => foot.Y == 0))
            {
                city.Obstacles.AddPost(place + new Vector2(foot.X, foot.Z), 0.6f);
            }

            // finds both edges of the plate at a point, square to its way
            (Vector3 Low, Vector3 High, Vector3 Side) GetEdges(int i)
            {
                var way = Vector3.Normalize(points[Math.Min(points.Count - 1, i + 1)] - points[Math.Max(0, i - 1)]);
                var side = Vector3.Normalize(Vector3.Cross(arc[^1] - arc[0], Vector3.Up));
                // is wide in the middle and thin at the ends, as cut from one plate
                var half = Vector3.Normalize(Vector3.Cross(side, way)) * (0.3f + (0.5f * MathF.Sin(i * MathHelper.Pi / points.Count)));
                var middle = At(place) + points[i];
                return (middle - half, middle + half, side * 0.14f);
            }
        }

        void AddPlate((Vector3 Low, Vector3 High, Vector3 Side) from, (Vector3 Low, Vector3 High, Vector3 Side) to)
        {
            var style = Plain(0.45f);
            foreach (var side in new[] { -1, 1 })
            {
                var depth = from.Side * side;
                city.Solids.Quad(from.Low + depth, from.High + depth, to.High + depth, to.Low + depth, Vector3.Normalize(depth), red, style);
            }

            city.Solids.Quad(from.High - from.Side, from.High + from.Side, to.High + to.Side, to.High - to.Side, Vector3.Normalize(from.High - from.Low), red, style);
            city.Solids.Quad(from.Low - from.Side, from.Low + from.Side, to.Low + to.Side, to.Low - to.Side, Vector3.Normalize(from.Low - from.High), red, style);
        }
    }

    /// <summary>
    /// Makes the great head by Picasso: two wings, a long face between them, and rods that join them to the back.
    /// </summary>
    private static void AddPicasso(CityBuilder city, Vector2 place)
    {
        var rust = new Color(98, 62, 44);
        var style = Plain(0.75f, 0.15f);
        var solids = city.Solids;
        Vector3 Get(float x, float y, float z)
        {
            return new Vector3(place.X + x, y, place.Y + z);
        }

        solids.Beam(Get(-4, 0.9f, 0), Get(4, 0.9f, 0), 6.5f, 0.9f, s_stone, Plain());
        foreach (var side in new[] { -1, 1 })
        {
            Vector3[] wing = [Get(side * 0.7f, 13.6f, 1.4f), Get(side * 2.6f, 14.8f, 0.8f), Get(side * 4.4f, 12.8f, 0.2f), Get(side * 4.5f, 9.6f, 0.2f), Get(side * 3, 7.4f, 0.6f), Get(side * 0.9f, 7.8f, 1.3f)];
            for (var i = 1; i < wing.Length - 1; i++)
            {
                solids.Quad(wing[0], wing[i], wing[i + 1], wing[0], Vector3.Normalize(new Vector3(side * 0.3f, 0, 1)), rust, style);
            }

            solids.Beam(Get(side * 1.6f, 7.8f, -1.8f), Get(side * 2.4f, 0.9f, -2.4f), 0.35f, 2.2f, rust, style);
            for (var i = 0; i < 6; i++)
            {
                solids.Beam(Get(side * (0.4f + (i * 0.34f)), 14.2f - (i * 0.25f), 0.8f), Get(side * (0.3f + (i * 0.3f)), 1, -2.6f), 0.09f, 0.09f, rust, style);
            }
        }

        AddFace(Get(-0.75f, 14.6f, 1.6f), Get(0.75f, 14.6f, 1.6f), Get(0.55f, 6.2f, 2.8f), Get(-0.55f, 6.2f, 2.8f));
        AddFace(Get(-0.55f, 6.2f, 2.8f), Get(0.55f, 6.2f, 2.8f), Get(1.1f, 0.9f, 1.6f), Get(-1.1f, 0.9f, 1.6f));
        foreach (var side in new[] { -0.42f, 0.42f })
        {
            solids.Beam(Get(side - 0.16f, 11.9f, 2.1f), Get(side + 0.16f, 11.9f, 2.1f), 0.2f, 0.32f, s_iron, style);
        }

        city.Obstacles.AddRing([place + new Vector2(-4, -3.3f), place + new Vector2(4, -3.3f), place + new Vector2(4, 3.3f), place + new Vector2(-4, 3.3f)]);
        // fills the ring, so that nothing solid is open inside it
        city.Obstacles.AddPost(place - new Vector2(1.8f, 0), 2.6f);
        city.Obstacles.AddPost(place + new Vector2(1.8f, 0), 2.6f);

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            solids.Quad(a, b, c, d, Vector3.Normalize(new Vector3(0, 0.15f, 1)), rust, style);
        }
    }

    /// <summary>
    /// Lights a face on each of the two towers of the Crown Fountain, which look at each other over a thin sheet of water.
    /// </summary>
    private static void AddFountainFaces(MeshBuilder solids)
    {
        string[] face = ["..hhhh..", ".hhhhhh.", "hhsssshh", "hssssssh", "hssssssh", "sbbssbbs", "ssssssss", "sewsswes", "sssnnsss", "sssnnsss", "smssssms", "smmttmms", "ssmmmmss", "ssssssss", ".ssssss.", "..ssss.."];
        var colors = new Dictionary<char, Color>
        {
            ['.'] = new(54, 74, 92),
            ['h'] = new(58, 42, 34),
            ['s'] = new(172, 126, 98),
            ['b'] = new(66, 46, 38),
            ['e'] = new(206, 204, 198),
            ['w'] = new(48, 40, 38),
            ['n'] = new(152, 106, 82),
            ['m'] = new(140, 72, 66),
            ['t'] = new(204, 196, 186)
        };
        foreach (var (wall, look, middle) in new[] { (-299.92f, 1, 269.15f), (-253.38f, -1, 270.6f) })
        {
            for (var row = 0; row < face.Length; row++)
            {
                for (var column = 0; column < 8; column++)
                {
                    var (left, top) = (middle - (look * (3.2f - (column * 0.8f))), 14.9f - (row * 0.9f));
                    var (right, bottom) = (left + (look * 0.8f), top - 0.9f);
                    solids.Quad(new(left, top, wall), new(right, top, wall), new(right, bottom, wall), new(left, bottom, wall), new(0, 0, look), colors[face[row][column]], Plain(0.3f, 0, 0.4f));
                }
            }
        }

        solids.Flat([new(262, -299), new(276, -299), new(276, -254.5f), new(262, -254.5f)], Pavement.Height + 0.025f, new Color(48, 54, 60), Plain(0.06f, 0.1f));
    }

    /// <summary>
    /// Opens the ribbons of steel around the stage of the Pritzker Pavilion, and the net of tubes over its lawn.
    /// </summary>
    private static void AddPavilion(CityBuilder city)
    {
        var solids = city.Solids;
        var middle = new Vector3(423, 0, -490);
        var style = Plain(0.26f, 0.8f);
        // gives each ribbon its foot, its top, and how far it leans out over the lawn
        (Vector2 Foot, Vector2 Top, float Lean, float Width)[] ribbons =
        [
            (new(-17, 13), new(-31, 25), 7, 9), (new(17, 13), new(31, 25), 7, 9), (new(-9, 18), new(-17, 36), 10, 11), (new(9, 18), new(17, 36), 10, 11), (new(0, 19), new(1, 39), 13, 13),
            (new(-20, 6), new(-37, 13), 5, 8), (new(20, 6), new(37, 13), 5, 8)
        ];
        foreach (var (foot, top, lean, width) in ribbons)
        {
            var across = Vector2.Normalize(new Vector2(-(top - foot).Y, (top - foot).X)) * width / 2;
            const int steps = 9;
            for (var i = 0; i < steps; i++)
            {
                var (a, b) = (Get(i / (float)steps), Get((i + 1) / (float)steps));
                var side = new Vector3(across, 0);
                var normal = Vector3.Normalize(Vector3.Cross(b - a, side));
                solids.Quad(a - side, a + side, b + side, b - side, normal.Z < 0 ? -normal : normal, new Color(190, 194, 200), style);
            }

            Vector3 Get(float share)
            {
                // curls out at the end, like a leaf of paper
                return middle + new Vector3(Vector2.Lerp(foot, top, share), 1 + (lean * share * share) - (lean * 0.5f * MathF.Pow(share, 5)));
            }
        }

        // frames the stage in warm wood
        solids.Beam(middle + new Vector3(-17, 17, 0.6f), middle + new Vector3(17, 17, 0.6f), 1.2f, 3.4f, new Color(138, 96, 62), Plain(0.6f, 0, 0.2f));
        foreach (var side in new[] { -16.4f, 16.4f })
        {
            solids.Beam(middle + new Vector3(side, 0, 0.6f), middle + new Vector3(side, 17, 0.6f), 1.2f, 1.2f, new Color(138, 96, 62), Plain(0.6f, 0, 0.2f));
            city.Obstacles.AddPost(new Vector2(middle.X + side, middle.Z + 0.6f), 0.8f);
        }

        for (var i = 0; i < 7; i++)
        {
            AddArch(new(-46, 16 + (i * 14)), new(46, 16 + (i * 14)), 15);
            AddArch(new(-46, 16 + (i * 14)), new(46, 100 - (i * 14)), 16);
        }

        void AddArch(Vector2 from, Vector2 to, float height)
        {
            var points = Enumerable.Range(0, 15).Select(i =>
            {
                var place = Vector2.Lerp(from, to, i / 14f);
                return middle + new Vector3(place.X, height * MathF.Pow(MathF.Sin(i * MathHelper.Pi / 14), 0.6f), place.Y);
            }).ToArray();
            AddTube(solids, points, 0.34f, s_steel, Plain(0.35f, 0.6f));
            foreach (var (end, next) in new[] { (points[0], points[1]), (points[^1], points[^2]) })
            {
                // follows the lean of the tube up to the height of a hood
                var foot = Vector3.Lerp(end, next, 0.07f);
                city.Obstacles.AddPost(new Vector2(foot.X, foot.Z), 0.6f);
            }
        }
    }

    /// <summary>
    /// Sets Ceres on the roof of the Board of Trade. She has no face, because no house was high enough to see it.
    /// </summary>
    private static void AddCeres(MeshBuilder solids, Vector3 place)
    {
        var metal = Plain(0.35f, 0.7f);
        foreach (var (height, width) in new[] { (0f, 11f), (2.4f, 8), (4.8f, 5), (7, 2.8f) })
        {
            solids.Beam(place + new Vector3(-width / 2, height + 2.4f, 0), place + new Vector3(width / 2, height + 2.4f, 0), width, 2.4f, new Color(108, 116, 110), Plain(0.5f, 0.3f));
        }

        var foot = place + new Vector3(0, 9.4f, 0);
        AddBody(solids, foot + new Vector3(0, 2.2f, 0), new(1.05f, 2.6f, 0.9f), s_steel, metal);
        AddBody(solids, foot + new Vector3(0, 5.4f, 0), new(1, 1.9f, 0.7f), s_steel, metal);
        AddBody(solids, foot + new Vector3(0, 7.9f, 0), new(0.5f, 0.75f, 0.5f), s_steel, metal);
        foreach (var side in new[] { -1, 1 })
        {
            solids.Beam(foot + new Vector3(side * 0.9f, 6.6f, 0), foot + new Vector3(side * 1.5f, 3.6f, -0.6f), 0.4f, 0.4f, s_steel, metal);
        }
    }

    /// <summary>
    /// Sets the green owls and the leaves of metal on the roof of the Washington Library.
    /// </summary>
    private static void AddOwls(MeshBuilder solids)
    {
        const float roof = 39;
        var green = new Color(84, 126, 110);
        var metal = Plain(0.55f, 0.3f);
        foreach (var x in new[] { -129.5f, -71.5f })
        {
            foreach (var z in new[] { 246f, 349 })
            {
                var look = MathF.Sign(x + 100);
                solids.Beam(new(x - 2, roof + 1.6f, z), new(x + 2, roof + 1.6f, z), 4, 1.6f, green, metal);
                AddBody(solids, new(x, roof + 4.2f, z), new(1.6f, 2.8f, 1.5f), green, metal);
                AddBody(solids, new(x + (look * 0.3f), roof + 7.2f, z), new(1.25f, 1.15f, 1.25f), green, metal);
                foreach (var side in new[] { -1, 1 })
                {
                    AddBody(solids, new(x + (look * 1.4f), roof + 7.4f, z + (side * 0.5f)), new(0.2f, 0.36f, 0.36f), new Color(196, 170, 96), Plain(0.4f, 0.4f, 0.2f));
                    solids.Beam(new(x + (look * 0.4f), roof + 7.8f, z + (side * 0.8f)), new(x + (look * 0.4f), roof + 9.1f, z + (side * 1.1f)), 0.3f, 0.3f, green, metal);
                    // opens the wings along the walls
                    solids.Beam(new(x, roof + 6, z + (side * 1.3f)), new(x - (look * 0.8f), roof + 3.6f, z + (side * 3.4f)), 0.4f, 2.4f, green, metal);
                }
            }
        }

        for (var z = 256f; z < 342; z += 7)
        {
            foreach (var x in new[] { -131f, -70 })
            {
                solids.Beam(new(x, roof, z), new(x, roof + 2.6f, z), 0.5f, 1.4f, green, metal);
                solids.Beam(new(x, roof + 2.6f, z - 1.1f), new(x, roof + 2.6f, z + 1.1f), 0.5f, 0.6f, green, metal);
            }
        }
    }

    private static void AddGoldenTop(MeshBuilder solids, Vector3 place)
    {
        var gold = new Color(190, 150, 70);
        solids.Beam(place + new Vector3(-6, 9, 0), place + new Vector3(6, 9, 0), 12, 9, new Color(44, 62, 52), Plain(0.5f));
        foreach (var (height, width, tall) in new[] { (9f, 12.6f, 0.8f), (9.8f, 8, 7), (16.8f, 8.6f, 0.7f), (17.5f, 5, 4), (21.5f, 2.6f, 2.6f) })
        {
            solids.Beam(place + new Vector3(-width / 2, height + tall, 0), place + new Vector3(width / 2, height + tall, 0), width, tall, gold, Plain(0.3f, 0.75f, 0.12f));
        }

        solids.Beam(place + new Vector3(0, 24, 0), place + new Vector3(0, 32, 0), 0.4f, 0.4f, gold, Plain(0.3f, 0.75f));
    }

    /// <summary>
    /// Hangs one of the green clocks at a corner of the old store of Marshall Field.
    /// </summary>
    private static void AddClock(MeshBuilder solids, Vector2 corner)
    {
        var green = new Color(66, 104, 88);
        var metal = Plain(0.5f, 0.35f);
        var middle = At(corner + new Vector2(-1.9f, 0), 6.2f);
        solids.Beam(At(corner, 8.2f), At(corner + new Vector2(-2.6f, 0), 8.2f), 0.3f, 0.35f, green, metal);
        solids.Beam(middle + new Vector3(0, 2, 0), middle + new Vector3(0, 1.2f, 0), 0.3f, 0.3f, green, metal);
        AddBody(solids, middle + new Vector3(0, 1.5f, 0), new(0.9f, 0.5f, 0.5f), green, metal);
        AddBody(solids, middle - new Vector3(0, 1.45f, 0), new(0.6f, 0.45f, 0.4f), green, metal);
        const int parts = 20;
        for (var i = 0; i < parts; i++)
        {
            var (a, b) = (Get(i, 1.25f), Get(i + 1, 1.25f));
            solids.Quad(a - new Vector3(0, 0, 0.35f), b - new Vector3(0, 0, 0.35f), b + new Vector3(0, 0, 0.35f), a + new Vector3(0, 0, 0.35f), Vector3.Normalize(a + b - (middle * 2)), green, metal);
            foreach (var side in new[] { -1, 1 })
            {
                var depth = new Vector3(0, 0, side * 0.33f);
                var (c, d) = (Get(i, 1.05f), Get(i + 1, 1.05f));
                solids.Quad(a + depth, b + depth, d + depth, c + depth, new(0, 0, side), green, metal);
                solids.Quad(middle + depth, c + depth, d + depth, middle + depth, new(0, 0, side), new Color(216, 210, 192), Plain(0.5f, 0, 0.35f));
            }
        }

        foreach (var side in new[] { -1, 1 })
        {
            var face = middle + new Vector3(0, 0, side * 0.36f);
            solids.Beam(face, face + new Vector3(side * -0.42f, 0.36f, 0), 0.04f, 0.1f, s_iron, Plain());
            solids.Beam(face, face + new Vector3(side * 0.62f, 0.52f, 0), 0.04f, 0.07f, s_iron, Plain());
            for (var hour = 0; hour < 12; hour++)
            {
                var way = new Vector3(MathF.Sin(hour * MathHelper.Pi / 6), MathF.Cos(hour * MathHelper.Pi / 6), 0);
                solids.Beam(face + (way * 0.84f), face + (way * 0.97f), 0.05f, 0.07f, s_iron, Plain());
            }
        }

        Vector3 Get(int part, float radius)
        {
            return middle + (new Vector3(MathF.Sin(part * MathHelper.TwoPi / parts), MathF.Cos(part * MathHelper.TwoPi / parts), 0) * radius);
        }
    }

    /// <summary>
    /// Writes a text with small squares, a little in front of its wall. The corner is at the top on the left.
    /// </summary>
    private static void AddText(MeshBuilder mesh, string text, Vector3 corner, Vector3 right, float size, Color color, float glow)
    {
        var normal = Vector3.Normalize(Vector3.Cross(right, Vector3.Up));
        foreach (var (i, letter) in text.Index())
        {
            for (var row = 0; row < 7; row++)
            {
                for (var column = 0; column < 5; column++)
                {
                    if ((s_letters[letter][row] & (16 >> column)) == 0)
                    {
                        continue;
                    }

                    var from = corner + (right * ((i * 6) + column) * size) - new Vector3(0, row * size, 0);
                    var (across, down) = (right * size, new Vector3(0, -size, 0));
                    mesh.Quad(from, from + across, from + across + down, from + down, normal, color, Plain(0.5f, 0, glow));
                }
            }
        }
    }

    private static void AddBody(MeshBuilder mesh, Vector3 middle, Vector3 half, Color color, Vector4 style)
    {
        const int rings = 8;
        const int parts = 12;
        for (var i = 0; i < rings; i++)
        {
            for (var j = 0; j < parts; j++)
            {
                var (a, b, c, d) = (Get(i, j), Get(i, j + 1), Get(i + 1, j + 1), Get(i + 1, j));
                mesh.Quad(middle + (a * half), middle + (b * half), middle + (c * half), middle + (d * half), Vector3.Normalize((a + b + c + d) / half), color, style);
            }
        }

        static Vector3 Get(int ring, int part)
        {
            var (down, around) = (ring * MathHelper.Pi / rings, part * MathHelper.TwoPi / parts);
            return new Vector3(MathF.Sin(down) * MathF.Cos(around), MathF.Cos(down), MathF.Sin(down) * MathF.Sin(around));
        }
    }

    private static void AddTube(MeshBuilder mesh, IReadOnlyList<Vector3> points, float width, Color color, Vector4 style)
    {
        for (var i = 0; i < points.Count - 1; i++)
        {
            mesh.Beam(points[i], points[i + 1], width, width, color, style);
        }
    }

    private static List<Vector3> Smooth(Vector3[] points)
    {
        const int steps = 5;
        var line = new List<Vector3>();
        for (var i = 0; i < points.Length - 1; i++)
        {
            for (var j = 0; j < steps; j++)
            {
                line.Add(Vector3.CatmullRom(points[Math.Max(0, i - 1)], points[i], points[i + 1], points[Math.Min(points.Length - 1, i + 2)], j / (float)steps));
            }
        }

        line.Add(points[^1]);
        return line;
    }
}
