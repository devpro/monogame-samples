using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum PlanetKind
{
    Rust,
    Gale,
    Moon,
    Snow,
    Sea
}

public enum Weather
{
    Clear,
    Dust,
    Snow
}

/// <summary>
/// What makes a planet different: its name, its colors, its weather and its gravity. Without a ground color, the models keep their own.
/// </summary>
public sealed record Planet(PlanetKind Kind, string Name, string Description, Color SkyTop, Color SkyLow, Color? Ground, float Gravity)
{
    /// <summary>
    /// Gets how fast the feet hold the ground, where 1 is a normal ground and less is slippery.
    /// </summary>
    public float Grip { get; init; } = 1;

    public Weather Weather { get; init; }

    /// <summary>
    /// Gets the color of the mountains on the horizon, if there are some.
    /// </summary>
    public Color? Mountains { get; init; }

    /// <summary>
    /// Gets the color of the sea under the islands, if there is one.
    /// </summary>
    public Color? Sea { get; init; }

    // are the colors of a soft evening, because a bright sky is hard on the eyes
    public static IReadOnlyList<Planet> All { get; } =
    [
        new(PlanetKind.Rust, "Rust Reef", "The Grandmoss sleeps in front of the ship", new Color(38, 36, 74), new Color(126, 92, 112), null, 1)
        {
            Weather = Weather.Dust,
            Mountains = new Color(104, 62, 62)
        },
        new(PlanetKind.Gale, "Galewood", "The wind lifts a hero that glides", new Color(24, 48, 66), new Color(92, 128, 126), new Color(112, 158, 104), 1),
        new(PlanetKind.Moon, "Hushmoon", "Everything falls slowly, and the gaps are wide", new Color(16, 18, 40), new Color(66, 66, 104), new Color(176, 158, 150), 0.45f),
        new(PlanetKind.Snow, "Whitehorn", "The way up is long, and the snow is slippery", new Color(30, 40, 70), new Color(104, 118, 144), new Color(204, 190, 172), 1)
        {
            Grip = 0.3f,
            Weather = Weather.Snow,
            Mountains = new Color(66, 80, 108)
        },
        new(PlanetKind.Sea, "Tidebloom", "The jellyfish throw a hero back into the air", new Color(34, 40, 82), new Color(142, 106, 114), new Color(212, 156, 92), 1)
        {
            Sea = new Color(34, 74, 94)
        }
    ];

    public static Planet Get(PlanetKind kind)
    {
        return All[(int)kind];
    }
}

/// <summary>
/// The best results of the hero on a planet.
/// </summary>
public sealed record PlanetRecord(PlanetKind Planet, float Time, int Coins);
