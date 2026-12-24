using Microsoft.Xna.Framework;

namespace Rogue3D;

/// <summary>
/// What a place is made of.
/// </summary>
public enum Ground
{
    Stone,
    Cave,
    Wood,
    Graveyard,
    Snow
}

/// <summary>
/// The look of a level: its name, the light around, the flames of its torches and its floor. A place outside also has a sun or a moon.
/// </summary>
public sealed record Place(
    string Name, Vector3 Ambient, Vector3 Flame, Color Halo, Color Background, Ground Ground = Ground.Stone, CreatureKind? Boss = null, Vector3 Sun = default)
{
    // keeps every light soft, and changes its color rather than its strength
    private static readonly Place[] s_all =
    [
        new("The Autumn Wood", new Vector3(0.44f, 0.43f, 0.5f), default, default, new Color(40, 38, 30), Ground.Wood, Sun: new Vector3(0.5f, 0.38f, 0.2f)),
        new("The Cellar", new Vector3(0.4f, 0.4f, 0.52f), new Vector3(1.1f, 0.65f, 0.3f), new Color(150, 75, 20), new Color(8, 8, 14)),
        new("The Crypt", new Vector3(0.36f, 0.43f, 0.48f), new Vector3(0.42f, 0.85f, 0.66f), new Color(30, 105, 80), new Color(6, 11, 12),
            Boss: CreatureKind.Warden),
        new("The Old Graveyard", new Vector3(0.38f, 0.43f, 0.57f), new Vector3(1, 0.6f, 0.26f), new Color(140, 75, 22), new Color(12, 16, 26), Ground.Graveyard,
            Sun: new Vector3(0.15f, 0.2f, 0.29f)),
        new("The White Pass", new Vector3(0.45f, 0.48f, 0.55f), default, default, new Color(70, 80, 98), Ground.Snow, CreatureKind.Reaver,
            new Vector3(0.28f, 0.23f, 0.18f)),
        new("The Drowned Caves", new Vector3(0.34f, 0.43f, 0.6f), new Vector3(0.32f, 0.52f, 0.78f), new Color(35, 75, 140), new Color(5, 9, 17), Ground.Cave),
        new("The Ember Halls", new Vector3(0.48f, 0.35f, 0.36f), new Vector3(1.15f, 0.42f, 0.2f), new Color(150, 50, 20), new Color(14, 7, 7),
            Boss: CreatureKind.Stalker),
        new("The Throne of Ash", new Vector3(0.4f, 0.37f, 0.52f), new Vector3(0.66f, 0.48f, 0.8f), new Color(85, 50, 125), new Color(10, 7, 16),
            Boss: CreatureKind.King)
    ];

    public static int Count => s_all.Length;

    public bool IsCave => Ground == Ground.Cave;

    public bool IsOutside => Ground is Ground.Wood or Ground.Graveyard or Ground.Snow;

    public static Place Get(int depth)
    {
        return s_all[depth - 1];
    }
}
