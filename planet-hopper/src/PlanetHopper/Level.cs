using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// The levels. A saved game holds these numbers, so a new level is added at the end.
/// </summary>
public enum LevelKind
{
    Garden,
    FirstWind,
    FarStones,
    LongClimb,
    JellyBay,
    FerryRoad,
    GeyserField,
    WindRoad,
    MothNest,
    TwinMoons,
    SilentQuarry,
    SnowballSlope,
    GiantDoor,
    SlowTide,
    CrabThrone,
    FirstDive,
    BellGates,
    DarkLantern
}

/// <summary>
/// One flight on a planet, with the idea that makes it different.
/// </summary>
public sealed record Level(LevelKind Kind, PlanetKind Planet, string Name, string Description)
{
    /// <summary>
    /// Gets the levels in the order of the tale: three on each planet, and the last one has a boss.
    /// </summary>
    public static IReadOnlyList<Level> All { get; } =
    [
        new(LevelKind.FerryRoad, PlanetKind.Rust, "Ferry Road", "The ferries carry a hero over the void"),
        new(LevelKind.GeyserField, PlanetKind.Rust, "Geyser Field", "The geysers throw a hero up, each in its turn"),
        new(LevelKind.Garden, PlanetKind.Rust, "The Old Garden", "The Grandmoss sleeps in front of the ship"),
        new(LevelKind.FirstWind, PlanetKind.Gale, "First Wind", "The wind lifts a hero that glides"),
        new(LevelKind.WindRoad, PlanetKind.Gale, "The Wind Road", "Some winds blow aside, and carry a glide far away"),
        new(LevelKind.MothNest, PlanetKind.Gale, "The Moth's Nest", "The Duskwing flies in circles over the ship"),
        new(LevelKind.FarStones, PlanetKind.Moon, "Far Stones", "Everything falls slowly, and the gaps are wide"),
        new(LevelKind.TwinMoons, PlanetKind.Moon, "Twin Moons", "Each jump from the ground changes which stones are solid"),
        new(LevelKind.SilentQuarry, PlanetKind.Moon, "The Silent Quarry", "The Hornhush runs straight, and never looks where it goes"),
        new(LevelKind.LongClimb, PlanetKind.Snow, "The Long Climb", "The way up is long, and the snow is slippery"),
        new(LevelKind.SnowballSlope, PlanetKind.Snow, "Snowball Slope", "The snowballs roll down: jump over them, or spin"),
        new(LevelKind.GiantDoor, PlanetKind.Snow, "The Giant's Door", "Old Rime throws snowballs, and hates to get them back"),
        new(LevelKind.JellyBay, PlanetKind.Sea, "Jelly Bay", "The jellyfish throw a hero back into the air"),
        new(LevelKind.SlowTide, PlanetKind.Sea, "The Slow Tide", "The sea goes up and down, with the rafts on it"),
        new(LevelKind.CrabThrone, PlanetKind.Sea, "The Crab's Throne", "Baron Pinch calls the sea when it is angry"),
        new(LevelKind.FirstDive, PlanetKind.Deep, "The First Dive", "The ship waits at the bottom of the water"),
        new(LevelKind.BellGates, PlanetKind.Deep, "The Bell Gates", "Ring the shell bells to open the gates"),
        new(LevelKind.DarkLantern, PlanetKind.Deep, "The Dark Lantern", "Something large carries the only light")
    ];

    public static Level Get(LevelKind kind)
    {
        return All.First(level => level.Kind == kind);
    }

    public static IReadOnlyList<Level> Of(PlanetKind planet)
    {
        return [.. All.Where(level => level.Planet == planet)];
    }

    /// <summary>
    /// Gets the level that comes after this one, or nothing after the last one.
    /// </summary>
    public Level? GetNext()
    {
        return All.SkipWhile(level => level != this).Skip(1).FirstOrDefault();
    }
}

/// <summary>
/// The best results of the hero in a level. The file calls it a planet, because a planet had only one level at first.
/// </summary>
public sealed record LevelRecord([property: JsonPropertyName("Planet")] LevelKind Level, float Time, int Coins);
