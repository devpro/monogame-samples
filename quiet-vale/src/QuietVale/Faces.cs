using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The body and the colors of somebody. A low saturation gives grey hair.
/// </summary>
public sealed record Face(string Model, float Scale, Vector3 Paint, float Saturation, string Rest = "Idle");

/// <summary>
/// Gives each person the same face in every land.
/// </summary>
public static class Faces
{
    private static readonly Dictionary<string, Face> s_faces = new()
    {
        [Landmarks.Maud] = new("Rogue", 0.98f, new(1.02f, 0.98f, 0.98f), 0.3f),
        [Landmarks.Brann] = new("Barbarian", 1.08f, Vector3.One, 1),
        [Landmarks.Pim] = new("Rogue", 0.68f, new(1.06f, 1, 0.86f), 0.8f, "Sit_Floor_Idle"),
        [Landmarks.Osk] = new("Rogue_Hooded", 1.02f, Vector3.One, 1),
        [Landmarks.Hild] = new("Rogue", 1, new(1.16f, 0.92f, 0.8f), 0.25f),
        [Landmarks.Juna] = new("Rogue_Hooded", 0.96f, new(0.88f, 0.88f, 1.2f), 0.3f),
        [Landmarks.Corin] = new("Barbarian", 1.04f, new(0.94f, 1, 1.06f), 0.25f),
        [Landmarks.Wend] = new("Rogue_Hooded", 1.08f, new(1.04f, 1, 0.92f), 0.2f),
        [Landmarks.Keeper] = new("Rogue_Hooded", 1.08f, new(1.04f, 1, 0.92f), 0.2f),
        [Landmarks.Tolla] = new("Barbarian", 1.04f, new(1.1f, 0.96f, 0.84f), 0.6f),
        [Landmarks.Odo] = new("Barbarian", 0.96f, new(0.9f, 0.98f, 1.1f), 0.2f),
        [Landmarks.Sefa] = new("Rogue_Hooded", 1, new(1.1f, 0.84f, 0.92f), 0.35f),
        [Landmarks.Morwen] = new("Rogue", 1.02f, new(1.12f, 0.92f, 0.78f), 0.35f),
        [Landmarks.Gorse] = new("Barbarian", 1.02f, new(0.96f, 0.98f, 1.06f), 0.25f),
        [Landmarks.Ysolt] = new("Rogue_Hooded", 1, new(1.3f, 1.26f, 1.2f), 0.15f),
        [Landmarks.Perrin] = new("Rogue_Hooded", 0.7f, new(1.3f, 1.1f, 0.6f), 0.4f),
        [Landmarks.Marrec] = new("Barbarian", 1.12f, new(0.94f, 0.98f, 1.08f), 0.6f),
        [Landmarks.Amma] = new("Rogue", 0.98f, new(1.24f, 1, 0.72f), 0.3f),
        [Landmarks.Bastian] = new("Barbarian", 1, new(0.86f, 1.06f, 1.1f), 0.3f),
        [Landmarks.Ilo] = new("Rogue", 0.66f, new(0.92f, 1.14f, 1.02f), 0.5f),
        // keeps nearly one color, as somebody who stood in the light for too long
        [Landmarks.Solenne] = new("Rogue", 1.16f, new(1.5f, 1.24f, 0.8f), 0.06f)
    };

    public static Face Get(string title)
    {
        return s_faces[title];
    }
}
