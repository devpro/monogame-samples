# MonoGame samples

[![CI](https://github.com/devpro/monogame-samples/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/devpro/monogame-samples/actions/workflows/ci.yml)

![Rogue 3D](rogue-3d/screenshot.png)

Small games made with [MonoGame](https://monogame.net/), simple enough to be read in one sitting.

Sample                                           | Game                                         | Shows
-------------------------------------------------|----------------------------------------------|----------------------------------------------
[Rogue 3D](rogue-3d/README.md)                   | Action dungeon crawler, also under the sky   | Generated levels, line of sight, animated glTF models
[Car race](car-race/README.md)                   | Three laps against three cars                | Car physics, racing line, sound, tyre smoke
[Comet Karts](comet-karts/README.md)             | Kart race with items, in three worlds        | Hills, drift, computer drivers, baked landscape
[Dungeon shooter](dungeon-shooter/README.md)     | First-person shooter on three floors         | Mouse look, shots, monsters with states, gun view
[Lantern Sky](lantern-sky/README.md)             | Flight that brings the light back to the sky | Wide lands, water, an FBX ship read at runtime, weather, music and recorded sounds
[Night Shift](night-shift/README.md)             | Races and licences in an open city           | Tyre physics, racing line, garage, city in large blocks
[Planet hopper](planet-hopper/README.md)         | Platform game over floating islands          | Third-person camera, jumps, glide, falling platforms
[Quiet Vale](quiet-vale/README.md)               | Role-playing tale in five lands              | Open world, talks, slowed time, music made by the code
[Space shooter](space-shooter/README.md)         | Waves of enemies                             | Collisions, particles, difficulty that rises
[Stardust Salvage](stardust-salvage/README.md)   | Adventure of two robots in nine worlds       | Weapons that grow, bosses, weather, hidden treasures, layered music
[Tiny civilization](tiny-civilization/README.md) | Cities, units and research against one rival | Generated map, mouse picking, computer player
[War of Realms](war-of-realms/README.md)         | War of armies and heroes against a shadow    | Hexagons, turns with allies, computer players, saves
[Dungeon Slime](dungeon-slime/README.md)         | The official 2D tutorial, in progress        | Project structure, content pipeline

## Run a sample

The [.NET 10 SDK](https://dotnet.microsoft.com/download) is the only requirement.

The [launcher](launcher/README.md) shows every sample and starts the chosen one:

```bash
dotnet run --project launcher/src/Launcher
```

Each sample also runs alone:

```bash
dotnet run --project rogue-3d/src/Rogue3D
dotnet run --project car-race/src/CarRace
dotnet run --project comet-karts/src/CometKarts
dotnet run --project dungeon-shooter/src/DungeonShooter
dotnet run --project lantern-sky/src/LanternSky
dotnet run --project night-shift/src/NightShift
dotnet run --project planet-hopper/src/PlanetHopper
dotnet run --project quiet-vale/src/QuietVale
dotnet run --project space-shooter/src/SpaceShooter
dotnet run --project stardust-salvage/src/StardustSalvage
dotnet run --project tiny-civilization/src/TinyCivilization
dotnet run --project war-of-realms/src/WarOfRealms
```

The letters and the digits are read by their position: WASD is ZQSD on an AZERTY keyboard.

## Picture

F10 opens the picture settings in every game except Dungeon Slime, and all of them share one choice.

Quality   | For
----------|------------------------------------------------------------------------------------
Beautiful | A strong graphics card, and the choice at the start: finer than the screen, with soft shadows and glow
Balanced  | A high refresh rate, or a laptop
Light     | An old computer

The texts are always drawn at the pixels of the screen, up to 4K and more.
They use the font [Overpass](https://github.com/RedHatOfficial/Overpass), under the SIL Open Font License 1.1.

See [CONTRIBUTING.md](CONTRIBUTING.md) to change them.
