using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace QuietVale;

/// <summary>
/// Builds the boats, the palms and the sun dials from simple shapes, because no pack of the sample has one.
/// </summary>
public static class Craft
{
    private static readonly Vector3 s_wood = new(0.56f, 0.38f, 0.26f);
    private static readonly Vector3 s_pale = new(0.74f, 0.56f, 0.38f);
    private static readonly Vector3 s_dark = new(0.36f, 0.26f, 0.22f);
    private static readonly Vector3 s_sail = new(0.94f, 0.88f, 0.76f);
    private static readonly Vector3 s_blue = new(0.32f, 0.46f, 0.66f);
    private static readonly Vector3 s_trunk = new(0.6f, 0.47f, 0.34f);
    private static readonly Vector3 s_leaf = new(0.36f, 0.56f, 0.3f);
    private static readonly Vector3 s_youngLeaf = new(0.48f, 0.64f, 0.34f);
    private static readonly Vector3 s_stone = new(0.72f, 0.68f, 0.62f);
    private static readonly Vector3 s_warmStone = new(0.8f, 0.72f, 0.58f);
    private static readonly Vector3 s_brass = new(0.82f, 0.62f, 0.32f);
    private static readonly Vector3 s_glass = new(0.96f, 0.9f, 0.72f);

    public static bool IsCraft(string name)
    {
        return name.StartsWith("craft/", StringComparison.Ordinal);
    }

    public static IReadOnlyList<(Vector3 Color, VertexPositionNormalTexture[] Vertices)> Build(string name)
    {
        var faces = new Dictionary<Vector3, List<VertexPositionNormalTexture>>();
        switch (name)
        {
            case "craft/ship":
                AddShip(faces, Matrix.Identity, true);
                break;
            case "craft/wreck":
                AddShip(faces, Matrix.CreateScale(0.7f) * Matrix.CreateRotationZ(0.42f) * Matrix.CreateRotationX(0.12f) * Matrix.CreateTranslation(0, 0.1f, 0), false);
                break;
            case "craft/wheel":
                AddWheel(faces);
                break;
            case "craft/palm":
                AddPalm(faces);
                break;
            case "craft/foot":
                AddColumn(faces, Vector3.Zero, 0.62f, 0.5f, 0.75f, s_stone);
                AddColumn(faces, new Vector3(0, 0.75f, 0), 0.6f, 0.6f, 0.16f, s_warmStone);
                break;
            case "craft/glass":
                AddColumn(faces, Vector3.Zero, 0.7f, 0.5f, 0.8f, s_stone);
                AddDisc(faces, Matrix.CreateRotationX(-1) * Matrix.CreateTranslation(0, 1.55f, 0), 0.85f);
                break;
            case "craft/mirror":
                AddBox(faces, Matrix.Identity, new Vector3(0, 0.12f, 0), new Vector3(0.2f, 0.24f, 0.2f), s_brass);
                AddDisc(faces, Matrix.CreateTranslation(0, 0.86f, 0), 0.7f);
                break;
            case "craft/first":
                AddColumn(faces, new Vector3(0, -0.4f, 0), 2.1f, 1.9f, 0.9f, s_stone);
                AddColumn(faces, new Vector3(0, 0.5f, 0), 1.35f, 1.5f, 3.2f, s_warmStone);
                AddColumn(faces, new Vector3(0, 3.7f, 0), 1.5f, 0.35f, 1.9f, s_warmStone);
                break;
            default:
                AddHull(faces, Matrix.CreateTranslation(0, -0.3f, 0), 2.4f, 0.95f, 0.85f, s_blue);
                AddBox(faces, Matrix.Identity, new Vector3(0, 0.36f, -0.7f), new Vector3(1.5f, 0.08f, 0.34f), s_pale);
                AddBox(faces, Matrix.Identity, new Vector3(0, 0.36f, 0.7f), new Vector3(1.5f, 0.08f, 0.34f), s_pale);
                AddBox(faces, Matrix.CreateRotationY(0.2f), new Vector3(0.25f, 0.46f, 0), new Vector3(0.08f, 0.08f, 2.9f), s_dark);
                break;
        }

        return [.. faces.Select(part => (part.Key, part.Value.ToArray()))];
    }

    private static void AddShip(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Matrix world, bool isWhole)
    {
        AddHull(faces, world * Matrix.CreateTranslation(0, -1.5f, 0), 9, 2.9f, 5, s_wood);
        AddBox(faces, world, new Vector3(0, 3.6f, 6.2f), new Vector3(2.7f, 2.2f, 2.8f), s_pale);
        AddMast(new Vector3(0, 0, -2.6f), isWhole ? 13 : 4.4f);
        AddMast(new Vector3(0, 0, 2.6f), isWhole ? 11 : 7);

        void AddMast(Vector3 foot, float height)
        {
            AddBox(faces, world, foot + new Vector3(0, height / 2, 0), new Vector3(0.3f, height, 0.3f), s_dark);
            if (!isWhole)
            {
                return;
            }

            AddBox(faces, world, foot + new Vector3(0, height * 0.88f, 0.2f), new Vector3(5.4f, 0.18f, 0.18f), s_dark);
            // rolls the sail under its yard, because the ship has not left for years
            AddBox(faces, world, foot + new Vector3(0, (height * 0.88f) - 0.35f, 0.2f), new Vector3(5, 0.52f, 0.46f), s_sail);
        }
    }

    private static void AddPalm(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces)
    {
        const int parts = 6;
        var top = Vector3.Zero;
        for (var i = 0; i < parts; i++)
        {
            // leans more and more, as a tree in the wind of the sea does
            var size = 0.44f - (0.04f * i);
            AddColumn(faces, new Vector3(0.05f * i * i, i * 0.95f, 0), size, size * 0.8f, 1.02f, s_trunk);
            top = new Vector3(0.05f * i * i, (i + 1) * 0.95f, 0);
        }

        const int leaves = 9;
        for (var i = 0; i < leaves; i++)
        {
            var turn = Matrix.CreateRotationY(i * MathHelper.TwoPi / leaves) * Matrix.CreateTranslation(top);
            var lift = i % 2 == 0 ? 0.75f : 0.3f;
            var color = i % 2 == 0 ? s_youngLeaf : s_leaf;
            (float Out, float Up, float Half)[] ribs = [(0, 0, 0.12f), (0.9f, lift, 0.42f), (1.9f, lift * 0.75f, 0.44f), (2.8f, -0.55f, 0.06f)];
            for (var rib = 1; rib < ribs.Length; rib++)
            {
                var (a, b) = (ribs[rib - 1], ribs[rib]);
                foreach (var side in new[] { -1, 1 })
                {
                    // folds the leaf along its middle, so that the light shows its two halves
                    AddQuad(faces, turn, new Vector3(a.Out, a.Up, 0), new Vector3(b.Out, b.Up, 0), new Vector3(b.Out, b.Up - (0.5f * b.Half), side * b.Half),
                        new Vector3(a.Out, a.Up - (0.5f * a.Half), side * a.Half), Vector3.Up, color);
                }
            }
        }
    }

    private static void AddColumn(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Vector3 foot, float low, float high, float height, Vector3 color)
    {
        const int sides = 7;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (GetSide(i), GetSide(i + 1));
            var top = foot + new Vector3(0, height, 0);
            AddQuad(faces, Matrix.Identity, foot + (a * low), foot + (b * low), top + (b * high), top + (a * high), a + b, color);
            AddQuad(faces, Matrix.Identity, top, top + (a * high), top + (b * high), top, Vector3.Up, color);
        }

        static Vector3 GetSide(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        }
    }

    /// <summary>
    /// Makes a round mirror that looks to the south, in a frame of brass.
    /// </summary>
    private static void AddDisc(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Matrix world, float radius)
    {
        const int sides = 12;
        foreach (var (size, depth, color) in new[] { (radius, 0, s_brass), (radius * 0.8f, 0.05f, s_glass) })
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (GetSide(i) * size, GetSide(i + 1) * size);
                var front = new Vector3(0, 0, 0.06f + depth);
                AddQuad(faces, world, front, front + a, front + b, front, Vector3.Backward, color);
                AddQuad(faces, world, a - front, a + front, b + front, b - front, a + b, s_brass);
                AddQuad(faces, world, -front, a - front, b - front, -front, Vector3.Forward, s_brass);
            }
        }

        static Vector3 GetSide(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0);
        }
    }

    private static void AddWheel(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces)
    {
        AddBox(faces, Matrix.Identity, new Vector3(-0.55f, 0.6f, 0), new Vector3(0.22f, 1.2f, 0.5f), s_dark);
        AddBox(faces, Matrix.Identity, new Vector3(0.55f, 0.6f, 0), new Vector3(0.22f, 1.2f, 0.5f), s_dark);
        AddBox(faces, Matrix.Identity, new Vector3(0, 1.15f, 0), new Vector3(1.5f, 0.2f, 0.2f), s_pale);
        for (var i = 0; i < 4; i++)
        {
            var turn = Matrix.CreateRotationX(i * MathHelper.PiOver4) * Matrix.CreateTranslation(0.85f, 1.15f, 0);
            AddBox(faces, turn, Vector3.Zero, new Vector3(0.12f, 2, 0.14f), s_wood);
        }
    }

    /// <summary>
    /// Shapes a hull from a few ribs: wide in the middle, and closed and higher at the two ends.
    /// </summary>
    private static void AddHull(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Matrix world, float half, float width, float height, Vector3 rim)
    {
        const int ribs = 8;
        for (var i = 0; i < ribs; i++)
        {
            var (from, to) = (GetRib((i * 2f / ribs) - 1), GetRib(((i + 1) * 2f / ribs) - 1));
            foreach (var side in new[] { -1, 1 })
            {
                var flip = new Vector3(side, 1, 1);
                AddQuad(faces, world, from.Keel, to.Keel, to.Belly * flip, from.Belly * flip, new Vector3(side, -1, 0), s_dark);
                AddQuad(faces, world, from.Belly * flip, to.Belly * flip, to.Top * flip, from.Top * flip, new Vector3(side, 0, 0), s_wood);
                AddQuad(faces, world, from.Top * flip, to.Top * flip, to.Edge * flip, from.Edge * flip, new Vector3(side, 1, 0), rim);
            }

            // lays the deck a little under the border
            var drop = new Vector3(1, 0.62f, 1);
            AddQuad(faces, world, from.Top * drop, to.Top * drop, to.Top * drop * new Vector3(-1, 1, 1), from.Top * drop * new Vector3(-1, 1, 1), Vector3.Up, s_pale);
        }

        (Vector3 Keel, Vector3 Belly, Vector3 Top, Vector3 Edge) GetRib(float at)
        {
            var wide = width * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(at), 2.6f)));
            var rise = 0.28f * height * at * at;
            var z = at * half;
            return (new Vector3(0, rise, z * 0.86f), new Vector3(wide * 0.8f, (height * 0.42f) + rise, z * 0.95f), new Vector3(wide, height + rise, z),
                new Vector3(wide + (0.05f * height), height + (0.12f * height) + rise, z * 1.02f));
        }
    }

    private static void AddBox(Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Matrix world, Vector3 center, Vector3 size, Vector3 color)
    {
        foreach (var normal in new[] { Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward })
        {
            var side = MathF.Abs(normal.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            var other = Vector3.Cross(normal, side);
            var (n, s, o) = (normal * size / 2, side * size / 2, other * size / 2);
            AddQuad(faces, world, center + n - s - o, center + n + s - o, center + n + s + o, center + n - s + o, normal, color);
        }
    }

    private static void AddQuad(
        Dictionary<Vector3, List<VertexPositionNormalTexture>> faces, Matrix world, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector3 color)
    {
        var normal = Vector3.Cross(c - a, d - b);
        normal = normal.LengthSquared() > 0.000001f ? Vector3.Normalize(normal) : outward;
        normal = Vector3.TransformNormal(Vector3.Dot(normal, outward) < 0 ? -normal : normal, world);
        normal.Normalize();
        if (!faces.TryGetValue(color, out var list))
        {
            faces[color] = list = [];
        }

        foreach (var corner in new[] { a, b, c, a, c, d })
        {
            list.Add(new VertexPositionNormalTexture(Vector3.Transform(corner, world), normal, Vector2.Zero));
        }
    }
}
