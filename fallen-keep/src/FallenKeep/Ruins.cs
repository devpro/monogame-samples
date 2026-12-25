using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Places the ruins beside the path: an aqueduct, a chapel with a fire, a graveyard with its crypt, and a watchtower.
/// </summary>
public static class Ruins
{
    public const float AqueductZ = 172;

    // is the side that the images of the ruins need to belong to the same stone as the keep
    private static readonly Color s_stone = new(0.80f, 0.84f, 0.90f, 0.45f);
    private static readonly Color s_grave = new(0.40f, 0.43f, 0.48f, 1f);

    public static Vector2 Chapel { get; } = new(-30, 118);

    public static Vector2 Graveyard { get; } = new(41, 64);

    public static Vector2 Watchtower { get; } = new(-30, 24);

    /// <summary>
    /// Gets the opening of the cave, at the foot of the western cliff. It looks to the east.
    /// </summary>
    public static Vector2 CaveMouth { get; } = new(-70, 156);

    /// <summary>
    /// Gets the places where the land is made flat, with the radius of each one.
    /// </summary>
    public static IReadOnlyList<(Vector2 Middle, float Radius)> Sites { get; } = [(Chapel, 11), (Graveyard, 14), (Watchtower, 8), (CaveMouth + new Vector2(4, 0), 6)];

    public static void Build(Castle castle, string assets)
    {
        castle.Obstacles.IsRuin = true;
        BuildAqueduct(castle, Load("aqueduct"));
        BuildChapel(castle, Load("chapel"));
        BuildGraveyard(castle, Load("gate"), Load("crypt"));
        Place(castle, Load("watchtower"), Watchtower, 17, 1.1f, 0.25f);
        castle.Obstacles.IsRuin = false;

        GltfModel Load(string name)
        {
            return GltfModel.Load(Path.Combine(assets, "Ruins", $"{name}.glb"));
        }
    }

    private static void BuildAqueduct(Castle castle, GltfModel model)
    {
        const float scale = 26;
        // puts the path between the foot of one pier and the fallen beams of the other
        const float arch = (0.15f * scale) - 0.6f;
        var path = Land.GetPath(AqueductZ);
        // leaves a wide gap in the middle, where the first sight of the keep comes through
        foreach (var x in new[] { path - arch - 25.4f, path - arch, 19, 44.4f })
        {
            var low = Enumerable.Range(-12, 25).Min(step => Land.GetHeight(x + step, AqueductZ));
            Place(castle, model, new Vector2(x, AqueductZ), scale, 0, 0.4f, low);
        }
    }

    private static void BuildChapel(Castle castle, GltfModel model)
    {
        const float turn = 1.15f;
        Place(castle, model, Chapel, 14, turn, 0.3f);
        var fire = Chapel + (Knight.ToDirection(turn) * 10.5f);
        castle.AddShrine("Chapel of Ash", fire.X, fire.Y);
    }

    private static void BuildGraveyard(Castle castle, GltfModel gate, GltfModel crypt)
    {
        Place(castle, gate, Graveyard - new Vector2(11.5f, 0), 10, MathHelper.PiOver2, 0.35f);
        Place(castle, crypt, Graveyard + new Vector2(9.5f, 0), 7.6f, -MathHelper.PiOver2, 0.3f);
        // draws the same graves for every game, away from the numbers that grow the land
        var random = new Random(5);
        for (var row = 0; row < 4; row++)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                for (var i = 0; i < 3; i++)
                {
                    // keeps the middle free, for the walk to the crypt and for a fight
                    var place = Graveyard + new Vector2(-6.5f + (row * 3.6f) + Next(-0.4f, 0.4f), side * (4.6f + (i * 2.6f) + Next(-0.3f, 0.3f)));
                    if (random.NextSingle() > 0.14f)
                    {
                        AddGrave(castle, place, -MathHelper.PiOver2 + Next(-0.2f, 0.2f), Next(-0.16f, 0.12f), Next(0.8f, 1.15f), random.NextSingle() < 0.35f);
                    }
                }
            }
        }

        float Next(float low, float high)
        {
            return MathHelper.Lerp(low, high, random.NextSingle());
        }
    }

    private static void AddGrave(Castle castle, Vector2 place, float turn, float lean, float size, bool isCross)
    {
        var wall = castle.Shapes[Stone.Wall];
        var stands = Matrix.CreateScale(size) * Matrix.CreateRotationX(lean) * Matrix.CreateRotationZ(lean * 0.6f) * Matrix.CreateRotationY(turn)
            * Matrix.CreateTranslation(place.X, Land.GetHeight(place.X, place.Y) - 0.2f, place.Y);
        // spreads the image, so that a grave is one stone and not a small wall
        var scale = wall.Scale;
        (wall.Place, wall.Tint, wall.Scale) = (stands, s_grave, 0.07f);
        wall.AddBox(-0.55f, 0, -0.24f, 0.55f, 0.34f, 0.24f);
        if (isCross)
        {
            wall.AddBox(-0.11f, 0.34f, -0.09f, 0.11f, 1.75f, 0.09f);
            wall.AddBox(-0.44f, 1.16f, -0.085f, 0.44f, 1.37f, 0.085f);
        }
        else
        {
            wall.AddBox(-0.4f, 0.34f, -0.1f, 0.4f, 1.1f, 0.1f);
            // rounds the top with a short column that lies on its side
            wall.Place = Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateTranslation(0, 1.1f, -0.1f) * stands;
            wall.AddTube(Vector3.Zero, 0.4f, 0.4f, 0.2f, 20);
            wall.AddDisk(new Vector3(0, 0.2f, 0), 0.4f, 20);
            wall.Place = Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateTranslation(0, 1.1f, 0.1f) * stands;
            wall.AddDisk(new Vector3(0, 0.2f, 0), 0.4f, 20);
        }

        wall.Scale = scale;
        castle.Obstacles.AddRound(place.X, place.Y, 0.42f * size);
    }

    /// <param name="depth">How far the foot of the model goes into the ground.</param>
    private static void Place(Castle castle, GltfModel model, Vector2 middle, float scale, float turn, float depth, float? height = null)
    {
        var ground = height ?? Land.GetHeight(middle.X, middle.Y);
        var world = Matrix.CreateScale(scale) * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(middle.X, ground - depth, middle.Y);
        castle.AddModel(model, world, s_stone);
        foreach (var part in model.Parts)
        {
            castle.Obstacles.AddModel([.. part.Vertices.Select(vertex => Vector3.Transform(vertex.Position, world))], part.Indices);
        }
    }
}
