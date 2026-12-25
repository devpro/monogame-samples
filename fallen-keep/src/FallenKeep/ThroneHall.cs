using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Fills the hall of the Queen: high windows, pillars, torn banners, and the throne at its end.
/// </summary>
public static class ThroneHall
{
    private const float Middle = Depths.Throne;
    private const float Deep = Depths.Deep;
    private const float Side = 13;
    private const float ThroneZ = -28.4f;

    private static readonly Color s_frame = new(0.42f, 0.46f, 0.52f, 0.6f);
    private static readonly Color s_cloth = new(0.50f, 0.07f, 0.08f, 0.2f);
    private static readonly Color s_door = new(0.7f, 0.66f, 0.62f, 0f);

    public static void Build(Castle castle, string assets)
    {
        var hall = Depths.Rooms[10];
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var z in new[] { -10f, -2, 6, 14, 22, 30 })
            {
                Crypt.AddPillar(castle, hall, Middle + (side * 8), z, 0.75f);
            }

            foreach (var z in new[] { -14f, 2, 18 })
            {
                castle.AddBrazier(Middle + (side * 6.2f), z);
            }

            foreach (var z in new[] { -22f, -14, -6, 2, 10, 18, 26 })
            {
                AddWindow(castle, side, z);
            }

            foreach (var z in new[] { -10f, 6, 22 })
            {
                // hangs from the pillars, and looks at the one who comes in
                castle.AddCloth(new Vector3(Middle + (side * 8), Deep + 9.4f, z + 0.95f), 0, 1.5f, 5.4f, 0.12f);
            }

            castle.AddCloth(new Vector3(Middle + (side * 4.6f), Deep + 12.5f, -31.6f), 0, 2.4f, 9, 0.1f);
            castle.AddBrazier(Middle + (side * 3), -25.6f);
            Crypt.AddCandles(castle, new Vector3(Middle + (side * 2), Deep + Depths.DaisHeight, -26.6f), 6);
        }

        BuildThrone(castle, assets);
        BuildEntrance(castle, assets);
    }

    private static void BuildThrone(Castle castle, string assets)
    {
        const float size = 3.4f;
        var floor = Deep + Depths.DaisHeight;
        var wall = castle.Shapes[Stone.Wall];
        (wall.Place, wall.Tint) = (Matrix.Identity, s_frame);
        wall.AddBox(Middle - 1.7f, floor, ThroneZ - 1.7f, Middle + 1.7f, floor + 0.22f, ThroneZ + 1.5f);
        castle.AddModel(GltfModel.Load(Path.Combine(assets, "Queen/throne.glb")), Matrix.CreateScale(size) * Matrix.CreateTranslation(Middle, floor + 0.22f, ThroneZ),
            new Color(0.5f, 0.46f, 0.44f, 0f));
        castle.Obstacles.AddWall(Middle - 1.7f, ThroneZ - 1.7f, Middle + 1.7f, ThroneZ + 1.5f);

        // lets one ray fall on the throne, so that it is seen from the door
        Crypt.AddRay(castle, new Vector3(Middle, floor, ThroneZ + 1), 2.3f, 12);
        Crypt.AddRay(castle, new Vector3(Middle + 1.5f, Deep, 10), 1.8f, 14);

        // leads the eye along a worn cloth, from the door to the throne
        (wall.Place, wall.Tint) = (Matrix.Identity, s_cloth);
        for (var z = 36f; z > ThroneZ + 1.6f; z -= 0.5f)
        {
            var y = Land.GetFloor(Middle, z - 0.25f) + 0.012f;
            wall.AddSide(new(Middle - 1.5f, y, z), new(Middle + 1.5f, y, z), new(Middle + 1.5f, y, z - 0.5f), new(Middle - 1.5f, y, z - 0.5f),
                Vector3.Up, Vector3.Up, Vector3.Up, Vector3.Up, GetUv(0, z), GetUv(1, z), GetUv(1, z - 0.5f), GetUv(0, z - 0.5f));
        }

        // stretches one even spot of a single stone over the whole cloth, so that no joint of the wall shows in it
        static Vector2 GetUv(float side, float z)
        {
            return new Vector2(0.283f + (side * 0.012f), 0.72f + (z * 0.0018f));
        }
    }

    private static void BuildEntrance(Castle castle, string assets)
    {
        castle.AddModel(castle.Door, Matrix.CreateScale(1.35f) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(Middle, Deep + 0.02f, 49.7f), s_door);
        castle.Obstacles.AddWall(Middle - 1.6f, 49.5f, Middle + 1.6f, 50);
        castle.AddShrine("Hall of the Veil", Middle - 2.8f, 42.5f);
        castle.AddBrazier(Middle + 3.9f, 45.3f);
        var statue = GltfModel.Load(Path.Combine(assets, "Castle/gothic_statue/gothic_statue.gltf"));
        castle.AddModel(statue, Matrix.CreateScale(1.7f) * Matrix.CreateRotationY(-MathHelper.PiOver2) * Matrix.CreateTranslation(Middle + 4.1f, Deep, 40.8f),
            new Color(0.5f, 0.51f, 0.53f, 0.5f));
        castle.Obstacles.AddRound(Middle + 4.1f, 40.8f, 0.8f);
    }

    /// <summary>
    /// Cuts a high window into a side wall, with pale daylight behind it.
    /// </summary>
    private static void AddWindow(Castle castle, int side, float z)
    {
        const float half = 1;
        const float low = 3.2f;
        const float high = 7.6f;
        const float point = 9.2f;
        var place = Matrix.CreateRotationY(-side * MathHelper.PiOver2) * Matrix.CreateTranslation(Middle + (side * Side), Deep, z);
        var (glass, wall) = (castle.Shapes[Stone.Day], castle.Shapes[Stone.Wall]);
        (glass.Place, wall.Place, wall.Tint) = (place, place, s_frame);
        glass.AddSide(new(-half, low, 0.04f), new(half, low, 0.04f), new(half, high, 0.04f), new(-half, high, 0.04f));
        glass.AddSide(new(-half, high, 0.04f), new(half, high, 0.04f), new(0, point, 0.04f), new(0, point, 0.04f));

        wall.AddBox(-half - 0.25f, low - 0.3f, 0, half + 0.25f, low, 0.42f);
        foreach (var bar in new[] { -half - 0.09f, -half / 3, half / 3, half + 0.09f })
        {
            var thick = MathF.Abs(bar) > half ? 0.12f : 0.045f;
            wall.AddBox(bar - thick, low, 0, bar + thick, MathF.Abs(bar) > half ? high : high + 0.95f, 0.22f);
        }

        for (var y = low + 1.1f; y <= high; y += 1.1f)
        {
            wall.AddBox(-half, y - 0.035f, 0, half, y + 0.035f, 0.14f);
        }

        foreach (var end in new[] { -1, 1 })
        {
            // leans two stones against each other over the glass
            var angle = MathF.Atan2(point - high, half);
            wall.Place = Matrix.CreateRotationZ(end * -angle) * Matrix.CreateTranslation(end * (half + 0.09f), high, 0) * place;
            var length = MathF.Sqrt((half * half) + ((point - high) * (point - high))) + 0.2f;
            wall.AddBox(end > 0 ? -length : 0, -0.02f, 0, end > 0 ? 0 : length, 0.24f, 0.22f);
        }

        wall.Place = Matrix.Identity;
        castle.Lamps.Add(new Lamp(new Vector3(Middle + (side * (Side - 1.6f)), Deep + 4.6f, z), new Vector3(0.85f, 0.95f, 1.02f), 9));
    }
}
