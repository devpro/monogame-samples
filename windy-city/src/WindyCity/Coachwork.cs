using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Builds the bus and the van of the traffic from simple shapes. They look to +X, as the models of the cars do.
/// </summary>
public static class Coachwork
{
    /// <summary>
    /// Is where the middle of each one stands, so that all of it falls into one block of the mesh.
    /// </summary>
    public static readonly Vector3 Origin = new(50, 0, 50);

    private static readonly Color s_glass = new(34, 40, 46);
    private static readonly Color s_rubber = new(30, 30, 32);

    public static readonly Color[] Vans = [new(186, 188, 188), new(92, 66, 44), new(48, 66, 96), new(150, 152, 150)];

    public static MeshBuilder CreateBus()
    {
        const float half = 1.27f;
        var mesh = new MeshBuilder();
        var white = new Color(196, 198, 198);
        Extrude(mesh, [new(-6, 0.36f), new(5.95f, 0.36f), new(6.02f, 1.15f), new(5.9f, 2.95f), new(5.65f, 3.12f), new(-5.8f, 3.12f), new(-6, 2.9f)], half, white, MeshBuilder.Plain(0.35f, 0.1f));
        // holds the cooling of the roof
        Extrude(mesh, [new(-4.6f, 3.12f), new(-1.8f, 3.12f), new(-2.1f, 3.36f), new(-4.4f, 3.36f)], 0.9f, new Color(168, 170, 170), MeshBuilder.Plain(0.6f));
        foreach (var side in new[] { -1, 1 })
        {
            Panel(mesh, side, half + 0.006f, -6, 5.98f, 0.62f, 0.9f, new Color(40, 78, 142));
            Panel(mesh, side, half + 0.006f, -6, 5.98f, 0.94f, 1.02f, new Color(166, 48, 48));
            for (var i = 0; i < 8; i++)
            {
                // leaves the room of the front door on the right side
                if (side == 1 && i == 7)
                {
                    continue;
                }

                Panel(mesh, side, half + 0.008f, -5.5f + (i * 1.36f), -5.5f + (i * 1.36f) + 1.28f, 1.38f, 2.62f, s_glass, 0.08f);
            }

            foreach (var x in new[] { 3.4f, -3.3f })
            {
                AddWheel(mesh, x, side, half, 0.48f);
            }
        }

        Panel(mesh, 1, half + 0.012f, 4.35f, 5.55f, 0.48f, 2.66f, s_glass, 0.08f);
        Panel(mesh, 1, half + 0.016f, 4.92f, 4.98f, 0.48f, 2.66f, white);
        Panel(mesh, 1, half + 0.012f, -0.6f, 0.6f, 0.48f, 2.66f, s_glass, 0.08f);
        Panel(mesh, 1, half + 0.016f, -0.03f, 0.03f, 0.48f, 2.66f, white);
        Front(mesh, new(6.03f, 1.16f), new(5.935f, 2.55f), 1.14f, s_glass, MeshBuilder.Plain(0.08f));
        Front(mesh, new(5.93f, 2.62f), new(5.91f, 2.92f), 1.0f, new Color(26, 26, 28), MeshBuilder.Plain(0.3f));
        Front(mesh, new(5.945f, 2.7f), new(5.93f, 2.84f), 0.62f, new Color(222, 148, 62), MeshBuilder.Plain(0.4f, 0, 0.6f));
        Front(mesh, new(-6.01f, 1.5f), new(-6.01f, 2.5f), 0.95f, s_glass, MeshBuilder.Plain(0.08f));
        AddLamps(mesh, 6.0f, 0.74f, -6.012f, 0.9f, 0.95f);
        return mesh;
    }

    public static MeshBuilder CreateVan(Color color)
    {
        const float half = 1.02f;
        var mesh = new MeshBuilder();
        Extrude(
            mesh, [new(-3.1f, 0.42f), new(3.02f, 0.42f), new(3.12f, 0.62f), new(3.05f, 1.08f), new(2.5f, 1.32f), new(1.72f, 2.32f), new(1.4f, 2.5f), new(-3, 2.52f), new(-3.1f, 2.38f)], half, color,
            MeshBuilder.Plain(0.35f, 0.15f));
        Front(mesh, new(2.485f, 1.37f), new(1.775f, 2.28f), 0.9f, s_glass, MeshBuilder.Plain(0.08f));
        Front(mesh, new(3.1f, 0.68f), new(3.065f, 0.98f), 0.55f, new Color(40, 41, 43), MeshBuilder.Plain(0.5f));
        Front(mesh, new(-3.108f, 1.45f), new(-3.108f, 2.15f), 0.8f, s_glass, MeshBuilder.Plain(0.1f));
        foreach (var side in new[] { -1, 1 })
        {
            // follows the slope of the windscreen
            var z = (half + 0.006f) * side;
            mesh.Quad(At(0.85f, 1.36f, z), At(2.2f, 1.36f, z), At(1.62f, 2.1f, z), At(0.85f, 2.1f, z), new Vector3(0, 0, side), s_glass, MeshBuilder.Plain(0.08f));
            Panel(mesh, side, half + 0.005f, -3.08f, 3.05f, 0.42f, 0.62f, s_rubber);
            foreach (var x in new[] { 2.15f, -2.05f })
            {
                AddWheel(mesh, x, side, half, 0.36f);
            }
        }

        AddLamps(mesh, 3.1f, 0.86f, -3.11f, 1.1f, 0.78f);
        return mesh;
    }

    /// <summary>
    /// Builds a low boat with benches, which goes under the bridges of the river.
    /// </summary>
    public static MeshBuilder CreateBoat()
    {
        var mesh = new MeshBuilder();
        var white = new Color(188, 190, 190);
        Extrude(mesh, [new(-10, -0.4f), new(8.2f, -0.4f), new(10.4f, 1.15f), new(-10.2f, 0.95f)], 2.3f, white, MeshBuilder.Plain(0.4f, 0.1f));
        Extrude(mesh, [new(-9.4f, 0.95f), new(3.2f, 0.95f), new(3, 2.05f), new(-9.2f, 2.05f)], 1.9f, new Color(172, 176, 178), MeshBuilder.Plain(0.4f));
        foreach (var side in new[] { -1, 1 })
        {
            Panel(mesh, side, 2.31f, -10, 8.6f, 0.45f, 0.62f, new Color(40, 78, 142));
            for (var i = 0; i < 8; i++)
            {
                Panel(mesh, side, 1.91f, -8.9f + (i * 1.45f), -7.65f + (i * 1.45f), 1.25f, 1.85f, s_glass, 0.08f);
            }
        }

        for (var i = 0; i < 9; i++)
        {
            Extrude(mesh, [new(-8.6f + (i * 1.2f), 2.05f), new(-8.1f + (i * 1.2f), 2.05f), new(-8.1f + (i * 1.2f), 2.4f), new(-8.6f + (i * 1.2f), 2.55f)], 1.5f, new Color(58, 92, 138), MeshBuilder.Plain(0.7f));
        }

        return mesh;
    }

    private static Vector3 At(float x, float y, float z)
    {
        return Origin + new Vector3(x, y, z);
    }

    /// <summary>
    /// Makes a body from its outline seen from the side.
    /// </summary>
    private static void Extrude(MeshBuilder mesh, Vector2[] outline, float half, Color color, Vector4 style)
    {
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            var normal = Vector2.Normalize(new Vector2(b.Y - a.Y, a.X - b.X));
            mesh.Quad(At(a.X, a.Y, -half), At(b.X, b.Y, -half), At(b.X, b.Y, half), At(a.X, a.Y, half), new Vector3(normal, 0), color, style);
            foreach (var side in new[] { -1, 1 })
            {
                mesh.Quad(At(middle.X, middle.Y, half * side), At(a.X, a.Y, half * side), At(b.X, b.Y, half * side), At(middle.X, middle.Y, half * side), new Vector3(0, 0, side), color, style);
            }
        }
    }

    private static void Panel(MeshBuilder mesh, int side, float away, float left, float right, float low, float high, Color color, float roughness = 0.35f)
    {
        var z = away * side;
        mesh.Quad(At(left, low, z), At(right, low, z), At(right, high, z), At(left, high, z), new Vector3(0, 0, side), color, MeshBuilder.Plain(roughness));
    }

    private static void Front(MeshBuilder mesh, Vector2 low, Vector2 high, float half, Color color, Vector4 style)
    {
        var normal = Vector3.Normalize(new Vector3(high.Y - low.Y, low.X - high.X, 0)) * (low.X < 0 ? new Vector3(-1, 1, 1) : Vector3.One);
        mesh.Quad(At(low.X, low.Y, -half), At(low.X, low.Y, half), At(high.X, high.Y, half), At(high.X, high.Y, -half), normal, color, style);
    }

    private static void AddLamps(MeshBuilder mesh, float front, float frontHeight, float back, float backHeight, float aside)
    {
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var (x, y, color, glow) in new[] { (front + 0.035f, frontHeight, new Color(206, 206, 196), 0.15f), (back, backHeight, new Color(150, 34, 32), 0.2f) })
            {
                var (near, far) = ((aside - 0.17f) * side, (aside + 0.17f) * side);
                mesh.Quad(At(x, y - 0.1f, near), At(x, y - 0.1f, far), At(x, y + 0.1f, far), At(x, y + 0.1f, near), new Vector3(MathF.Sign(x), 0, 0), color, MeshBuilder.Plain(0.2f, 0, glow));
            }
        }
    }

    private static void AddWheel(MeshBuilder mesh, float x, int side, float half, float radius)
    {
        AddDisc(radius * 1.22f, half + 0.01f, new Color(16, 16, 17), 0.9f, 0);
        AddDisc(radius, half + 0.02f, s_rubber, 0.9f, 0);
        AddDisc(radius * 0.6f, half + 0.03f, new Color(142, 144, 146), 0.4f, 0.6f);

        void AddDisc(float size, float away, Color color, float roughness, float metal)
        {
            const int sides = 16;
            for (var i = 0; i < sides; i++)
            {
                // cuts the arch at the lower border of the body, and lets the wheel reach the road
                mesh.Quad(Get(0, 0), Get(i, size), Get(i + 1, size), Get(0, 0), new Vector3(0, 0, side), color, MeshBuilder.Plain(roughness, metal));
            }

            Vector3 Get(int point, float reach)
            {
                var angle = point * MathHelper.TwoPi / sides;
                return At(x + (MathF.Cos(angle) * reach), MathF.Max(radius + (MathF.Sin(angle) * reach), size > radius ? 0.36f : 0), away * side);
            }
        }
    }
}
