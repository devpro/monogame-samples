using Microsoft.Xna.Framework;

namespace Rogue3D;

/// <summary>
/// The look of a level: its name, the light around, the flames of its torches and its floor.
/// </summary>
public sealed record Place(string Name, Vector3 Ambient, Vector3 Flame, Color Halo, Color Background, bool IsCave = false)
{
    // keeps every light soft, and changes its color rather than its strength
    private static readonly Place[] s_all =
    [
        new("The Cellar", new Vector3(0.4f, 0.4f, 0.52f), new Vector3(1.1f, 0.65f, 0.3f), new Color(150, 75, 20), new Color(8, 8, 14)),
        new("The Crypt", new Vector3(0.36f, 0.43f, 0.48f), new Vector3(0.42f, 0.85f, 0.66f), new Color(30, 105, 80), new Color(6, 11, 12)),
        new("The Drowned Caves", new Vector3(0.34f, 0.43f, 0.6f), new Vector3(0.32f, 0.52f, 0.78f), new Color(35, 75, 140), new Color(5, 9, 17), true),
        new("The Ember Halls", new Vector3(0.48f, 0.35f, 0.36f), new Vector3(1.15f, 0.42f, 0.2f), new Color(150, 50, 20), new Color(14, 7, 7)),
        new("The Throne of Ash", new Vector3(0.4f, 0.37f, 0.52f), new Vector3(0.66f, 0.48f, 0.8f), new Color(85, 50, 125), new Color(10, 7, 16))
    ];

    public static Place Get(int depth)
    {
        return s_all[depth - 1];
    }
}
