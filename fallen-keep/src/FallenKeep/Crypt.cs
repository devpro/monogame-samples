using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Builds the masonry of the depths, and the crypt under the graveyard: its pillars, its tombs and its fires.
/// </summary>
public static class Crypt
{
    private const float Cell = 0.5f;
    private const float Middle = Depths.Middle;
    private const float Deep = Depths.Deep;

    private static readonly Color s_wall = new(0.40f, 0.46f, 0.53f, 0.9f);
    private static readonly Color s_rib = new(0.44f, 0.50f, 0.57f, 0.6f);
    private static readonly Color s_floor = new(0.50f, 0.53f, 0.56f, 0.6f);
    private static readonly Color s_tomb = new(0.52f, 0.53f, 0.55f, 0.6f);

    public static void Build(Castle castle, string assets)
    {
        BuildRooms(castle);
        BuildRibs(castle);
        BuildEntrance(castle, assets);
        BuildHalls(castle, assets);
        BuildSideRooms(castle, assets);
        // stands behind the wall of the corridor, where nobody walks
        castle.AddShrine("The Silent Crypt", Middle - 6.4f, 60);
        AddCrate(castle, assets, 0);
        AddCrate(castle, assets, 2);
    }

    /// <summary>
    /// Puts the crate of a treasure, with a lantern beside it that shows it from far.
    /// </summary>
    public static void AddCrate(Castle castle, string assets, int chest)
    {
        var (place, heading) = Depths.Chests[chest];
        var y = Land.GetFloor(place.X, place.Y);
        var stands = Matrix.CreateRotationY(heading) * Matrix.CreateTranslation(place.X, y, place.Y);
        var crate = Matrix.CreateScale(1.55f) * stands;
        castle.AddModel(castle.Crate, crate, new Color(0.85f, 0.8f, 0.75f, 0.1f), part => !Castle.IsLid(part));
        castle.Crates.Add(crate);
        // leaves the lid free
        var side = new Vector3(0.95f, 0, 0.1f);
        castle.AddModel(Load(assets, "wooden_lantern_01"), Matrix.CreateScale(0.95f) * Matrix.CreateRotationY(0.4f) * Matrix.CreateTranslation(side) * stands,
            new Color(1f, 1f, 1f, 0f));
        var flame = Vector3.Transform(side + new Vector3(0, 0.16f, 0), stands);
        castle.Shapes[Stone.Glow].Place = Matrix.CreateTranslation(flame);
        castle.Shapes[Stone.Glow].AddTube(new Vector3(0, -0.05f, 0), 0.018f, 0.004f, 0.08f, 8);
        castle.Lamps.Add(new Lamp(flame + new Vector3(0, 0.25f, 0), new Vector3(1.5f, 0.85f, 0.36f), 5));
        castle.Obstacles.AddRound(place.X, place.Y, 0.55f);
    }

    private static GltfModel Load(string assets, string name)
    {
        return GltfModel.Load(Path.Combine(assets, "Castle", name, $"{name}.gltf"));
    }

    /// <summary>
    /// Walks over a grid, and puts a wall wherever a square of a room touches another height or the rock.
    /// </summary>
    private static void BuildRooms(Castle castle)
    {
        var (wall, slab) = (castle.Shapes[Stone.Crypt], castle.Shapes[Stone.Slab]);
        (wall.Place, wall.Tint, slab.Place, slab.Tint) = (Matrix.Identity, s_wall, Matrix.Identity, s_floor);
        var done = new HashSet<(int, int)>();
        foreach (var room in Depths.Rooms)
        {
            for (var i = (int)MathF.Round(room.Left / Cell); i < (int)MathF.Round(room.Right / Cell); i++)
            {
                for (var j = (int)MathF.Round(room.Top / Cell); j < (int)MathF.Round(room.Bottom / Cell); j++)
                {
                    if (done.Add((i, j)))
                    {
                        AddCell(wall, slab, i * Cell, j * Cell);
                    }
                }
            }
        }
    }

    private static Room? FindRoom(Vector2 place)
    {
        Room? best = null;
        foreach (var room in Depths.Rooms.Where(room => room.Contains(place)))
        {
            best = best is null || room.GetCeiling(place.X) > best.Value.GetCeiling(place.X) ? room : best;
        }

        return best;
    }

    private static void AddCell(MeshBuilder wall, MeshBuilder slab, float x, float z)
    {
        const float half = Cell / 2;
        var middle = new Vector2(x + half, z + half);
        var room = FindRoom(middle)!.Value;
        var floor = Depths.GetFloor(middle.X, middle.Y);
        slab.AddSide(new(x, floor, z + Cell), new(x + Cell, floor, z + Cell), new(x + Cell, floor, z), new(x, floor, z));

        // follows the curve of the vault with the light too, so that no edge shows between two squares
        var (left, right) = (x, x + Cell);
        var (low, high) = (room.GetCeiling(left), room.GetCeiling(right));
        var (normalLeft, normalRight) = (GetVaultNormal(room, left), GetVaultNormal(room, right));
        var (arcLeft, arcRight) = (GetArc(room, left) * wall.Scale, GetArc(room, right) * wall.Scale);
        var (top, bottom) = (z * wall.Scale, (z + Cell) * wall.Scale);
        wall.AddSide(
            new(left, low, z), new(right, high, z), new(right, high, z + Cell), new(left, low, z + Cell),
            normalLeft, normalRight, normalRight, normalLeft, new(top, arcLeft), new(top, arcRight), new(bottom, arcRight), new(bottom, arcLeft));

        AddEdge(wall, room, floor, middle, new Vector2(-1, 0));
        AddEdge(wall, room, floor, middle, new Vector2(1, 0));
        AddEdge(wall, room, floor, middle, new Vector2(0, -1));
        AddEdge(wall, room, floor, middle, new Vector2(0, 1));
    }

    private static Vector3 GetVaultNormal(Room room, float x)
    {
        const float step = 0.05f;
        var slope = (room.GetCeiling(MathF.Min(room.Right, x + step)) - room.GetCeiling(MathF.Max(room.Left, x - step))) / (2 * step);
        return Vector3.Normalize(new Vector3(MathHelper.Clamp(slope, -4, 4), -1, 0));
    }

    /// <summary>
    /// Gets the way along the vault from the left wall, so that its stones keep their size.
    /// </summary>
    private static float GetArc(Room room, float x)
    {
        var (length, height) = (0f, room.GetCeiling(room.Left));
        for (var at = room.Left; at < x - 0.01f; at += 0.25f)
        {
            var next = room.GetCeiling(at + 0.25f);
            length += MathF.Sqrt(0.0625f + ((next - height) * (next - height)));
            height = next;
        }

        return length;
    }

    private static void AddEdge(MeshBuilder wall, Room room, float floor, Vector2 middle, Vector2 way)
    {
        var (edge, along) = (middle + (way * Cell / 2), new Vector2(-way.Y, way.X) * Cell / 2);
        var (from, to) = (edge - along, edge + along);
        var other = middle + (way * Cell);
        var (high1, high2) = (room.GetCeiling(from.X), room.GetCeiling(to.X));
        if (FindRoom(other) is { } next)
        {
            var step = Depths.GetFloor(other.X, other.Y);
            if (step > floor + 0.001f)
            {
                Add(floor, floor, step, step);
            }

            var (low1, low2) = (MathF.Min(high1, next.GetCeiling(from.X)), MathF.Min(high2, next.GetCeiling(to.X)));
            if (high1 - low1 > 0.001f || high2 - low2 > 0.001f)
            {
                Add(low1, low2, high1, high2);
            }

            return;
        }

        Add(floor, floor, high1, high2);

        void Add(float bottom1, float bottom2, float top1, float top2)
        {
            var normal = new Vector3(-way.X, 0, -way.Y);
            var (u1, u2) = (Vector2.Dot(from, along) * 4, Vector2.Dot(to, along) * 4);
            wall.AddSide(
                new(from.X, bottom1, from.Y), new(to.X, bottom2, to.Y), new(to.X, top2, to.Y), new(from.X, top1, from.Y), normal, normal, normal, normal,
                Uv(u1, bottom1), Uv(u2, bottom2), Uv(u2, top2), Uv(u1, top1));
        }

        Vector2 Uv(float u, float y)
        {
            return new Vector2(u, -y) * wall.Scale;
        }
    }

    /// <summary>
    /// Carries the vaults on ribs of stone, which give the eye a measure of the rooms.
    /// </summary>
    private static void BuildRibs(Castle castle)
    {
        (int Room, float[] Rows)[] list =
        [
            (0, [94.5f, 98, 101.5f]), (2, [54.5f, 59, 64, 68, 72.5f, 77]), (5, [29, 34, 40, 46, 51]), (6, [18, 22.5f]), (9, [31, 36, 44, 49]),
            (7, [-12.5f, -7.5f, -0.5f, 6.5f, 12.5f]), (10, [-26, -18, -10, -2, 6, 14, 22, 30]), (11, [38.5f, 43, 47.5f])
        ];
        var wall = castle.Shapes[Stone.Crypt];
        (wall.Place, wall.Tint) = (Matrix.Identity, s_rib);
        foreach (var (index, rows) in list)
        {
            var room = Depths.Rooms[index];
            var width = room.Right - room.Left > 15 ? 0.45f : 0.3f;
            foreach (var z in rows)
            {
                AddRib(wall, room, z, width, width * 0.9f);
                foreach (var (side, x) in new[] { (1, room.Left), (-1, room.Right) })
                {
                    var end = x + (side * width * 0.9f);
                    // leaves the openings of the other rooms free
                    if (Depths.GetDistance(new Vector2(x - (side * 0.6f), z)) > 0)
                    {
                        wall.AddBox(MathF.Min(x, end), room.Floor, z - width, MathF.Max(x, end), room.GetCeiling(end) + 0.1f, z + width);
                        wall.AddBox(MathF.Min(x, end + (side * 0.12f)), room.Floor, z - width - 0.12f, MathF.Max(x, end + (side * 0.12f)), room.Floor + 0.5f, z + width + 0.12f);
                        castle.Obstacles.AddWall(x, z - width, end, z + width);
                    }
                }
            }
        }

        wall.Tint = s_wall;
    }

    private static void AddRib(MeshBuilder wall, Room room, float z, float half, float depth)
    {
        const int steps = 24;
        var (middle, size) = ((room.Left + room.Right) / 2, (room.Right - room.Left) / 2);
        for (var i = 0; i < steps; i++)
        {
            var (a, b) = (At(i), At(i + 1));
            var (c, d) = (Under(a), Under(b));
            wall.AddSide(new(c.X, c.Y, z - half), new(d.X, d.Y, z - half), new(d.X, d.Y, z + half), new(c.X, c.Y, z + half));
            wall.AddSide(new(c.X, c.Y, z + half), new(d.X, d.Y, z + half), new(b.X, b.Y, z + half), new(a.X, a.Y, z + half));
            wall.AddSide(new(d.X, d.Y, z - half), new(c.X, c.Y, z - half), new(a.X, a.Y, z - half), new(b.X, b.Y, z - half));
        }

        // goes around the curve with even steps, or its ends would be too steep
        Vector2 At(int i)
        {
            var x = middle - (size * MathF.Cos(MathF.PI * i / steps));
            return new Vector2(x, room.GetCeiling(x));
        }

        Vector2 Under(Vector2 place)
        {
            var side = (place.X - middle) / size;
            return new Vector2(place.X - (side * depth), place.Y - (depth * MathF.Sqrt(MathF.Max(0, 1 - (side * side)))));
        }
    }

    private static void BuildEntrance(Castle castle, string assets)
    {
        // closes the hall with the door that leads up to the graves
        var door = GltfModel.Load(Path.Combine(assets, "Castle/large_castle_door/large_castle_door.gltf"));
        castle.AddModel(door, Matrix.CreateScale(1.25f) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(Middle, 0.02f, 103.7f),
            new Color(0.7f, 0.66f, 0.62f, 0f));
        castle.Obstacles.AddWall(Middle - 1.4f, 103.5f, Middle + 1.4f, 104);

        // leaves the chamber of the keeper by a stair, whose door looks like the first one
        castle.AddModel(door, Matrix.CreateScale(1.1f) * Matrix.CreateTranslation(Middle + 10.6f, Deep + 0.02f, -15.75f), new Color(0.7f, 0.66f, 0.62f, 0f));
        castle.Obstacles.AddWall(Middle + 9.3f, -16, Middle + 11.9f, -15.5f);
        castle.AddBrazier(Middle - 2.6f, 102.4f);
        castle.AddBrazier(Middle + 2.6f, 93.6f);
        castle.AddModel(Load(assets, "kite_shield"), Matrix.CreateScale(1.1f) * Matrix.CreateRotationX(-0.2f) * Matrix.CreateRotationY(MathHelper.PiOver2)
            * Matrix.CreateTranslation(Middle - 3.75f, 0.78f, 99.6f), new Color(0.8f, 0.75f, 0.7f, 0.1f));
        castle.AddSword(new Vector3(Middle - 3.2f, -0.12f, 100.4f), 0.8f, 0.12f, 1, new Color(0.5f, 0.42f, 0.36f, 0.1f));

        // sets the fires of the corridor on alternate sides, so that each one lights the next steps
        castle.AddBrazier(Middle + 1.75f, 74.8f);
        castle.AddBrazier(Middle - 1.75f, 66);
        castle.AddBrazier(Middle + 1.75f, 56.6f);
    }

    /// <summary>
    /// Fills the two rooms beside the corridor: one for the fire of the knights, and one for what they left.
    /// </summary>
    private static void BuildSideRooms(Castle castle, string assets)
    {
        var (east, west) = (Depths.Rooms[3], Depths.Rooms[4]);
        var shield = Load(assets, "kite_shield");
        foreach (var (room, back) in new[] { (east, east.Right), (west, west.Left) })
        {
            var side = MathF.Sign(back - Middle);
            var middle = (room.Top + room.Bottom) / 2;
            foreach (var z in new[] { room.Top + 0.5f, room.Bottom - 0.5f })
            {
                // stands along the wall, so that the way to the back stays free
                AddCandles(castle, new Vector3(back - (side * 1.7f), Deep, z), 5);
            }

            foreach (var z in new[] { middle - 1.1f, middle + 1.1f })
            {
                castle.AddModel(shield, Matrix.CreateScale(1.15f) * Matrix.CreateRotationY(-side * MathHelper.PiOver2)
                    * Matrix.CreateTranslation(back - (side * 0.12f), Deep + 1.75f, z),
                    new Color(0.75f, 0.7f, 0.68f, 0f));
            }
        }
    }

    private static void BuildHalls(Castle castle, string assets)
    {
        var (hall, chamber) = (Depths.Rooms[5], Depths.Rooms[7]);
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var z in new[] { 31.5f, 37, 43, 48.5f })
            {
                AddPillar(castle, hall, Middle + (side * 5.4f), z, 0.55f);
            }

            foreach (var z in new[] { -10f, -4, 3, 9.5f })
            {
                AddPillar(castle, chamber, Middle + (side * 8.6f), z, 0.7f);
                castle.AddBrazier(Middle + (side * 6.9f), z);
            }

            castle.AddBrazier(Middle + (side * 3.6f), 48.5f);
            castle.AddBrazier(Middle + (side * 3.6f), 28);
        }

        foreach (var (x, z, isOpen) in new[] { (8.1f, 31.5f, false), (8.1f, 37, true), (8.1f, 43, false), (8.1f, 48.5f, false), (-8.1f, 31.5f, true), (-8.1f, 37, false),
            (-8.1f, 43, true), (-8.1f, 48.5f, false) })
        {
            AddTomb(castle, Middle + x, z, isOpen);
        }

        AddTomb(castle, Middle - 11.2f, -7, false);
        AddTomb(castle, Middle + 11.2f, -7, false);
        AddTomb(castle, Middle - 11.2f, 6, true);
        AddTomb(castle, Middle + 11.2f, 6, false);

        var estoc = Load(assets, "antique_estoc");
        foreach (var (x, z, turn) in new[] { (8.1f, 43f, 0.1f), (-11.2f, -7, -0.15f) })
        {
            castle.AddModel(estoc, Matrix.CreateScale(1.05f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateRotationY(turn)
                * Matrix.CreateTranslation(Middle + x, Deep + 1.12f, z + 0.5f), new Color(0.85f, 0.8f, 0.75f, 0f));
        }

        var shield = Load(assets, "kite_shield");
        foreach (var (x, z, turn) in new[] { (-3.2f, 14.75f, MathHelper.Pi), (3.2f, 14.75f, MathHelper.Pi), (-3.4f, 26.25f, 0f), (3.4f, 26.25f, 0f) })
        {
            castle.AddModel(shield, Matrix.CreateScale(1.25f) * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(Middle + x, Deep + 2.5f, z),
                new Color(0.75f, 0.7f, 0.68f, 0f));
        }

        // fills the ossuary with rows of the dead
        var ossuary = Depths.Rooms[9];
        foreach (var z in new[] { 32.5f, 47.5f })
        {
            foreach (var x in new[] { 21.5f, 29.5f })
            {
                AddPillar(castle, ossuary, Middle + x, z, 0.5f);
            }
        }

        foreach (var (x, z, isOpen) in new[] { (19.3f, 34.5f, false), (19.3f, 45.5f, true), (25.5f, 36.6f, true), (25.5f, 43.4f, false), (31.6f, 34.5f, false), (31.6f, 40, true) })
        {
            AddTomb(castle, Middle + x, z, isOpen);
        }

        castle.AddBrazier(Middle + 25.5f, 30.4f);
        castle.AddBrazier(Middle + 25.5f, 49.6f);
        AddRay(castle, new Vector3(Middle + 25.5f, Deep, 40), 1.3f, 6);

        // ends the chamber with the queen in stone, over the place where the keeper prays
        var statue = Load(assets, "gothic_statue");
        castle.AddModel(statue, Matrix.CreateScale(2.7f) * Matrix.CreateTranslation(Middle, Deep + 0.9f, -13.2f), new Color(0.5f, 0.51f, 0.53f, 0.5f));
        var wall = castle.Shapes[Stone.Wall];
        (wall.Place, wall.Tint) = (Matrix.Identity, s_tomb);
        wall.AddBox(Middle - 3.4f, Deep - 0.1f, -16, Middle + 3.4f, Deep + 0.45f, -11.6f);
        wall.AddBox(Middle - 2.8f, Deep + 0.45f, -16, Middle + 2.8f, Deep + 0.9f, -12.1f);
        castle.Obstacles.AddWall(Middle - 3.4f, -16, Middle + 3.4f, -11.6f);
        AddCandles(castle, new Vector3(Middle - 2.2f, Deep + 0.9f, -12.5f), 5);
        AddCandles(castle, new Vector3(Middle + 2.2f, Deep + 0.9f, -12.5f), 6);

        // lets the day fall through a hole of the vault, which gives the hall its height
        AddRay(castle, new Vector3(Middle - 0.6f, Deep, 38.5f), 1.7f, 8.4f);
        AddRay(castle, new Vector3(Middle, Deep + 0.5f, -11.4f), 2.2f, 9);
    }

    /// <summary>
    /// Lets a ray of pale daylight fall to a place.
    /// </summary>
    public static void AddRay(Castle castle, Vector3 foot, float width, float height)
    {
        castle.Rays.Add((foot, width, height));
        castle.Lamps.Add(new Lamp(foot + new Vector3(0, height * 0.55f, 0), new Vector3(1.5f, 1.65f, 1.75f), height * 1.35f));
    }

    public static void AddPillar(Castle castle, Room room, float x, float z, float radius)
    {
        var wall = castle.Shapes[Stone.Crypt];
        (wall.Place, wall.Tint) = (Matrix.CreateTranslation(x, room.Floor, z), s_rib);
        var height = room.GetCeiling(x) - room.Floor + 0.2f;
        wall.AddBox(-radius * 1.5f, 0, -radius * 1.5f, radius * 1.5f, 0.35f, radius * 1.5f);
        wall.AddTube(new Vector3(0, 0.35f, 0), radius * 1.4f, radius, 0.35f, 24);
        wall.AddTube(new Vector3(0, 0.7f, 0), radius, radius * 0.94f, height - 2.2f, 24);
        wall.AddTube(new Vector3(0, height - 1.5f, 0), radius * 0.94f, radius * 1.7f, 1.1f, 24);
        wall.AddBox(-radius * 1.7f, height - 0.4f, -radius * 1.7f, radius * 1.7f, height, radius * 1.7f);
        (wall.Place, wall.Tint) = (Matrix.Identity, s_wall);
        castle.Obstacles.AddRound(x, z, radius * 1.45f);
    }

    /// <summary>
    /// Lays a tomb along X, with candles on it or with its lid pushed aside.
    /// </summary>
    private static void AddTomb(Castle castle, float x, float z, bool isOpen)
    {
        var wall = castle.Shapes[Stone.Wall];
        var scale = wall.Scale;
        // spreads the image, so that the tomb is one stone and not a small wall
        (wall.Place, wall.Tint, wall.Scale) = (Matrix.CreateTranslation(x, Deep, z), s_tomb, 0.11f);
        wall.AddBox(-1.3f, 0, -0.65f, 1.3f, 0.2f, 0.65f);
        wall.AddBox(-1.15f, 0.2f, -0.52f, 1.15f, 0.85f, 0.52f);
        if (isOpen)
        {
            var night = castle.Shapes[Stone.Night];
            night.Place = wall.Place;
            night.AddSide(new(-1, 0.86f, 0.4f), new(1, 0.86f, 0.4f), new(1, 0.86f, -0.4f), new(-1, 0.86f, -0.4f));
            wall.Place = Matrix.CreateRotationY(0.32f) * Matrix.CreateTranslation(x + 0.25f, Deep + 0.02f, z + 0.42f);
        }

        wall.AddBox(-1.28f, 0.85f, -0.62f, 1.28f, 1.02f, 0.62f);
        wall.AddBox(-1.12f, 1.02f, -0.48f, 1.12f, 1.1f, 0.48f);
        (wall.Place, wall.Scale) = (Matrix.Identity, scale);
        castle.Obstacles.AddWall(x - 1.3f, z - 0.65f, x + 1.3f, z + 0.65f);
        if (!isOpen)
        {
            AddCandles(castle, new Vector3(x + (x > Middle ? -0.8f : 0.8f), Deep + 1.1f, z), 4);
        }
    }

    public static void AddCandles(Castle castle, Vector3 place, int count)
    {
        var (wax, flame) = (castle.Shapes[Stone.Wall], castle.Shapes[Stone.Glow]);
        var tint = wax.Tint;
        wax.Tint = new Color(0.95f, 0.86f, 0.68f, 0f);
        for (var i = 0; i < count; i++)
        {
            var angle = i * 2.4f;
            var spot = place + (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * (0.07f + (0.05f * i)));
            var height = 0.1f + (0.07f * ((i * 3) % 4));
            (wax.Place, flame.Place) = (Matrix.CreateTranslation(spot), Matrix.CreateTranslation(spot + new Vector3(0, height + 0.01f, 0)));
            wax.AddTube(Vector3.Zero, 0.034f, 0.03f, height, 10);
            wax.AddDisk(new Vector3(0, height, 0), 0.03f, 10);
            flame.AddTube(Vector3.Zero, 0.012f, 0.002f, 0.055f, 6);
        }

        (wax.Place, wax.Tint) = (Matrix.Identity, tint);
        castle.Lamps.Add(new Lamp(place + new Vector3(0, 0.6f, 0), new Vector3(1.1f, 0.62f, 0.26f), 3.6f));
    }
}
