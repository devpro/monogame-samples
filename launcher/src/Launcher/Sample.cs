namespace Launcher;

/// <summary>
/// A game that the launcher starts.
/// </summary>
/// <param name="Folder">The folder of the sample, at the root of the repository.</param>
/// <param name="Project">The name of its project, which is the name of its program too.</param>
public sealed record Sample(string Title, string Folder, string Project, string Description)
{
    public static IReadOnlyList<Sample> All { get; } =
    [
        new("Rogue 3D", "rogue-3d", "Rogue3D", "Action dungeon crawler, through woods, graves and snow too."),
        new("Car Race", "car-race", "CarRace", "Three laps against three cars."),
        new("Comet Karts", "comet-karts", "CometKarts", "Kart race with items, in three worlds."),
        new("Dungeon Shooter", "dungeon-shooter", "DungeonShooter", "First-person shooter against skeletons, on three floors."),
        new("Fallen Keep", "fallen-keep", "FallenKeep", "A knight against the fallen, on the road to a ruined castle."),
        new("Night Shift", "night-shift", "NightShift", "Races and licences in an open city, with a garage."),
        new("Planet Hopper", "planet-hopper", "PlanetHopper", "Platform game over floating islands."),
        new("Quiet Vale", "quiet-vale", "QuietVale", "Role-playing tale in five lands."),
        new("Space Shooter", "space-shooter", "SpaceShooter", "Waves of enemies, longer and faster each time."),
        new("Stardust Salvage", "stardust-salvage", "StardustSalvage", "Adventure of two robots in nine worlds."),
        new("Tiny Civilization", "tiny-civilization", "TinyCivilization", "Cities, units and research against one rival, turn by turn."),
        new("War of Realms", "war-of-realms", "WarOfRealms", "War of armies and heroes against a shadow, turn by turn."),
        new("Windy City", "windy-city", "WindyCity", "Race and free drive in the real streets of Chicago."),
        new("Dungeon Slime", "dungeon-slime", "DesktopApp", "The official 2D tutorial. It only opens an empty window for now.")
    ];
}
