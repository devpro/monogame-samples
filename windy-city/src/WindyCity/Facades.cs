using System.Globalization;
using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// What a wall is made of.
/// </summary>
public enum WallMaterial
{
    Metal,
    Brick,
    Stone,
    Granite,
    Concrete
}

/// <summary>
/// The look of a wall.
/// </summary>
/// <param name="Wall">The color between the windows.</param>
/// <param name="Bay">The width of a bay, in meters.</param>
/// <param name="Floor">The height of a floor.</param>
/// <param name="Width">The part of a bay that is glass.</param>
/// <param name="Height">The part of a floor that is glass.</param>
/// <param name="Material">What the wall is made of.</param>
public sealed record Facade(Color Wall, float Bay, float Floor, float Width, float Height, WallMaterial Material = WallMaterial.Metal);

/// <summary>
/// Chooses how each building looks. The famous ones have their own look, and the map or its number decides for the others.
/// </summary>
public static class Facades
{
    private static readonly (string Name, Facade Facade)[] s_famous =
    [
        ("Willis Tower", new(new(40, 37, 36), 4.6f, 3.9f, 0.84f, 0.6f)),
        ("Aon Center", new(new(206, 204, 198), 3.05f, 3.9f, 0.44f, 1)),
        ("Trump", new(new(146, 156, 166), 1.6f, 3.9f, 0.88f, 0.76f)),
        ("Marina City", new(new(176, 170, 156), 5.6f, 2.8f, 0.9f, 0.5f, WallMaterial.Concrete)),
        ("Wrigley", new(new(214, 210, 196), 3, 3.8f, 0.42f, 0.56f, WallMaterial.Stone)),
        ("Tribune Tower", new(new(172, 164, 146), 2.9f, 3.9f, 0.42f, 0.74f, WallMaterial.Stone)),
        ("Merchandise Mart", new(new(180, 170, 148), 3.4f, 4.2f, 0.46f, 0.6f, WallMaterial.Stone)),
        ("Carbide", new(new(44, 58, 50), 2.8f, 3.7f, 0.42f, 0.62f, WallMaterial.Granite)),
        ("Art Institute", new(new(176, 168, 148), 5, 7, 0.3f, 0.4f, WallMaterial.Stone)),
        ("Cultural Center", new(new(172, 164, 146), 4.6f, 6, 0.44f, 0.66f, WallMaterial.Stone)),
        ("Crain", new(new(200, 200, 196), 3, 3.8f, 1, 0.5f)),
        ("St. Regis", new(new(96, 130, 138), 1.5f, 3.2f, 0.92f, 0.84f)),
        ("Chase Tower", new(new(158, 152, 140), 6, 3.9f, 0.86f, 0.6f, WallMaterial.Granite)),
        ("Prudential", new(new(160, 158, 154), 2.4f, 3.8f, 0.52f, 0.8f, WallMaterial.Stone)),
        ("311 South Wacker", new(new(166, 128, 112), 3, 3.9f, 0.56f, 0.6f, WallMaterial.Granite)),
        ("Macy's", new(new(168, 162, 150), 5, 4.6f, 0.6f, 0.62f, WallMaterial.Granite)),
        ("Rookery", new(new(112, 62, 50), 3.4f, 4.4f, 0.62f, 0.62f, WallMaterial.Brick)),
        ("Monadnock", new(new(84, 58, 50), 3.2f, 3.7f, 0.42f, 0.56f, WallMaterial.Brick)),
        ("Chicago Theatre", new(new(204, 194, 172), 4.6f, 6, 0.4f, 0.5f, WallMaterial.Stone)),
        ("Harold Washington Library", new(new(134, 62, 50), 9, 10, 0.5f, 0.76f, WallMaterial.Brick)),
        ("Chicago Union Station", new(new(176, 168, 150), 5, 6, 0.4f, 0.6f, WallMaterial.Stone)),
        ("City Hall", new(new(168, 162, 148), 5, 4.6f, 0.46f, 0.62f, WallMaterial.Stone)),
        ("Civic Opera", new(new(172, 164, 146), 3.4f, 3.8f, 0.42f, 0.62f, WallMaterial.Stone)),
        ("Old Chicago Post Office", new(new(178, 170, 154), 4, 4.4f, 0.44f, 0.72f, WallMaterial.Stone)),
        ("Auditorium Building", new(new(160, 152, 136), 4.2f, 4.6f, 0.44f, 0.62f, WallMaterial.Granite)),
        ("Reliance", new(new(208, 204, 192), 3.4f, 3.9f, 0.82f, 0.66f, WallMaterial.Stone)),
        ("Field Museum", new(new(206, 202, 190), 5, 8, 0.3f, 0.5f, WallMaterial.Stone)),
        ("Shedd Aquarium", new(new(206, 202, 190), 5, 8, 0.3f, 0.5f, WallMaterial.Stone)),
        ("Daley Center", new(new(92, 62, 50), 7, 5.4f, 0.9f, 0.7f)),
        ("Kluczynski", new(new(38, 38, 40), 1.5f, 3.7f, 0.86f, 0.74f)),
        ("Dirksen", new(new(38, 38, 40), 1.5f, 3.7f, 0.86f, 0.74f)),
        ("Chicago Loop Post Office", new(new(38, 38, 40), 1.5f, 5.7f, 0.9f, 0.86f)),
        ("Pritzker", new(new(158, 116, 80), 3, 6, 0.3f, 0.4f, WallMaterial.Concrete)),
        ("Crown Fountain", new(new(96, 108, 118), 1.2f, 1.2f, 0.92f, 0.92f))
    ];

    private static readonly Color[] s_brick = [new(118, 76, 62), new(130, 90, 70), new(104, 68, 58), new(140, 116, 92), new(112, 92, 78)];
    private static readonly Color[] s_stone = [new(168, 154, 130), new(178, 168, 148), new(158, 140, 116), new(150, 145, 136), new(186, 178, 162)];

    private static readonly Color[] s_modern = [new(52, 50, 50), new(74, 76, 80), new(150, 148, 142), new(110, 116, 122), new(92, 78, 66)];
    private static readonly Color[] s_glass = [new(92, 108, 122), new(78, 96, 104), new(112, 122, 130), new(70, 82, 96)];

    /// <summary>
    /// Gets the names of the buildings that have their own look.
    /// </summary>
    public static IEnumerable<string> FamousNames => s_famous.Select(famous => famous.Name);

    /// <summary>
    /// Tells if a building has its own look, which no model may take away.
    /// </summary>
    public static bool IsFamous(Building building)
    {
        return s_famous.Any(famous => building.Name?.Contains(famous.Name, StringComparison.Ordinal) == true);
    }

    public static Facade Choose(Building building, Random random)
    {
        if (s_famous.FirstOrDefault(famous => building.Name?.Contains(famous.Name, StringComparison.Ordinal) == true).Facade is { } own)
        {
            return own;
        }

        var color = ReadColor(building.Color);
        var chance = random.NextSingle();
        if (building.Material == "glass" || (building.Material is null && building.Height > 110 && chance < 0.55f))
        {
            return new Facade(color ?? Pick(s_glass), 1.5f + (random.Next(3) * 0.4f), 3.8f, 0.9f, 0.72f + (random.NextSingle() * 0.16f));
        }

        // has more brick among the small houses, and more stone among the large ones
        var isBrick = building.Material == "brick" || (color is null ? random.NextSingle() < (building.Height < 30 ? 0.55f : 0.25f) : color.Value.R > color.Value.B * 1.45f);
        return building.Height > 75 && building.Material != "brick"
            ? new Facade(color ?? Pick(s_modern), 2.4f + (random.Next(4) * 0.7f), 3.8f, 0.56f + (random.NextSingle() * 0.32f), 0.52f + (random.NextSingle() * 0.14f), chance < 0.4f ? WallMaterial.Granite : WallMaterial.Concrete)
            : new Facade(color ?? Pick(isBrick ? s_brick : s_stone), 2.8f + (random.Next(3) * 0.5f), 3.7f, 0.38f + (random.NextSingle() * 0.18f), 0.56f + (random.NextSingle() * 0.1f), isBrick ? WallMaterial.Brick : WallMaterial.Stone);

        Color Pick(Color[] colors)
        {
            return Color.Lerp(colors[random.Next(colors.Length)], colors[random.Next(colors.Length)], random.NextSingle() * 0.4f);
        }
    }

    /// <summary>
    /// Reads a color of the map, and takes off its strongest and brightest tones, which no wall has outside.
    /// </summary>
    public static Color? ReadColor(string? text)
    {
        if (text is ['#', ..] && text.Length == 7 && int.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
        {
            var color = new Vector3(value >> 16, (value >> 8) & 255, value & 255) / 255;
            var gray = new Vector3((color.X + color.Y + color.Z) / 3);
            return new Color(Vector3.Clamp(Vector3.Lerp(gray, color, 0.7f), new Vector3(0.14f), new Vector3(0.8f)));
        }

        return text switch
        {
            "white" => new Color(202, 200, 194),
            "black" => new Color(42, 41, 42),
            "gray" or "grey" => new Color(130, 130, 130),
            "brown" => new Color(110, 78, 60),
            "beige" or "tan" => new Color(182, 166, 138),
            "red" => new Color(128, 70, 58),
            "silver" => new Color(152, 156, 160),
            _ => null
        };
    }
}
